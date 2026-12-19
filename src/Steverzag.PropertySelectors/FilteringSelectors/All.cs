using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.FilteringSelectors;

internal static class All
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([ArgumentConstraint.Bool], ResultTypes.Fixed(typeof(bool)),
			Implementations.Bind(SelectorDefaults.FilterAll, MethodInfos.AllMethodInfo))
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.FilterAll, Table,
		new() { Arguments = ArgumentScope.TargetElement, Category = FunctionCategory.Filtering });
}
