using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.FilteringSelectors;

internal static class Take
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([Implementations.Count], (t, _) => Implementations.FilteredType(t),
			Implementations.BindCount(SelectorDefaults.FilterTake, MethodInfos.TakeMethodInfo))
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.FilterTake, Table,
		new() { Category = FunctionCategory.Filtering });
}
