using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using Steverzag.PropertySelectors.Metadata;
using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.ValueSelectors;

namespace Steverzag.PropertySelectors.ConversionSelectors;

internal static class FormatFunction
{
	// "D999999999" would build a text of two gigabytes, and the format can come from a request.
	private const int MaxPrecision = 99;

	private static readonly ArgumentConstraint Formattable = ArgumentConstraint.Family("a number, a date, a time or a TimeSpan",
		type => ArgumentConstraint.Numeric.Accepts(type) || ArgumentConstraint.DateLike.Accepts(type) || type == typeof(TimeSpan));

	private static readonly MethodInfo CheckedMethodInfo = typeof(FormatFunction).GetMethod(nameof(Checked), BindingFlags.NonPublic | BindingFlags.Static)!;

	private static readonly PropertyInfo InvariantCulture = typeof(CultureInfo).GetProperty(nameof(CultureInfo.InvariantCulture))!;

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.Format,
	[
		new([ArgumentConstraint.String], ResultTypes.Fixed(typeof(string)), arguments => target => Build(target, arguments))
		{ Target = Formattable, AdaptLiterals = CheckLiteral },
	], new() { Category = FunctionCategory.Conversion });

	/// <summary>The call to suggest for a type that needs a format, or null if it needs none or <c>Format</c> can't be used on it here.</summary>
	internal static string? Suggested(Type? type)
	{
		if (type is null)
			return null;

		type = NullPropagation.Unwrap(type);
		var format = type == typeof(TimeOnly) ? "HH:mm"
			: ArgumentConstraint.DateLike.Accepts(type) ? "yyyy-MM-dd"
			: type == typeof(TimeSpan) ? "c"
			: type == typeof(double) || type == typeof(float) ? "0.00" : null;
		return format is null || !SelectorRegistry.IsUsableAfter(type, SelectorDefaults.Format) ? null : $"{SelectorDefaults.Format}(\"{format}\")";
	}

	private static PropertySelector[] CheckLiteral(IReadOnlyList<PropertySelector> arguments, Type? target, IReadOnlyList<Type?> types)
	{
		if (target is not null && arguments[0] is ILiteralSelector { Value: string format } && Error(format, target) is { } error)
			throw new CodedOperationException(SelectorErrorCode.InvalidLiteral, error);

		return [.. arguments];
	}

	private static MethodCallExpression Build(Expression? target, IReadOnlyList<PropertySelector> arguments)
	{
		if (target is null)
			throw new CodedOperationException(SelectorErrorCode.Syntax, $"{SelectorDefaults.Format}() formats the value piped to it, as in 'Created|{SelectorDefaults.Format}(\"yyyy-MM\")'.");

		var format = SelectorExpressions.ResolveArgument(target, arguments[0]);
		var value = NullPropagation.IsNullableValue(target.Type) ? Expression.Property(target, nameof(Nullable<int>.Value)) : target;

		if (!ParameterValue.TryRead(format, out var known))
			format = Expression.Call(CheckedMethodInfo, format);
		else if (known is string text && Error(text, value.Type) is { } error)
			throw SignatureResolver.BuildError(SelectorDefaults.Format, arguments, new CodedOperationException(SelectorErrorCode.InvalidLiteral, error));

		// The property, not a constant: EF Core refuses a constant CultureInfo in a projection.
		return Expression.Call(value, value.Type.GetMethod(nameof(ToString), [typeof(string), typeof(IFormatProvider)])!,
			format, Expression.Property(null, InvariantCulture));
	}

	private static string? Error(string format, Type type)
	{
		if (AsksForTooManyDigits(format))
			return $"{SelectorDefaults.Format}: '{format}' asks for more than {MaxPrecision} digits.";

		type = NullPropagation.Unwrap(type);
		try
		{
			_ = Sample(type).ToString(format, CultureInfo.InvariantCulture);
			return null;
		}
		catch (FormatException)
		{
			return $"{SelectorDefaults.Format}: '{format}' isn't a format for {TypeNames.WithArticle(type)}.";
		}
	}

	private static IFormattable Sample(Type type)
	{
		var moment = new DateTime(2000, 1, 2, 3, 4, 5, DateTimeKind.Utc);
		return type == typeof(DateTime) ? moment
			: type == typeof(DateTimeOffset) ? new DateTimeOffset(moment)
			: type == typeof(DateOnly) ? DateOnly.FromDateTime(moment)
			: type == typeof(TimeOnly) ? TimeOnly.FromDateTime(moment)
			: type == typeof(TimeSpan) ? moment.TimeOfDay
			: (IFormattable)Convert.ChangeType(1, type, CultureInfo.InvariantCulture);
	}

	private static string? Checked(string? format)
		=> format is null || !AsksForTooManyDigits(format) ? format
			: throw new FormatException($"{SelectorDefaults.Format}: '{format}' asks for more than {MaxPrecision} digits.");

	// A standard numeric format is one letter and its precision. In any other format each digit is written out.
	private static bool AsksForTooManyDigits(string format)
		=> format.Length > 3 && char.IsAsciiLetter(format[0]) && format.AsSpan(1).IndexOfAnyExceptInRange('0', '9') < 0
			&& format.AsSpan(1).TrimStart('0').Length > 2;
}
