using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.ValueSelectors;
using System.Globalization;
using System.Linq.Expressions;

namespace Steverzag.PropertySelectors.DateSelectors;

internal static class DateTimeLiteral
{
	internal static readonly IReadOnlyList<FunctionSignature> Table = [DateLiterals.Signature(SelectorDefaults.DateTimeLiteral, DateLiterals.ParseDateTime)];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.DateTimeLiteral, Table,
		new() { Piped = PipedForm.Rejected, Category = FunctionCategory.Date });
}

internal static class DateTimeOffsetLiteral
{
	internal static readonly IReadOnlyList<FunctionSignature> Table = [DateLiterals.Signature(SelectorDefaults.DateTimeOffsetLiteral, DateLiterals.ParseDateTimeOffset)];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.DateTimeOffsetLiteral, Table,
		new() { Piped = PipedForm.Rejected, Category = FunctionCategory.Date });
}

internal static class DateOnlyLiteral
{
	internal static readonly IReadOnlyList<FunctionSignature> Table = [DateLiterals.Signature(SelectorDefaults.DateOnlyLiteral, DateLiterals.ParseDateOnly)];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.DateOnlyLiteral, Table,
		new() { Piped = PipedForm.Rejected, Category = FunctionCategory.Date });
}

internal static class TimeOnlyLiteral
{
	internal static readonly IReadOnlyList<FunctionSignature> Table = [DateLiterals.Signature(SelectorDefaults.TimeOnlyLiteral, DateLiterals.ParseTimeOnly)];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.TimeOnlyLiteral, Table,
		new() { Piped = PipedForm.Rejected, Category = FunctionCategory.Date });
}

internal static class TimeSpanLiteral
{
	internal static readonly IReadOnlyList<FunctionSignature> Table = [DateLiterals.Signature(SelectorDefaults.TimeSpanLiteral, DateLiterals.ParseTimeSpan, asParameter: true)];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.TimeSpanLiteral, Table,
		new() { Piped = PipedForm.Rejected, Category = FunctionCategory.Date });
}

internal static class DateLiterals
{
	internal static DateTime ParseDateTime(string text) => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
	internal static DateTimeOffset ParseDateTimeOffset(string text)
	{
		if (DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).Kind == DateTimeKind.Unspecified)
			throw new FormatException("It needs Z or an offset: 2026-11-27T14:30:00Z, 2026-11-27T14:30:00+02:00.");

		return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);
	}

	internal static DateOnly ParseDateOnly(string text) => DateOnly.Parse(text, CultureInfo.InvariantCulture);
	internal static TimeOnly ParseTimeOnly(string text) => TimeOnly.Parse(text, CultureInfo.InvariantCulture);

	// Not TimeSpan.Parse, which reads "24:00:00" as 24 days. Both read "90" as 90 days, so a ':' is needed.
	internal static TimeSpan ParseTimeSpan(string text)
		=> text.Contains(':') && TimeSpan.TryParseExact(text, "c", CultureInfo.InvariantCulture, out var value) ? value
			: throw new FormatException("Write hours, minutes and seconds, after any days: 01:30:00, 1.02:00:00 (26 hours). Hours go up to 23.");

	// A duration is sent as a query parameter. Written into the query, EF Core drops its days and its sign for a SQL Server time column, with no error.
	internal static FunctionSignature Signature<TValue>(string token, Func<string, TValue> parse, bool asParameter = false) =>
		new([ArgumentConstraint.StringLiteral], ResultTypes.Fixed(typeof(TValue)), parameters =>
		{
			var text = (string)((ILiteralSelector)parameters[0]).Value;

			TValue value;
			try
			{
				value = parse(text);
			}
			catch (FormatException e)
			{
				throw new CodedArgumentException(SelectorErrorCode.InvalidLiteral, $"Invalid {token} literal \"{text}\": {e.Message}", e);
			}

			return _ => asParameter ? ParameterValue.Create(value, typeof(TValue)) : Expression.Constant(value, typeof(TValue));
		});
}
