using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Steverzag.PropertySelectors
{
	/// <summary>
	/// Writes a C# lambda as selector text, so the text follows the code when a property is renamed:
	/// <c>SelectorText.Of&lt;Order&gt;(o =&gt; o.Lines.Sum(l =&gt; l.Quantity))</c> is <c>Lines|Sum(Quantity)</c>.
	/// </summary>
	[RequiresUnreferencedCode(TrimmingMessages.Unreferenced), RequiresDynamicCode(TrimmingMessages.Dynamic)]
	public static partial class SelectorText
	{
		/// <summary>Writes a lambda as selector text.</summary>
		/// <remarks>
		/// A variable is written as the value it has now. <c>DateTime.Now</c>, <c>UtcNow</c> and <c>Today</c>, and
		/// <c>DateTimeOffset.Now</c> and <c>UtcNow</c>, are written as functions, read when the selector runs. The text is parsed
		/// before it's returned. It means what a selector means: a null gives null where C# would throw.
		/// </remarks>
		/// <typeparam name="T">The type the selector starts from.</typeparam>
		/// <param name="lambda">The lambda, such as <c>o =&gt; o.Customer.Name</c>.</param>
		/// <returns>The text, which parses as a <see cref="PropertySelector{T}"/>.</returns>
		/// <exception cref="NotSupportedException">A part of the lambda has no selector form. The message names it.</exception>
		public static string Of<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] T>(Expression<Func<T, object?>> lambda)
		{
			ArgumentNullException.ThrowIfNull(lambda);

			// The compiler boxes a value type to fit the object result.
			var body = lambda.Body is UnaryExpression { NodeType: ExpressionType.Convert } boxed && boxed.Type == typeof(object) ? boxed.Operand : lambda.Body;
			var text = new Writer([lambda.Parameters[0]]).Write(body);

			PropertySelector<T> selector;
			try
			{
				selector = text;
			}
			catch (SelectorParseException e)
			{
				throw new NotSupportedException($"'{Show(body)}' has no selector form. As '{text}': {e.Detail}", e);
			}

			// A last guard: text that parses as something else than the lambda says isn't returned.
			if (selector.Type is { } type && ValueType(type) != ValueType(body.Type))
				throw Unsupported(body, $"as a selector, '{text}' gives {Metadata.TypeDisplay.Name(type)}, not {Metadata.TypeDisplay.Name(body.Type)}");

			return text;
		}

		/// <summary>The type without its nullability, which selectors decide by their own rules, or a collection's element type.</summary>
		private static Type ValueType(Type type)
			=> SelectorExpressions.TryGetEnumerableElementType(type, out var element) ? Underlying(element!) : Underlying(type);

		private static Type Underlying(Type type) => Nullable.GetUnderlyingType(type) ?? type;

		private static NotSupportedException Unsupported(Expression part, string reason) => new($"'{Show(part)}' has no selector form: {reason}.");

		/// <summary>The expression's text, without the compiler's class around each captured variable.</summary>
		private static string Show(Expression part) => CapturedVariable().Replace(part.ToString(), "");

		[GeneratedRegex(@"value\([^()]*\)\.")]
		private static partial Regex CapturedVariable();

		/// <param name="scope">The row's parameter, then the element's of each lambda the text is inside.</param>
		private sealed class Writer(ParameterExpression[] scope)
		{
			// How tightly each form binds, as in the grammar. A chain or a literal binds tightest.
			private const int Lowest = 0, Comparison = 3, Unary = 7, Chain = 8;

			private static readonly Dictionary<ExpressionType, (string Symbol, int Precedence)> Operators = new()
			{
				[ExpressionType.OrElse] = ("||", 1),
				[ExpressionType.AndAlso] = ("&&", 2),
				[ExpressionType.Equal] = ("==", Comparison),
				[ExpressionType.NotEqual] = ("!=", Comparison),
				[ExpressionType.LessThan] = ("<", Comparison),
				[ExpressionType.LessThanOrEqual] = ("<=", Comparison),
				[ExpressionType.GreaterThan] = (">", Comparison),
				[ExpressionType.GreaterThanOrEqual] = (">=", Comparison),
				[ExpressionType.Add] = ("+", 4),
				[ExpressionType.Subtract] = ("-", 4),
				[ExpressionType.Multiply] = ("*", 5),
				[ExpressionType.Divide] = ("/", 5),
				[ExpressionType.Modulo] = ("%", 5),
			};

			/// <summary>The <see cref="Math"/> methods with a function, and whether it computes in <see cref="double"/> whatever the number.</summary>
			private static readonly Dictionary<string, (string Function, bool InDouble)> MathFunctions = new()
			{
				[nameof(Math.Abs)] = (SelectorDefaults.MathAbs, false),
				[nameof(Math.Ceiling)] = (SelectorDefaults.MathCeiling, false),
				[nameof(Math.Floor)] = (SelectorDefaults.MathFloor, false),
				[nameof(Math.Max)] = (SelectorDefaults.MathMax, false),
				[nameof(Math.Min)] = (SelectorDefaults.MathMin, false),
				[nameof(Math.Round)] = (SelectorDefaults.MathRound, false),
				[nameof(Math.Sign)] = (SelectorDefaults.MathSign, false),
				[nameof(Math.Truncate)] = (SelectorDefaults.MathTruncate, false),
				[nameof(Math.Acos)] = (SelectorDefaults.MathAcos, true),
				[nameof(Math.Asin)] = (SelectorDefaults.MathAsin, true),
				[nameof(Math.Atan)] = (SelectorDefaults.MathAtan, true),
				[nameof(Math.Atan2)] = (SelectorDefaults.MathAtan2, true),
				[nameof(Math.Cos)] = (SelectorDefaults.MathCos, true),
				[nameof(Math.Exp)] = (SelectorDefaults.MathExp, true),
				[nameof(Math.Log)] = (SelectorDefaults.MathLog, true),
				[nameof(Math.Log10)] = (SelectorDefaults.MathLog10, true),
				[nameof(Math.Pow)] = (SelectorDefaults.MathPower, true),
				[nameof(Math.Sin)] = (SelectorDefaults.MathSin, true),
				[nameof(Math.Sqrt)] = (SelectorDefaults.MathSqrt, true),
				[nameof(Math.Tan)] = (SelectorDefaults.MathTan, true),
			};

			/// <summary>The LINQ methods whose function has the same name and arguments.</summary>
			private static readonly HashSet<string> SameInLinq =
			[
				nameof(Enumerable.All), nameof(Enumerable.Any), nameof(Enumerable.Average), nameof(Enumerable.Count), nameof(Enumerable.Distinct),
				nameof(Enumerable.DistinctBy), nameof(Enumerable.LongCount), nameof(Enumerable.Max), nameof(Enumerable.Min), nameof(Enumerable.OrderBy),
				nameof(Enumerable.OrderByDescending), nameof(Enumerable.Select), nameof(Enumerable.Skip), nameof(Enumerable.Sum), nameof(Enumerable.Take),
				nameof(Enumerable.ThenBy), nameof(Enumerable.ThenByDescending), nameof(Enumerable.Where),
			];

			/// <summary>The string methods whose function has the same name, with string and int arguments only.</summary>
			private static readonly HashSet<string> SameInStrings =
			[
				nameof(string.Contains), nameof(string.EndsWith), nameof(string.IndexOf), nameof(string.IsNullOrEmpty), nameof(string.IsNullOrWhiteSpace),
				nameof(string.Compare), nameof(string.Replace), nameof(string.StartsWith), nameof(string.Substring), nameof(string.ToLower),
				nameof(string.ToUpper), nameof(string.Trim), nameof(string.TrimEnd), nameof(string.TrimStart),
			];

			private static readonly HashSet<string> DateAdditions =
			[
				nameof(DateTime.AddDays), nameof(DateTime.AddHours), nameof(DateTime.AddMilliseconds), nameof(DateTime.AddMinutes),
				nameof(DateTime.AddMonths), nameof(DateTime.AddSeconds), nameof(DateTime.AddYears),
			];

			/// <summary>Writes an expression, in parentheses if it binds less tightly than <paramref name="atLeast"/>.</summary>
			public string Write(Expression expression, int atLeast = Lowest)
			{
				if (IsValue(expression))
					return Literal(expression, Evaluate(expression), atLeast);

				switch (expression)
				{
					case ParameterExpression parameter:
						return Parameter(parameter);
					case MemberExpression member:
						return Member(member, atLeast);
					case MethodCallExpression call:
						return Call(call);
					case BinaryExpression binary:
						return Binary(binary, atLeast);
					case ConditionalExpression condition:
						return Function(SelectorDefaults.If, Branches(condition));
					case UnaryExpression { NodeType: ExpressionType.ArrayLength } length:
						return Pipe(length.Operand, SelectorDefaults.CountAggregateFunction);
					case UnaryExpression { NodeType: ExpressionType.Convert } cast:
						return Cast(cast, atLeast);
					case UnaryExpression { NodeType: ExpressionType.Not } not when Underlying(not.Type) == typeof(bool):
						return Group("!" + Write(not.Operand, Unary), Unary, atLeast);
					case UnaryExpression { NodeType: ExpressionType.Negate } negate:
						return Group("-" + Write(negate.Operand, Chain), Unary, atLeast);
					default:
						throw Unsupported(expression, $"{expression.NodeType} isn't in the selector grammar");
				}
			}

			private static string Group(string text, int precedence, int atLeast) => precedence < atLeast ? $"({text})" : text;

			private static string Function(string name, IEnumerable<string> arguments) => $"{name}({string.Join(", ", arguments)})";

			private string Pipe(Expression target, string function, params IEnumerable<string> arguments)
				// The row itself, such as a group, is what a function at the start of a chain reads.
				=> target == scope[0] && scope.Length == 1 ? Function(function, arguments) : $"{Write(target, Chain)}|{Function(function, arguments)}";

			private string Parameter(ParameterExpression parameter)
				=> parameter == scope[^1] && scope.Length > 1 ? "$"
					: parameter == scope[0] ? "$root"
					: throw Unsupported(parameter, "inside nested lambdas, only the innermost element and the row can be read");

			private string Member(MemberExpression member, int atLeast)
			{
				if (member.Expression is not { } owner)
					// Only the clock gets here: any other static member is a value.
					return Function(member.Member.Name + (member.Member.DeclaringType == typeof(DateTimeOffset) ? "Offset" : ""), []);

				var name = member.Member.Name;
				if (Nullable.GetUnderlyingType(owner.Type) is not null)
					return name == nameof(Nullable<int>.Value) ? Write(owner, atLeast) : Group($"{Write(owner, Chain)} != null", Comparison, atLeast);
				if (name == nameof(ICollection.Count) && SelectorExpressions.TryGetEnumerableElementType(owner.Type, out _))
					return Pipe(owner, SelectorDefaults.CountAggregateFunction);

				if (name.Equals("true", StringComparison.OrdinalIgnoreCase) || name.Equals("false", StringComparison.OrdinalIgnoreCase) || name == "null")
					name = "@" + name;
				if (owner == scope[^1])
					return name;

				var text = Write(owner, Chain);
				return text[^1] is ')' or '"' ? $"{text}|{name}" : $"{text}.{name}";
			}

			private string Cast(UnaryExpression cast, int atLeast)
			{
				var (from, to) = (Underlying(cast.Operand.Type), Underlying(cast.Type));
				if (from == to || (!from.IsValueType && to.IsAssignableFrom(from)))
					return Write(cast.Operand, atLeast);
				if (cast.Method is { } method && method.DeclaringType != typeof(decimal))
					throw Unsupported(cast, "the conversion is a type's own operator");

				var function = to == typeof(int) ? SelectorDefaults.ToInt
					: to == typeof(long) ? SelectorDefaults.ToLong
					: to == typeof(double) ? SelectorDefaults.ToDouble
					: to == typeof(decimal) ? SelectorDefaults.ToDecimal
					: throw Unsupported(cast, $"there is no conversion to {Metadata.TypeDisplay.Name(to)}");
				return Pipe(cast.Operand, function);
			}

			private IEnumerable<string> Branches(ConditionalExpression condition)
			{
				yield return Write(condition.Test);
				yield return Write(condition.IfTrue);
				if (condition.IfFalse is ConditionalExpression next && !IsValue(next))
					foreach (var branch in Branches(next))
						yield return branch;
				else
					yield return Write(condition.IfFalse);
			}

			private string Binary(BinaryExpression binary, int atLeast)
			{
				if (binary.NodeType == ExpressionType.Coalesce && binary.Conversion is null)
					return Pipe(binary.Left, SelectorDefaults.Coalesce, Defaults(binary.Right));
				if (binary.NodeType == ExpressionType.ArrayIndex)
					return Pipe(binary.Left, SelectorDefaults.ElementAtIndex, Write(binary.Right));
				if (binary.NodeType == ExpressionType.Add && binary.Type == typeof(string))
					return Concat(binary, [.. Added(binary)]);
				if (!Operators.TryGetValue(binary.NodeType, out var op))
					throw Unsupported(binary, $"{binary.NodeType} isn't in the selector grammar");

				if (op.Precedence != Comparison)
				{
					var (first, second) = WithoutPromotion(binary.Left, binary.Right);
					return Group($"{Write(first, op.Precedence)} {op.Symbol} {Write(second, op.Precedence + 1)}", op.Precedence, atLeast);
				}

				// Comparisons can't be chained, so one inside another is always in parentheses.
				var (left, right) = Compared(binary.Left, binary.Right);
				return Group($"{left} {op.Symbol} {right}", Comparison, atLeast);
			}

			private IEnumerable<string> Defaults(Expression right)
				=> right is BinaryExpression { NodeType: ExpressionType.Coalesce, Conversion: null } next && !IsValue(next)
					? [Write(next.Left), .. Defaults(next.Right)]
					: [Write(right)];

			private static IEnumerable<Expression> Added(Expression expression)
				=> expression is BinaryExpression { NodeType: ExpressionType.Add } add && add.Type == typeof(string)
					? [.. Added(add.Left), .. Added(add.Right)]
					: [expression];

			/// <summary><c>Concat</c> takes up to three strings after the piped one, so a longer list continues in another.</summary>
			private string Concat(Expression whole, IReadOnlyList<Expression> parts)
			{
				if (parts.FirstOrDefault(part => part.Type != typeof(string)) is { } other)
					throw Unsupported(whole, $"only strings are joined. Turn '{Show(other is UnaryExpression cast ? cast.Operand : other)}' into text first, with ToString()");

				var text = Write(parts[0], Chain);
				foreach (var chunk in parts.Skip(1).Chunk(3))
					text += "|" + Function(SelectorDefaults.StringConcat, chunk.Select(part => Write(part)));
				return text;
			}

			private (string Left, string Right) Compared(Expression left, Expression right)
			{
				// C# compares enums as numbers, so the value on the other side is one too. A selector writes its name.
				var (leftEnum, rightEnum) = (EnumBehind(left), EnumBehind(right));
				if (leftEnum is not null && rightEnum is not null)
					(left, right) = (leftEnum, rightEnum);
				else if (leftEnum is not null && EnumName(leftEnum, right) is { } rightName)
					return (Write(leftEnum, Comparison + 1), rightName);
				else if (rightEnum is not null && EnumName(rightEnum, left) is { } leftName)
					return (leftName, Write(rightEnum, Comparison + 1));

				(left, right) = WithoutPromotion(left, right);
				return (Operand(left), Operand(right));

				string Operand(Expression side) => IsValue(side)
					? Evaluate(side) switch { null => "null", Guid id => SelectorLiteral.Format(id.ToString()), var value => Literal(side, value, Comparison + 1) }
					: Write(side, Comparison + 1);
			}

			/// <summary>The enum a number comes from, or <see langword="null"/>.</summary>
			private Expression? EnumBehind(Expression expression)
			{
				if (IsValue(expression))
					return null;
				var operand = expression is UnaryExpression { NodeType: ExpressionType.Convert } cast ? cast.Operand : expression;
				return Underlying(operand.Type).IsEnum ? operand : null;
			}

			private string? EnumName(Expression source, Expression number)
			{
				if (!IsValue(number))
					return null;
				var value = Evaluate(number);
				return value is null ? "null" : EnumName(Enum.ToObject(Underlying(source.Type), value));
			}

			/// <summary>The value's name in quotes, or <see langword="null"/> for a number that has none.</summary>
			private static string? EnumName(object value) => value.ToString() is { Length: > 0 } name && !char.IsAsciiDigit(name[0]) && name[0] != '-' ? SelectorLiteral.Format(name) : null;

			/// <summary>
			/// Removes the conversions the operator does by itself: C# writes <c>Quantity * Price</c> as <c>(decimal)Quantity * Price</c>.
			/// One that changes the result stays, as in <c>(double)Quantity / Count</c>.
			/// </summary>
			private (Expression Left, Expression Right) WithoutPromotion(Expression left, Expression right)
			{
				var type = Underlying(left.Type);
				if (type != Underlying(right.Type))
					return (left, right);

				var (barerLeft, barerRight) = (Unpromoted(left), Unpromoted(right));
				if (Promoted(barerLeft, barerRight) == type)
					return (barerLeft, barerRight);
				if (Promoted(left, barerRight) == type)
					return (left, barerRight);
				return Promoted(barerLeft, right) == type ? (barerLeft, right) : (left, right);
			}

			private Expression Unpromoted(Expression expression)
				=> expression is UnaryExpression { NodeType: ExpressionType.Convert } cast && !IsValue(cast) && Rank(cast.Operand) is > 0 and <= 3 ? cast.Operand : expression;

			private Type? Promoted(Expression left, Expression right)
			{
				var (a, b) = (Rank(left), Rank(right));
				if (a == 0 || b == 0)
					return null;
				// A literal takes the type of the other side, so a long one beside an int wouldn't make the result a long.
				if (a != b && (IsValue(left) ? a : IsValue(right) ? b : 0) == 3)
					return null;
				return Math.Max(a, b) switch { 1 or 2 => typeof(int), 3 => typeof(long), 4 when Math.Min(a, b) != 5 => typeof(double), 5 when Math.Min(a, b) != 4 => typeof(decimal), _ => null };
			}

			/// <summary>1 for a number smaller than an <see cref="int"/>, then int, long, double and decimal. 0 for any other type.</summary>
			private static int Rank(Expression expression) => Type.GetTypeCode(expression.Type.IsEnum ? typeof(object) : Underlying(expression.Type)) switch
			{
				_ when Underlying(expression.Type).IsEnum => 0,
				TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 => 1,
				TypeCode.Int32 => 2,
				TypeCode.Int64 => 3,
				TypeCode.Double => 4,
				TypeCode.Decimal => 5,
				_ => 0,
			};

			private string Call(MethodCallExpression call)
			{
				var (method, type) = (call.Method, call.Method.DeclaringType!);
				Expression[] arguments = call.Object is null ? [.. call.Arguments] : [call.Object, .. call.Arguments];

				// C# calls the methods for spans on an array: Contains since C# 14, and Min, Max and others on .NET 11.
				if (type == typeof(MemoryExtensions) && arguments[0] is MethodCallExpression { Method.Name: "op_Implicit" } span)
					arguments[0] = span.Arguments[0];

				if (method.Name == nameof(Enumerable.Contains) && type != typeof(string))
					return Contains(call, arguments);
				if (type == typeof(Enumerable) || type == typeof(MemoryExtensions))
					return Linq(call, arguments);
				if (type == typeof(string))
					return Text(call, arguments);
				if (type == typeof(Math) && MathFunctions.TryGetValue(method.Name, out var math) && !arguments.Any(a => a.Type.IsEnum))
					return Pipe(math.InDouble ? Unpromoted(arguments[0]) : arguments[0], math.Function, arguments[1..].Select(a => math.InDouble ? Amount(a) : Write(a)));
				if (type == typeof(DateOnly) && method.Name == nameof(DateOnly.FromDateTime))
					return Pipe(arguments[0], SelectorDefaults.ToDateOnly);
				if (type == typeof(TimeOnly) && method.Name == nameof(TimeOnly.FromDateTime))
					return Pipe(arguments[0], SelectorDefaults.ToTimeOnly);
				if (DateAdditions.Contains(method.Name) && arguments.Length == 2 && (type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly) || type == typeof(TimeOnly)))
					return Pipe(arguments[0], method.Name, Amount(arguments[1]));
				if (method.Name == nameof(ToString) && call.Object is not null)
					return ToText(call, arguments);
				if (method.Name == nameof(Nullable<int>.GetValueOrDefault) && Nullable.GetUnderlyingType(call.Object?.Type ?? type) is { } value)
					return Pipe(arguments[0], SelectorDefaults.Coalesce, arguments.Length == 2 ? Write(arguments[1]) : Literal(call, Activator.CreateInstance(value), Lowest));
				if (method.Name == "get_Item" && arguments is [_, var index] && index.Type == typeof(int) && SelectorExpressions.TryGetEnumerableElementType(arguments[0].Type, out var element) && element == call.Type)
					return Pipe(arguments[0], SelectorDefaults.ElementAtIndex, Write(index));

				throw NoFunction(call);
			}

			private static NotSupportedException NoFunction(MethodCallExpression call)
				=> Unsupported(call, $"no function stands for this {Metadata.TypeDisplay.Name(call.Method.DeclaringType!)}.{call.Method.Name}");

			private string Linq(MethodCallExpression call, Expression[] arguments)
			{
				var name = call.Method.Name;
				if (name is nameof(Enumerable.ToList) or nameof(Enumerable.ToArray) or nameof(Enumerable.AsEnumerable) && arguments.Length == 1)
					return Write(arguments[0], Chain);
				if (SameInLinq.Contains(name) && arguments.Length <= 2 && arguments[1..].All(a => a is LambdaExpression || (a.Type == typeof(int) && name is nameof(Enumerable.Skip) or nameof(Enumerable.Take))))
					return Pipe(arguments[0], name, arguments[1..].Select(a => a is LambdaExpression ? Lambda(a) : Write(a)));
				if (name == nameof(Enumerable.ElementAt) || name == nameof(Enumerable.ElementAtOrDefault) && arguments[1].Type == typeof(int))
					return Pipe(arguments[0], SelectorDefaults.ElementAtIndex, Write(arguments[1]));

				if (name is nameof(Enumerable.First) or nameof(Enumerable.FirstOrDefault) or nameof(Enumerable.Last) or nameof(Enumerable.LastOrDefault))
				{
					var function = name.StartsWith(nameof(Enumerable.First), StringComparison.Ordinal) ? SelectorDefaults.ElementFirst : SelectorDefaults.ElementLast;
					if (arguments.Length == 1)
						return Pipe(arguments[0], function);
					if (arguments is [_, LambdaExpression])
						return $"{Pipe(arguments[0], SelectorDefaults.FilterWhere, Lambda(arguments[1]))}|{Function(function, [])}";
				}

				throw NoFunction(call);
			}

			private string Lambda(Expression argument)
			{
				var lambda = (LambdaExpression)argument;
				if (lambda.Parameters.Count != 1)
					throw Unsupported(lambda, "an element's index can't be read");
				return new Writer([.. scope, lambda.Parameters[0]]).Write(lambda.Body);
			}

			/// <summary>A value in a list is <c>In</c>, and a value in a collection of the row is <c>Any</c>.</summary>
			private string Contains(MethodCallExpression call, Expression[] arguments)
			{
				// Some overloads for spans have a comparer, null here.
				if (arguments.Length == 3 && IsValue(arguments[2]) && Evaluate(arguments[2]) is null)
					arguments = arguments[..2];
				if (arguments.Length != 2)
					throw NoFunction(call);

				var (source, value) = (arguments[0], arguments[1]);
				if (!SelectorExpressions.TryGetEnumerableElementType(source.Type, out var element) || element != value.Type)
					throw NoFunction(call);

				if (IsValue(source))
				{
					var list = Evaluate(source);
					if (list is HashSet<string> { Comparer: var comparer } && !comparer.Equals(EqualityComparer<string>.Default) && !comparer.Equals(StringComparer.Ordinal))
						throw Unsupported(call, "the set compares its texts in its own way, and In compares them exactly");
					var values = ((IEnumerable?)list ?? throw Unsupported(call, "the list is null")).Cast<object?>().Select(item => ListValue(call, item)).ToList();
					return values.Count > 0 ? Pipe(value, SelectorDefaults.In, values) : throw Unsupported(call, "the list is empty, and In needs a value");
				}

				if (source is NewArrayExpression { NodeType: ExpressionType.NewArrayInit } written)
					return Pipe(value, SelectorDefaults.In, written.Expressions.Select(item => IsValue(item) ? ListValue(call, Evaluate(item)) : Write(item)));

				// The value is read inside Any's argument, one level further in than the call.
				var inner = new Writer([.. scope, Expression.Parameter(value.Type)]);
				var (left, right) = inner.Compared(inner.Element, value);
				return Pipe(source, SelectorDefaults.FilterAny, [$"{left} == {right}"]);
			}

			private ParameterExpression Element => scope[^1];

			private static string ListValue(Expression call, object? value) => value switch
			{
				Enum name => EnumName(name) ?? throw Unsupported(call, $"{value} isn't a name of {Metadata.TypeDisplay.Name(value.GetType())}"),
				Guid id => SelectorLiteral.Format(id.ToString()),
				_ => Literal(call, value, Lowest),
			};

			private string Text(MethodCallExpression call, Expression[] arguments)
			{
				var name = call.Method.Name;
				if (name == nameof(string.Concat) && arguments.All(a => a is not NewArrayExpression && !SelectorExpressions.TryGetEnumerableElementType(a.Type, out _)))
					return Concat(call, arguments);
				if (name == nameof(string.Concat) && arguments is [NewArrayExpression { NodeType: ExpressionType.NewArrayInit } parts])
					return Concat(call, parts.Expressions);

				if (name == nameof(string.Join) && arguments.Length == 2 && arguments[0].Type == typeof(string))
				{
					if (arguments[1] is NewArrayExpression { NodeType: ExpressionType.NewArrayInit } texts && texts.Type == typeof(string[]))
						return Function(SelectorDefaults.StringJoin, [Write(arguments[0]), .. texts.Expressions.Select(t => Write(t))]);
					if (SelectorExpressions.TryGetEnumerableElementType(arguments[1].Type, out var element) && element == typeof(string))
						return Pipe(arguments[1], SelectorDefaults.StringJoin, Write(arguments[0]));
				}

				// A char works as a string only where both are compared exactly.
				if (name is nameof(string.Contains) or nameof(string.Replace) && arguments[1..].All(a => a.Type == typeof(char) && IsValue(a)))
					return Pipe(arguments[0], name, arguments[1..].Select(a => SelectorLiteral.Format(((char)Evaluate(a)!).ToString())));
				if (SameInStrings.Contains(name) && arguments.All(a => a.Type == typeof(string) || a.Type == typeof(int)))
					return Pipe(arguments[0], name, arguments[1..].Select(a => Write(a)));

				throw NoFunction(call);
			}

			private string ToText(MethodCallExpression call, Expression[] arguments)
			{
				if (arguments.Length == 1)
					return Pipe(arguments[0], SelectorDefaults.ToText);
				// Format always writes in the invariant culture, and ToString(format) in the current one.
				if (arguments is [_, var format, var provider] && format.Type == typeof(string) && IsValue(provider) && CultureInfo.InvariantCulture.Equals(Evaluate(provider)))
					return Pipe(arguments[0], SelectorDefaults.Format, Write(format));
				if (arguments.Length <= 3 && arguments[1].Type == typeof(string))
					throw Unsupported(call, "Format writes in the invariant culture. Say so in C# too: ToString(format, CultureInfo.InvariantCulture)");
				throw NoFunction(call);
			}

			/// <summary>A number for a function that computes in <see cref="double"/>, so <c>3</c> does for <c>3.0</c>.</summary>
			private string Amount(Expression argument)
				=> IsValue(argument) && Evaluate(argument) is double number && Math.Abs(number) < int.MaxValue && number == Math.Truncate(number)
					? SelectorLiteral.Format((int)number)
					: Write(Unpromoted(argument));

			private static string Literal(Expression part, object? value, int atLeast)
			{
				if (value is null)
					throw Unsupported(part, "null can only be compared, with == or !=");
				if (value is Enum)
					throw Unsupported(part, "an enum's value can only be compared");

				try
				{
					var text = SelectorLiteral.Format(value);
					return text[0] == '-' && atLeast == Chain ? $"({text})" : text;
				}
				catch (Exception e) when (e is NotSupportedException or ArgumentOutOfRangeException)
				{
					throw Unsupported(part, $"a value of type {Metadata.TypeDisplay.Name(value.GetType())}, '{value}', has no literal");
				}
			}

			/// <summary>Whether the expression has its value now: it reads neither the row, nor an element, nor the clock.</summary>
			private bool IsValue(Expression expression)
			{
				if (expression is ConstantExpression)
					return true;
				var finder = new RowReadFinder(scope);
				finder.Visit(expression);
				return !finder.Found;
			}

			private static object? Evaluate(Expression expression) => expression switch
			{
				ConstantExpression constant => constant.Value,
				// A captured variable is a field of the compiler's class. Reading it needs no compiled lambda.
				MemberExpression { Member: FieldInfo field, Expression: ConstantExpression { Value: { } owner } } => field.GetValue(owner),
				UnaryExpression { NodeType: ExpressionType.Convert } cast when Underlying(cast.Type) == Underlying(cast.Operand.Type) && cast.Type != cast.Operand.Type
					&& Nullable.GetUnderlyingType(cast.Type) is not null => Evaluate(cast.Operand),
				// Compiled, not interpreted: the interpreter can't call the methods for spans.
				_ => Expression.Lambda<Func<object?>>(Expression.Convert(expression, typeof(object))).Compile()(),
			};
		}

		private sealed class RowReadFinder(ParameterExpression[] scope) : ExpressionVisitor
		{
			public bool Found { get; private set; }

			[return: NotNullIfNotNull(nameof(node))]
			public override Expression? Visit(Expression? node) => Found ? node : base.Visit(node);

			protected override Expression VisitParameter(ParameterExpression node)
			{
				Found |= scope.Contains(node);
				return node;
			}

			protected override Expression VisitMember(MemberExpression node)
			{
				Found |= IsClock(node.Member);
				return base.VisitMember(node);
			}

			private static bool IsClock(MemberInfo member)
				=> member.DeclaringType == typeof(DateTime) && member.Name is nameof(DateTime.Now) or nameof(DateTime.UtcNow) or nameof(DateTime.Today)
					|| member.DeclaringType == typeof(DateTimeOffset) && member.Name is nameof(DateTimeOffset.Now) or nameof(DateTimeOffset.UtcNow);
		}
	}
}
