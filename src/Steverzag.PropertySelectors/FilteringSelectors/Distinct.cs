using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.FilteringSelectors;

internal static class Distinct
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([], (t, _) => Implementations.FilteredType(t), _ => target => target!.CreateDistinctFunction())
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.FilterDistinct, Table,
		new() { Category = FunctionCategory.Filtering });
}
