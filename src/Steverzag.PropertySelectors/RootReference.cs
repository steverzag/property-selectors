using System.Linq.Expressions;

namespace Steverzag.PropertySelectors
{
	internal static class RootReference
	{
		[ThreadStatic]
		private static Type? _type;

		internal static Type? Type => _type;

		internal static T From<T>(Type root, Func<T> parse) => _type is null ? Under(root, parse) : parse();

		internal static T Under<T>(Type root, Func<T> parse)
		{
			var previous = _type;
			_type = root;
			try
			{
				return parse();
			}
			finally
			{
				_type = previous;
			}
		}

		internal static bool IsReference(string part)
			=> part.StartsWith(SelectorDefaults.RootReference, StringComparison.Ordinal)
				&& (part.Length == SelectorDefaults.RootReference.Length || part[SelectorDefaults.RootReference.Length] == '.');

		internal static PropertySelector Create<T>(string part)
			=> new RootSelector<T>(part, Path(part, path => PropertySelectorUtils.CreatePropertySegment(path, _type ?? typeof(T))), _type ?? typeof(T));

		internal static PropertySelector Create(string part)
		{
			var path = Path(part, path => new PropertySelector(path) { SourceText = part, SourceOffset = SelectorDefaults.RootReference.Length + 1 });
			if (path is not null)
				SelectorLimits.TrackPath(path);
			return new RootSelector(part, path);
		}

		private static PropertySelector? Path(string part, Func<string, PropertySelector> create)
		{
			var start = SelectorDefaults.RootReference.Length + 1;
			if (part.Length < start)
				return null;

			try
			{
				PropertySelectorUtils.ValidatePropertyPath(part[start..]);
				return create(part[start..]);
			}
			catch (SelectorParseException e)
			{
				throw e.Within(part, start);
			}
		}

		internal static Expression Read(PropertySelector? path)
		{
			var root = SelectorExpressions.OutermostRoot
				?? throw new ArgumentNullException("target", $"'{SelectorDefaults.RootReference}' needs a target expression.");
			return path is null ? root : path.PropertyAccess(root);
		}

		internal static SelectorParseException AfterPipe(string part)
			=> new(SelectorErrorCode.Syntax, $"'{SelectorDefaults.RootReference}' can't follow '{SelectorDefaults.PropertyDelimiter}': it would discard the value before it.",
				part, 0, SelectorDefaults.RootReference);
	}

	internal interface IRootSelector;

	internal sealed record RootSelector<T> : PropertySelector<T>, IRootSelector
	{
		internal RootSelector(string text, PropertySelector? path, Type root)
		{
			PlainValue = text;
			PartType = path is null ? root : path.PartType;
			MayBeNull = path?.MayBeNull ?? false;
			PropertyAccess = _ => RootReference.Read(path);
			if (path is not null)
				SelectorPolicy.RememberAs(path, this);
		}
	}

	internal sealed record RootSelector : PropertySelector, IRootSelector
	{
		internal RootSelector(string text, PropertySelector? path)
		{
			PlainValue = text;
			PropertyAccess = _ => RootReference.Read(path);
		}
	}
}
