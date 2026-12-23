namespace Steverzag.PropertySelectors
{
	internal static class ReservedSyntax
	{
		internal static SelectorParseException ReservedPrefix(string text, int position)
			=> new(SelectorErrorCode.Syntax, $"'{SelectorDefaults.ReservedPrefix}' is reserved; write it inside a quoted string to use it as text.",
				text, position, SelectorDefaults.ReservedPrefix.ToString());
	}
}
