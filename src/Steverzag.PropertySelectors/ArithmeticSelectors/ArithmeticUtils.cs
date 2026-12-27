using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Steverzag.PropertySelectors.Metadata;

namespace Steverzag.PropertySelectors.ArithmeticSelectors
{
	internal class ArithmeticUtils
	{
		public static bool IsNumericType(Type type)
		{
			if (type == null)
				return false;

			type = Nullable.GetUnderlyingType(type) ?? type;

			return !type.IsEnum && Type.GetTypeCode(type) switch
			{
				TypeCode.Byte or TypeCode.SByte or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64 or TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or TypeCode.Decimal or TypeCode.Double or TypeCode.Single => true,
				_ => false,
			};
		}

		static readonly Dictionary<Type, int> _order = new()
			{
				{ typeof(byte), 1 },
				{ typeof(sbyte), 1 },

				{ typeof(short), 2 },
				{ typeof(ushort), 2 },

				{ typeof(int), 3 },
				{ typeof(uint), 3 },

				{ typeof(long), 4 },
				{ typeof(ulong), 4 },

				{ typeof(float), 5 },
				{ typeof(double), 6 },
				{ typeof(decimal), 7 }
			};

		private static Type GetWiderNumericType(Type a, Type b)
		{
			if (a == null || b == null)
				throw new ArgumentNullException();

			var aUnderlying = Nullable.GetUnderlyingType(a) ?? a;
			var bUnderlying = Nullable.GetUnderlyingType(b) ?? b;


			if (!_order.ContainsKey(aUnderlying) || !_order.ContainsKey(bUnderlying))
				throw new ArgumentException("Both types must be numeric");

			var wider = _order[aUnderlying] >= _order[bUnderlying] ? aUnderlying : bUnderlying;

			if (Nullable.GetUnderlyingType(a) != null || Nullable.GetUnderlyingType(b) != null)
				return typeof(Nullable<>).MakeGenericType(wider);

			return wider;
		}

		// The wider of the two types. When it can't hold the other's values, C#'s promotion (long for uint with int), or decimal
		// for ulong with a signed type, which C# doesn't compare. C# doesn't compare a decimal with a double or a float either:
		// those are compared as double, because a double can be NaN or too large for a decimal.
		internal static Type ComparisonType(Type a, Type b)
		{
			var wider = GetWiderNumericType(a, b);
			var aUnderlying = Nullable.GetUnderlyingType(a) ?? a;
			var bUnderlying = Nullable.GetUnderlyingType(b) ?? b;
			if (IsDecimalWithFloating(aUnderlying, bUnderlying))
				return Nullable.GetUnderlyingType(wider) is null ? typeof(double) : typeof(double?);

			var widerUnderlying = Nullable.GetUnderlyingType(wider) ?? wider;

			var sameSize = aUnderlying != bUnderlying && _order[aUnderlying] == _order[bUnderlying];
			var losesTheSign = IsUnsigned(widerUnderlying) && (IsSigned(aUnderlying) || IsSigned(bUnderlying));
			if (!sameSize && !losesTheSign)
				return wider;

			var promoted = Promote(aUnderlying, bUnderlying) ?? typeof(decimal);
			return widerUnderlying == wider ? promoted : typeof(Nullable<>).MakeGenericType(promoted);
		}

		// A floating value known when the expression is built (a literal or a name's) is compared with a decimal as a decimal if it
		// fits, so the decimal side stays exact and a database doesn't convert it.
		internal static Type ComparisonType(Expression a, Expression b)
			=> IsDecimalWithFloating(NullPropagation.Unwrap(a.Type), NullPropagation.Unwrap(b.Type)) && (FitsDecimal(a) || FitsDecimal(b))
				? DecimalFor(a.Type, b.Type)
				: ComparisonType(a.Type, b.Type);

		internal static Type DecimalFor(Type a, Type b)
			=> NullPropagation.IsNullableValue(a) || NullPropagation.IsNullableValue(b) ? typeof(decimal?) : typeof(decimal);

		internal static bool IsDecimalWithFloating(Type a, Type b)
			=> (a == typeof(decimal) && IsFloating(b)) || (b == typeof(decimal) && IsFloating(a));

		internal static bool FitsDecimal(Expression expression)
			=> IsFloating(NullPropagation.Unwrap(expression.Type)) && ValueSelectors.ParameterValue.TryRead(expression, out var value)
				&& (value is null || Fit(value, typeof(decimal)) is not null);

		public static Type? DeclaredType(IArithmeticOperationSelector operation)
		{
			// Read by the base constructor too, before the operands are set.
			var left = operation.LeftExpression?.Type;

			if (operation.Operator == ArithmeticOperator.Negation)
				return left is not null && IsNumericType(left) ? NegationType(left) : null;

			var right = operation.RightExpression?.Type;
			if (left is not null && right is not null && IsNumericType(left) && IsNumericType(right))
			{
				if (NumericLiteral(operation.RightExpression!) is { } rightLiteral && TargetForLiteral(rightLiteral.Value.GetType(), left) is { } rightTarget && Fit(rightLiteral.Value, rightTarget) is not null)
					right = rightTarget;
				else if (NumericLiteral(operation.LeftExpression!) is { } leftLiteral && TargetForLiteral(leftLiteral.Value.GetType(), right) is { } leftTarget && Fit(leftLiteral.Value, leftTarget) is not null)
					left = leftTarget;
			}
			if (left is null || right is null || !IsNumericType(left) || !IsNumericType(right)
				|| Promote(NullPropagation.Unwrap(left), NullPropagation.Unwrap(right)) is not { } common)
				return null;

			var nullable = NullPropagation.IsNullableValue(left) || NullPropagation.IsNullableValue(right)
				|| (operation.Operator is ArithmeticOperator.Division or ArithmeticOperator.Modulo && GuardsDivision(operation.RightExpression!));
			return nullable ? typeof(Nullable<>).MakeGenericType(common) : common;
		}

		internal static bool GuardsDivision(PropertySelector divisor)
			=> NumericLiteral(divisor) is not { } literal || Convert.ToDouble(literal.Value, System.Globalization.CultureInfo.InvariantCulture) == 0d;

		internal static (PropertySelector Operand, Type Type)? FindNonNumericOperand(PropertySelector left, Type? leftType, PropertySelector? right, Type? rightType)
		{
			if (leftType is not null && !IsNumericType(leftType))
				return (left, leftType);

			if (right is not null && rightType is not null && !IsNumericType(rightType))
				return (right, rightType);

			return null;
		}

		internal static string NonNumericDetail(ArithmeticOperator op, PropertySelector operand, Type type, PropertySelector left, Type? leftType, PropertySelector? right, Type? rightType)
		{
			var typeName = Metadata.TypeDisplay.Name(type);

			if (op == ArithmeticOperator.Negation)
				return $"'-' needs a numeric operand: '{operand}' is {typeName}." + EnumCastHint(operand, type);

			var detail = $"'{ArithmeticOperationFormatter.Symbol(op)}' needs numeric operands: '{operand}' is {typeName}." + EnumCastHint(operand, type);
			if (op == ArithmeticOperator.Subtraction && right is not null && IsDateDifferenceType(leftType) && IsDateDifferenceType(rightType))
				detail += $" For the time between two dates, use '{SelectorDefaults.DateDiffDays}({left}, {right})' (or {SelectorDefaults.DateDiffHours}, {SelectorDefaults.DateDiffMinutes}, {SelectorDefaults.DateDiffSeconds}).";

			return detail;
		}

		private static string EnumCastHint(PropertySelector operand, Type type)
		{
			var underlying = Nullable.GetUnderlyingType(type) ?? type;
			if (!underlying.IsEnum)
				return string.Empty;

			var cast = ArgumentConstraint.ConvertsImplicitly(Enum.GetUnderlyingType(underlying), typeof(int)) || Enum.GetUnderlyingType(underlying) == typeof(int)
				? SelectorDefaults.ToInt : SelectorDefaults.ToLong;
			return $" For its number, write '{operand}|{cast}()'.";
		}

		private static bool IsDateDifferenceType(Type? type)
		{
			var underlying = type is null ? null : Nullable.GetUnderlyingType(type) ?? type;
			return underlying == typeof(DateTime) || underlying == typeof(DateTimeOffset) || underlying == typeof(DateOnly);
		}

		internal static void RequireNumericOperands(IArithmeticOperationSelector operation, Expression left, Expression? right)
		{
			if (FindNonNumericOperand(operation.LeftExpression, left.Type, operation.RightExpression, right?.Type) is not { } bad)
				return;

			throw new SelectorParseException(SelectorErrorCode.TypeMismatch,
				NonNumericDetail(operation.Operator, bad.Operand, bad.Type, operation.LeftExpression, left.Type, operation.RightExpression, right?.Type),
				ArithmeticOperationFormatter.Format(operation),
				ArithmeticOperationFormatter.OperatorPosition(operation),
				operation.Operator == ArithmeticOperator.Negation ? "-" : ArithmeticOperationFormatter.Symbol(operation.Operator).ToString());
		}

		private static bool IsSigned(Type type) => type == typeof(sbyte) || type == typeof(short) || type == typeof(int) || type == typeof(long);

		private static bool IsUnsigned(Type type) => type == typeof(byte) || type == typeof(ushort) || type == typeof(uint) || type == typeof(ulong);

		private static bool IsFloating(Type type) => type == typeof(float) || type == typeof(double);

		internal static Type? Promote(Type a, Type b)
		{
			if (a == typeof(decimal) || b == typeof(decimal))
				return IsFloating(a) || IsFloating(b) ? null : typeof(decimal);
			if (a == typeof(double) || b == typeof(double))
				return typeof(double);
			if (a == typeof(float) || b == typeof(float))
				return typeof(float);
			if (a == typeof(ulong) || b == typeof(ulong))
				return IsSigned(a) || IsSigned(b) ? null : typeof(ulong);
			if (a == typeof(long) || b == typeof(long))
				return typeof(long);
			if (a == typeof(uint) || b == typeof(uint))
				return IsSigned(a) || IsSigned(b) ? typeof(long) : typeof(uint);
			return typeof(int);
		}

		internal static Type? NegationType(Type type)
		{
			var underlying = Nullable.GetUnderlyingType(type) ?? type;
			var negated = underlying == typeof(ulong) ? null
				: underlying == typeof(uint) ? typeof(long)
				: underlying == typeof(long) || underlying == typeof(decimal) || IsFloating(underlying) ? underlying
				: typeof(int);
			return negated is null ? null : Nullable.GetUnderlyingType(type) is null ? negated : typeof(Nullable<>).MakeGenericType(negated);
		}

		internal static Type CommonNumericType(IReadOnlyList<Type> types, Func<int, int, string> refused, bool promoteAlike = false)
		{
			Type? common = null;
			var commonIndex = 0;
			var nullable = false;
			for (var i = 0; i < types.Count; i++)
			{
				var underlying = Nullable.GetUnderlyingType(types[i]) ?? types[i];
				nullable |= underlying != types[i];
				if (common is null)
				{
					common = underlying;
					commonIndex = i;
					continue;
				}
				common = underlying == common && !promoteAlike ? common : Promote(common, underlying) ?? throw new InvalidOperationException(refused(commonIndex, i));
				commonIndex = underlying == common ? i : commonIndex;
			}
			if (common is null)
				throw new ArgumentException("No numeric types.");
			return nullable ? typeof(Nullable<>).MakeGenericType(common) : common;
		}

		internal static string CastHint(string a, Type aType, string b, Type bType)
		{
			var aUnderlying = Nullable.GetUnderlyingType(aType) ?? aType;
			var bUnderlying = Nullable.GetUnderlyingType(bType) ?? bType;
			if (aUnderlying == typeof(ulong) || bUnderlying == typeof(ulong))
				return $"Cast the ulong one: '{(aUnderlying == typeof(ulong) ? a : b)}|{SelectorDefaults.ToLong}()'.";
			return $"Cast the decimal one: '{(aUnderlying == typeof(decimal) ? a : b)}|{SelectorDefaults.ToDouble}()'.";
		}

		internal static string RefusedDetail(string what, string a, Type aType, string b, Type bType)
			=> $"{what} can't combine {Metadata.TypeDisplay.Name(Nullable.GetUnderlyingType(aType) ?? aType)} and {Metadata.TypeDisplay.Name(Nullable.GetUnderlyingType(bType) ?? bType)} without losing values: '{a}' is {Metadata.TypeDisplay.Name(aType)} and '{b}' is {Metadata.TypeDisplay.Name(bType)}. {CastHint(a, aType, b, bType)}";

		internal static ValueSelectors.ILiteralSelector? NumericLiteral(PropertySelector selector)
			=> selector is ValueSelectors.ILiteralSelector literal && selector.ChildSelector is null && IsNumericType(literal.Value.GetType()) ? literal : null;

		internal static Type? TargetForLiteral(Type literalType, Type others)
		{
			var other = Nullable.GetUnderlyingType(others) ?? others;
			if (literalType == other)
				return null;
			if (Promote(literalType, other) is null)
				return other;
			return (other == typeof(uint) || other == typeof(ulong)) && IsSigned(literalType) ? other : null;
		}

		internal static string DoesntFitDetail(string literal, Type target)
			=> $"The literal '{literal}' doesn't fit in {TypeNames.WithArticle(target)}, the type of the value it's combined with.";

		internal static void RequireLiteralsFit(PropertySelector left, Type leftType, PropertySelector right, Type rightType, string text, int operatorPosition, string symbol)
			=> AdaptLiterals([left, right], [leftType, rightType], [0, 1], [], (literal, target) =>
			{
				var error = new SelectorParseException(SelectorErrorCode.InvalidLiteral, DoesntFitDetail(literal.SourceToken ?? literal.ToString(), target),
					text, ReferenceEquals(literal, left) ? 0 : operatorPosition + symbol.Length + 1, literal.ToString());
				throw literal.SourceText is null ? error : error.At(literal);
			});

		internal static object? Fit(object value, Type target)
		{
			if (!IsFloating(target) && target != typeof(decimal) && (value is double or float or decimal))
				return null;
			if (target == typeof(decimal) && value is double or float)
				return FromDigits((IFormattable)value);
			try
			{
				return Convert.ChangeType(value, target, System.Globalization.CultureInfo.InvariantCulture);
			}
			catch (OverflowException)
			{
				return null;
			}
		}

		// The decimal a double's shortest text says, so 1.1 is 1.1. A cast depends on the version: .NET 10 rounds to about 15
		// digits, and .NET 11 keeps the binary value, 1.1000000000000000888.
		private static object? FromDigits(IFormattable floating)
			=> decimal.TryParse(floating.ToString("R", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Float,
				System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : null;

		internal static PropertySelector[] AdaptLiterals(IReadOnlyList<PropertySelector> arguments, IReadOnlyList<Type?> types,
			IEnumerable<int> valueIndexes, IEnumerable<Type?> extraTypes, Func<PropertySelector, Type, string> doesntFit)
		{
			var adapted = arguments.ToArray();
			var indexes = valueIndexes.ToList();
			var others = indexes.Where(i => NumericLiteral(arguments[i]) is null).Select(i => types[i]).Concat(extraTypes).ToList();
			if (others.Count == 0 || others.Any(t => t is null || !IsNumericType(t)))
				return adapted;

			Type? common = null;
			foreach (var type in others)
			{
				var underlying = Nullable.GetUnderlyingType(type!) ?? type!;
				common = common is null ? underlying : Promote(common, underlying);
				if (common is null)
					return adapted;
			}

			foreach (var i in indexes)
			{
				if (NumericLiteral(adapted[i]) is not { } literal || TargetForLiteral(literal.Value.GetType(), common!) is not { } target)
					continue;
				var converted = Fit(literal.Value, target);
				if (converted is null && Promote(literal.Value.GetType(), common!) is not null)
					continue;
				adapted[i] = literal.WithValue(converted ?? throw new CodedOperationException(SelectorErrorCode.InvalidLiteral, doesntFit(adapted[i], target)));
			}
			return adapted;
		}


		internal static Func<IReadOnlyList<PropertySelector>, Type?, IReadOnlyList<Type?>, PropertySelector[]> LiteralsTakeTheValuesType(
			string function, Func<int, IEnumerable<int>> valueIndexes, bool targetIsAValue = false)
			=> (arguments, target, types) => AdaptLiterals(arguments, types, valueIndexes(arguments.Count), targetIsAValue ? [target] : [],
				(literal, type) => $"{function}: {DoesntFitDetail(literal.ToString(), type)}");

		internal static string PairDetail(string function, string a, Type aType, string b, Type bType)
		{
			var aUnderlying = NullPropagation.Unwrap(aType);
			var bUnderlying = NullPropagation.Unwrap(bType);
			var hint = aUnderlying == typeof(ulong) || bUnderlying == typeof(ulong)
				? $"Cast the ulong one with '{SelectorDefaults.ToLong}()'."
				: $"Cast the decimal one with '{SelectorDefaults.ToDouble}()'.";
			return $"{function}: {a} is {TypeNames.WithArticle(aType)} and {b} is {TypeNames.WithArticle(bType)}, and the two don't combine without losing values. {hint}";
		}

		public static Type GetWiderNumericType(params List<Type?> types)
		{
			if (types == null || types.Count == 0)
				throw new ArgumentException("Types list cannot be null or empty");
			Type? wider = null;
			foreach (var type in types)
			{
				if (type == null)
					continue;
				if (!IsNumericType(type))
					throw new ArgumentException($"Type {Metadata.TypeDisplay.Name(type)} is not numeric");
				if (wider == null)
				{
					wider = type;
				}
				else
				{
					wider = GetWiderNumericType(wider, type);
				}
			}
			if (wider == null)
				throw new ArgumentException("No valid numeric types found in the list");
			return wider;
		}
	}
}
