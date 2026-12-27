using System.Linq.Expressions;
using System.Reflection;
using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.ConversionSelectors;

internal static class Casts
{
	// Types whose text needs no format.
	private static readonly ArgumentConstraint PlainText = ArgumentConstraint.Family("an integer, a decimal, a boolean, an enum or a Guid",
		type => type == typeof(decimal) || type == typeof(bool) || type == typeof(Guid) || type.IsEnum || ArgumentConstraint.Integer.Accepts(type));

	private static readonly ArgumentConstraint NumberOrEnum = ArgumentConstraint.Family("a number or an enum",
		type => type.IsEnum || ArgumentConstraint.Numeric.Accepts(type));

	internal static readonly BuiltInFunction ToInt = To(SelectorDefaults.ToInt, typeof(int), NumberOrEnum, Whole);
	internal static readonly BuiltInFunction ToLong = To(SelectorDefaults.ToLong, typeof(long), NumberOrEnum, Whole);
	internal static readonly BuiltInFunction ToDouble = To(SelectorDefaults.ToDouble, typeof(double), ArgumentConstraint.Numeric, Widen);
	internal static readonly BuiltInFunction ToDecimal = To(SelectorDefaults.ToDecimal, typeof(decimal), ArgumentConstraint.Integer, Widen);

	internal static readonly BuiltInFunction ToText = new(SelectorDefaults.ToText,
	[
		new([], (_, _) => typeof(string), _ => target => Text(Piped(target, SelectorDefaults.ToText))) { Target = PlainText, Hint = TextHint },
	], new() { Category = FunctionCategory.Conversion });

	private static string? TextHint(IReadOnlyList<PropertySelector> arguments, Type? target, IReadOnlyList<Type?> types)
		=> FormatFunction.Suggested(target) is { } format ? $"Say which format: '{format}'." : null;

	private static readonly ArgumentConstraint DateAndTime = ArgumentConstraint.Family("a DateTime or a DateTimeOffset",
		type => type == typeof(DateTime) || type == typeof(DateTimeOffset));

	private static readonly MethodInfo DateOnlyFromDateTime = typeof(DateOnly).GetMethod(nameof(DateOnly.FromDateTime), [typeof(DateTime)])!;

	private static readonly MethodInfo TimeOnlyFromDateTime = typeof(TimeOnly).GetMethod(nameof(TimeOnly.FromDateTime), [typeof(DateTime)])!;

	private static readonly MethodInfo TimeOnlyFromTimeSpan = typeof(TimeOnly).GetMethod(nameof(TimeOnly.FromTimeSpan), [typeof(TimeSpan)])!;

	// For a DateTimeOffset, both read it at its own offset. EF Core translates .Date and .TimeOfDay on SQL Server, but not .DateTime.
	internal static readonly BuiltInFunction ToDateOnly = To(SelectorDefaults.ToDateOnly, typeof(DateOnly), DateAndTime, (value, _) =>
		Expression.Call(DateOnlyFromDateTime, value.Type == typeof(DateTimeOffset) ? Expression.Property(value, nameof(DateTimeOffset.Date)) : value));

	internal static readonly BuiltInFunction ToTimeOnly = To(SelectorDefaults.ToTimeOnly, typeof(TimeOnly), DateAndTime, (value, _) =>
		value.Type == typeof(DateTimeOffset)
			? Expression.Call(TimeOnlyFromTimeSpan, Expression.Property(value, nameof(DateTimeOffset.TimeOfDay)))
			: Expression.Call(TimeOnlyFromDateTime, value));

	private static BuiltInFunction To(string name, Type result, ArgumentConstraint target, Func<Expression, Type, Expression> build) => new(name,
	[
		new([], (piped, _) => piped is null ? null : NullPropagation.LiftIfAnyNullable(result, [piped]), _ => value => build(Piped(value, name), result)) { Target = target },
	], new() { Category = FunctionCategory.Conversion });

	private static Expression Piped(Expression? target, string name)
	{
		if (target is null)
		{
			throw new CodedOperationException(SelectorErrorCode.Syntax, $"{name}() converts the value piped to it, as in 'Quantity|{name}()'.");
		}
		return NullPropagation.IsNullableValue(target.Type) ? Expression.Property(target, nameof(Nullable<int>.Value)) : target;
	}

	private static Expression Whole(Expression value, Type result)
	{
		if (value.Type.IsEnum)
			value = Expression.Convert(value, Enum.GetUnderlyingType(value.Type));
		return value.Type == result ? value : Expression.ConvertChecked(value, result);
	}

	private static Expression Widen(Expression value, Type result) => value.Type == result ? value : Expression.Convert(value, result);

	// On an enum or a Guid, C# calls object's method, and EF Core translates an enum's text only from that one.
	private static Expression Text(Expression value)
		=> Expression.Call(value, (value.Type.IsEnum || value.Type == typeof(Guid) ? typeof(object) : value.Type).GetMethod(nameof(ToString), Type.EmptyTypes)!);
}
