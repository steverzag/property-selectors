namespace Steverzag.PropertySelectors.Serialization
{
	internal static class PropertySelectorBinding
	{
		internal static PropertySelector? Parse(string text) => text;

		internal static PropertySelector ParseValue(string text)
			=> Parse(text) ?? throw new SelectorParseException(SelectorErrorCode.Syntax,
				"The selector is empty. The empty selector is the root itself, which has no value to bind here: leave the value out instead.", text);

		internal static bool TryParse(string? text, out PropertySelector result)
		{
			if (string.IsNullOrEmpty(text))
			{
				result = null!;
				return false;
			}

			try
			{
				result = Parse(text)!;
				return true;
			}
			catch (SelectorParseException)
			{
				result = null!;
				return false;
			}
		}

		internal static NotSupportedException GenericFormNotBound(Type type)
			=> new($"A selector binds only as {nameof(PropertySelector)}, not {type.Name.Split('`')[0]}<{string.Join(", ", type.GetGenericArguments().Select(t => t.Name))}>: "
				+ $"binding can't know which {nameof(SelectorPolicy)} applies. Bind {nameof(PropertySelector)} and convert it with policy.Parse<T>(selector.ToString()) or ToGeneric<T>().");
	}
}
