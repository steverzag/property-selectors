namespace Steverzag.PropertySelectors
{
	internal static class ElementReference
	{
		[ThreadStatic]
		private static int _depth;

		internal static bool InScope => _depth > 0;

		internal static T Within<T>(bool elementScoped, Func<T> parse)
		{
			if (!elementScoped)
				return parse();

			_depth++;
			try
			{
				return parse();
			}
			finally
			{
				_depth--;
			}
		}

		internal static bool IsReference(string part)
			=> part.Length > 0 && part[0] == SelectorDefaults.ElementReference && (part.Length == 1 || part[1] == '.');

		internal static bool IsLexicalReference(string text, int index)
		{
			var previous = index - 1;
			while (previous >= 0 && char.IsWhiteSpace(text[previous]))
				previous--;
			if (previous >= 0 && text[previous] is not ('(' or ',' or '|' or '+' or '-' or '*' or '/' or '%' or '<' or '>' or '=' or '!' or '&'))
				return false;

			var next = index + 1;
			if (string.CompareOrdinal(text, index, SelectorDefaults.RootReference, 0, SelectorDefaults.RootReference.Length) == 0)
				next = index + SelectorDefaults.RootReference.Length;
			if (next >= text.Length)
				return true;

			var c = text[next];
			if (c == '.')
				return next + 1 < text.Length && (char.IsLetter(text[next + 1]) || text[next + 1] is '_' or SelectorDefaults.PropertyNameEscape);

			return char.IsWhiteSpace(c) || c is ')' or ',' or '|' or '+' or '-' or '*' or '/' or '%' or '<' or '>' or '=' or '!' or '&';
		}

		internal static PropertySelector Create<T>(string part)
		{
			CheckScope(part);
			if (part.Length == 1)
				return new ElementSelector<T>();

			var path = part[2..];
			try
			{
				PropertySelectorUtils.ValidatePropertyPath(path);
				return new PropertySelector<T>(path) { ElementPrefixed = true };
			}
			catch (SelectorParseException e)
			{
				throw e.Within(part, 2);
			}
		}

		internal static PropertySelector Create(string part)
		{
			CheckScope(part);
			if (part.Length == 1)
				return new ElementSelector();

			var path = part[2..];
			try
			{
				PropertySelectorUtils.ValidatePropertyPath(path);
			}
			catch (SelectorParseException e)
			{
				throw e.Within(part, 2);
			}

			var selector = new PropertySelector(path) { ElementPrefixed = true, SourceText = part, SourceOffset = 2 };
			SelectorLimits.TrackPath(selector);
			return selector;
		}

		private static void CheckScope(string part)
		{
			if (!InScope)
				throw new SelectorParseException(SelectorErrorCode.Syntax,
					$"'{SelectorDefaults.ElementReference}' is the element of a collection, and works only inside the argument of a function that reads each element, such as {SelectorDefaults.FilterWhere}(), {SelectorDefaults.FilterAny}() or {SelectorDefaults.SumAggregateFunction}(): 'Lines{SelectorDefaults.PropertyDelimiter}{SelectorDefaults.FilterWhere}($.Quantity > 5)'.",
					part, 0, SelectorDefaults.ElementReference.ToString());
		}

		internal static SelectorParseException AfterPipe(string part)
			=> new(SelectorErrorCode.Syntax, $"'{SelectorDefaults.ElementReference}' can't follow '{SelectorDefaults.PropertyDelimiter}': it would discard the value before it.",
				part, 0, SelectorDefaults.ElementReference.ToString());
	}

	internal sealed record ElementSelector<T> : PropertySelector<T>
	{
		internal ElementSelector()
		{
			PlainValue = SelectorDefaults.ElementReference.ToString();
		}
	}

	internal sealed record ElementSelector : PropertySelector
	{
		internal ElementSelector()
		{
			PlainValue = SelectorDefaults.ElementReference.ToString();
		}
	}
}
