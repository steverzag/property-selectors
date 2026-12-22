using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.FilteringSelectors;

internal static class DistinctBy
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([ArgumentConstraint.Any], (t, _) => Implementations.FilteredType(t), Implementations.BindDistinctBy)
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.FilterDistinctBy, Table,
		new() { Arguments = ArgumentScope.TargetElement, Category = FunctionCategory.Filtering });
}
