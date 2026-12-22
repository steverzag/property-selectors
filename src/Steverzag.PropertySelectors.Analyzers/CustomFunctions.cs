using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Steverzag.PropertySelectors.Analyzers
{
	/// <summary>
	/// Functions that aren't built in but that the analyzer can still know about, so PSEL003 doesn't warn on them: those
	/// declared with <c>[SelectorToken]</c>, and those listed in <c>.editorconfig</c>.
	/// </summary>
	internal static class CustomFunctions
	{
		/// <summary>The <c>.editorconfig</c> key listing more function names, separated by commas, semicolons or spaces.</summary>
		internal const string OptionKey = "propertyselectors.functions";

		private static readonly char[] Separators = { ',', ';', ' ', '\t' };

		/// <summary>
		/// The names in <c>[SelectorToken("Name")]</c> on classes in the compilation and in the referenced assemblies that
		/// reference the library, the ones <c>SelectorRegistry.RegisterAssembly</c> can register.
		/// </summary>
		internal static ImmutableHashSet<string> FromAttributes(Compilation compilation, INamedTypeSymbol tokenAttribute)
		{
			var library = tokenAttribute.ContainingAssembly.Identity.Name;
			var names = ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);

			Scan(compilation.Assembly.GlobalNamespace, tokenAttribute, names);
			foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
			{
				var usesLibrary = assembly.Modules.Any(module => module.ReferencedAssemblySymbols.Any(referenced => referenced.Identity.Name == library));
				if (usesLibrary)
					Scan(assembly.GlobalNamespace, tokenAttribute, names);
			}

			return names.ToImmutable();
		}

		/// <summary>The names listed under <see cref="OptionKey"/> in the configuration that applies to <paramref name="tree"/>.</summary>
		internal static IReadOnlyList<string> FromOptions(AnalyzerOptions options, SyntaxTree tree)
			=> options.AnalyzerConfigOptionsProvider.GetOptions(tree).TryGetValue(OptionKey, out var value)
				? value.Split(Separators, StringSplitOptions.RemoveEmptyEntries)
				: Array.Empty<string>();

		private static void Scan(INamespaceSymbol @namespace, INamedTypeSymbol tokenAttribute, ImmutableHashSet<string>.Builder names)
		{
			foreach (var type in @namespace.GetTypeMembers())
				Scan(type, tokenAttribute, names);

			foreach (var inner in @namespace.GetNamespaceMembers())
				Scan(inner, tokenAttribute, names);
		}

		private static void Scan(INamedTypeSymbol type, INamedTypeSymbol tokenAttribute, ImmutableHashSet<string>.Builder names)
		{
			foreach (var attribute in type.GetAttributes())
			{
				if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, tokenAttribute)
					&& attribute.ConstructorArguments.Length == 1
					&& attribute.ConstructorArguments[0].Value is string token)
					names.Add(token);
			}

			foreach (var nested in type.GetTypeMembers())
				Scan(nested, tokenAttribute, names);
		}
	}
}
