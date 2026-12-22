using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.FilteringSelectors;

internal static class Skip
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([Implementations.Count], (t, _) => Implementations.FilteredType(t),
			Implementations.BindCount(SelectorDefaults.FilterSkip, MethodInfos.SkipMethodInfo))
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.FilterSkip, Table,
		new() { Category = FunctionCategory.Filtering });
}
