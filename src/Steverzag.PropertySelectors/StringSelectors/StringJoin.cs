using Steverzag.PropertySelectors.ConversionSelectors;
using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.StringSelectors;

internal static class StringJoin
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([ArgumentConstraint.String], ResultTypes.Fixed(typeof(string)),
			p => target => target!.CreateCollectionJoinFunction(p[0]))
		{ Target = ArgumentConstraint.StringCollection, Hint = CollectionHint },
		new([ArgumentConstraint.String, ArgumentConstraint.String], ResultTypes.Fixed(typeof(string)),
			p => target => target.CreateStringJoinFunction(p[0], [.. p.Skip(1)]))
		{ Rest = ArgumentConstraint.String, Piped = PipedForm.Rejected, Hint = SeparateHint },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.StringJoin, Table,
		new() { Category = FunctionCategory.String });

	private static string? CollectionHint(IReadOnlyList<PropertySelector> arguments, Type? target, IReadOnlyList<Type?> types)
	{
		if (ResultTypes.ElementOf(target) is not { } element)
			return $"To join separate strings, start the chain with it: '{SelectorDefaults.StringJoin}(separator, first, second)'.";
		if (element == typeof(string))
			return null;

		return Casts.ToText.Signatures[0].Target.Accepts(element)
			? $"Turn each element into text first: '{SelectorDefaults.ProjectSelect}($|{SelectorDefaults.ToText}())'."
			: FormatFunction.Suggested(element) is { } format
			? $"Turn each element into text first: '{SelectorDefaults.ProjectSelect}($|{format})'."
			: $"Choose the text of each element first, with '{SelectorDefaults.ProjectSelect}(…)'.";
	}

	private static string? SeparateHint(IReadOnlyList<PropertySelector> arguments, Type? target, IReadOnlyList<Type?> types)
	{
		if (arguments.Count != 2)
			return null;

		var collection = types[1] is { } second && NullPropagation.IsCollection(second) ? 1
			: types[0] is { } first && NullPropagation.IsCollection(first) ? 0 : -1;
		return collection < 0 ? null
			: $"To join a collection, pipe it: '{arguments[collection]}|{SelectorDefaults.StringJoin}({arguments[1 - collection]})'.";
	}
}
