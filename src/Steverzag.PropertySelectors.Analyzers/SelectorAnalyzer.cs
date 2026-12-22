using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace Steverzag.PropertySelectors.Analyzers
{
	/// <summary>
	/// Checks selector text written as a string constant where the compiler can see it: converted to
	/// <c>PropertySelector&lt;T&gt;</c> or <c>PropertySelector</c>, or passed to <c>SelectorPolicy.Parse&lt;T&gt;</c>.
	/// </summary>
	/// <remarks>
	/// <para>
	/// PSEL001 reports syntax errors, PSEL002 a property <c>T</c> doesn't have in the member paths before the first
	/// function. A function the analyzer doesn't know (not built in, not declared with <c>[SelectorToken]</c> in this
	/// project or a library it references, not listed under <c>propertyselectors.functions</c> in <c>.editorconfig</c>)
	/// is PSEL003, a warning, when it's close to a known name and so most likely a typo, and PSEL004, a suggestion,
	/// otherwise, since it's most likely registered at run time.
	/// </para>
	/// <para>
	/// A policy can add members and functions, so text given to <c>SelectorPolicy.Parse&lt;T&gt;</c> is checked for
	/// syntax only. Nothing is reported that the library would accept (decision 162).
	/// </para>
	/// </remarks>
	[DiagnosticAnalyzer(LanguageNames.CSharp)]
	public sealed class SelectorAnalyzer : DiagnosticAnalyzer
	{
		private const string Category = "Usage";
		private const string HelpLink = "https://github.com/steverzag/property-selectors/blob/main/docs/property-selectors/guides/analyzer.md";

		internal static readonly DiagnosticDescriptor SyntaxError = new(
			"PSEL001",
			"Selector text isn't valid",
			"Selector text isn't valid: {0}",
			Category,
			DiagnosticSeverity.Error,
			isEnabledByDefault: true,
			description: "The selector text has a syntax error, so converting or parsing it throws a SelectorParseException at run time.",
			helpLinkUri: HelpLink);

		internal static readonly DiagnosticDescriptor UnknownProperty = new(
			"PSEL002",
			"Selector names a property the type doesn't have",
			"{0}",
			Category,
			DiagnosticSeverity.Error,
			isEnabledByDefault: true,
			description: "A member path in the selector names a property the type doesn't have, so the conversion throws a SelectorParseException at run time.",
			helpLinkUri: HelpLink);

		internal static readonly DiagnosticDescriptor LikelyMisspeltFunction = new(
			"PSEL003",
			"Selector calls an unknown function close to a known one",
			"'{0}' isn't a known function; did you mean '{1}'",
			Category,
			DiagnosticSeverity.Warning,
			isEnabledByDefault: true,
			description: "The selector calls a function the analyzer doesn't know, and a known function differs from it only by case or by up to two characters, so it's most likely a typo. If it's a function of yours, declare it with [SelectorToken] or list it under propertyselectors.functions in .editorconfig.",
			helpLinkUri: HelpLink);

		internal static readonly DiagnosticDescriptor UnknownFunction = new(
			"PSEL004",
			"Selector calls a function the analyzer doesn't know",
			"'{0}' isn't a known function",
			Category,
			DiagnosticSeverity.Info,
			isEnabledByDefault: true,
			description: "The selector calls a function that isn't built in, declared with [SelectorToken], or listed under propertyselectors.functions in .editorconfig, and isn't close to any of them: most likely a function registered at run time. It works only if the function is registered before the text is parsed.",
			helpLinkUri: HelpLink);

		/// <inheritdoc/>
		public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
			ImmutableArray.Create(SyntaxError, UnknownProperty, LikelyMisspeltFunction, UnknownFunction);

		/// <inheritdoc/>
		public override void Initialize(AnalysisContext context)
		{
			context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
			context.EnableConcurrentExecution();
			context.RegisterCompilationStartAction(Start);
		}

		private static void Start(CompilationStartAnalysisContext context)
		{
			var compilation = context.Compilation;
			var generic = compilation.GetTypeByMetadataName("Steverzag.PropertySelectors.PropertySelector`1");
			var nonGeneric = compilation.GetTypeByMetadataName("Steverzag.PropertySelectors.PropertySelector");
			var policy = compilation.GetTypeByMetadataName("Steverzag.PropertySelectors.SelectorPolicy");
			if (generic is null && nonGeneric is null)
				return;

			var members = new MemberPaths(compilation);
			var tokenAttribute = compilation.GetTypeByMetadataName("Steverzag.PropertySelectors.Registration.SelectorTokenAttribute");
			var declared = new Lazy<ImmutableHashSet<string>>(() => tokenAttribute is null
				? ImmutableHashSet<string>.Empty
				: CustomFunctions.FromAttributes(compilation, tokenAttribute));

			context.RegisterOperationAction(operation => AnalyzeConversion(operation, generic, nonGeneric, members, declared), OperationKind.Conversion);
			if (policy is not null)
				context.RegisterOperationAction(operation => AnalyzeParse(operation, policy), OperationKind.Invocation);
		}

		private static void AnalyzeConversion(OperationAnalysisContext context, INamedTypeSymbol? generic, INamedTypeSymbol? nonGeneric, MemberPaths members, Lazy<ImmutableHashSet<string>> declared)
		{
			var conversion = (IConversionOperation)context.Operation;
			if (conversion.OperatorMethod is not { MethodKind: MethodKind.Conversion } method
				|| conversion.Operand.ConstantValue is not { HasValue: true, Value: string text })
				return;

			var target = method.ContainingType.OriginalDefinition;
			var isGeneric = SymbolEqualityComparer.Default.Equals(target, generic);
			if (!isGeneric && !SymbolEqualityComparer.Default.Equals(target, nonGeneric))
				return;

			var selector = SelectorText.Read(text);
			var operand = conversion.Operand.Syntax;

			if (selector.SyntaxError is { } syntax)
			{
				context.ReportDiagnostic(Diagnostic.Create(SyntaxError, Locate(operand, syntax), syntax.Message));
				return;
			}

			if (isGeneric && method.ContainingType.TypeArguments[0] is { } root)
			{
				var unknown = members.FindUnknownProperty(root, selector.Parts);
				if (unknown is { } property)
					context.ReportDiagnostic(Diagnostic.Create(UnknownProperty, Locate(operand, property), property.Message));
			}

			IReadOnlyList<string>? listed = null;
			foreach (var call in selector.FunctionCalls)
			{
				listed ??= CustomFunctions.FromOptions(context.Options, operand.SyntaxTree);
				if (BuiltInFunctions.Contains(call.Text) || declared.Value.Contains(call.Text) || listed.Contains(call.Text, StringComparer.Ordinal))
					continue;

				// Close to a known name: most likely a typo, so a warning. Close to nothing: most likely a function registered
				// at run time, so only a suggestion.
				var closest = BuiltInFunctions.Closest(call.Text, declared.Value.Concat(listed));
				var location = Locate(operand, new TextProblem(string.Empty, call.Offset, call.Text.Length));
				context.ReportDiagnostic(closest is null
					? Diagnostic.Create(UnknownFunction, location, call.Text)
					: Diagnostic.Create(LikelyMisspeltFunction, location, call.Text, closest));
			}
		}

		private static void AnalyzeParse(OperationAnalysisContext context, INamedTypeSymbol policy)
		{
			var invocation = (IInvocationOperation)context.Operation;
			var method = invocation.TargetMethod;
			if (method.Name != "Parse" || !SymbolEqualityComparer.Default.Equals(method.ContainingType, policy))
				return;

			var argument = invocation.Arguments.FirstOrDefault(candidate => candidate.Parameter?.Name == "selector");
			if (argument?.Value.ConstantValue is not { HasValue: true, Value: string text })
				return;

			if (SelectorText.Read(text).SyntaxError is { } syntax)
				context.ReportDiagnostic(Diagnostic.Create(SyntaxError, Locate(argument.Value.Syntax, syntax), syntax.Message));
		}

		/// <summary>
		/// The problem's place in source: exact inside a regular string literal without escape sequences, where each
		/// character of the text is one character of source; otherwise the whole expression.
		/// </summary>
		private static Location Locate(SyntaxNode expression, TextProblem problem)
		{
			if (expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression))
			{
				var token = literal.Token;
				if (token.Text.Length == token.ValueText.Length + 2 && token.Text[0] == '"' && token.Text[1] != '"')
				{
					var start = token.SpanStart + 1 + problem.Offset;
					var length = Math.Max(0, Math.Min(problem.Length, token.ValueText.Length - problem.Offset));
					return Location.Create(literal.SyntaxTree, new TextSpan(start, length));
				}
			}

			return expression.GetLocation();
		}
	}
}
