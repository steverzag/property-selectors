using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.FilteringSelectors;

internal static class Where
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([ArgumentConstraint.Bool], (t, _) => Implementations.FilteredType(t),
			Implementations.Bind(SelectorDefaults.FilterWhere, MethodInfos.WhereMethodInfo))
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.FilterWhere, Table,
		new() { Arguments = ArgumentScope.TargetElement, Category = FunctionCategory.Filtering });
}
