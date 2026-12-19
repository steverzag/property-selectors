using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.AggregationSelectors;

internal static class CountAggregation
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([], ResultTypes.Fixed(typeof(int)),
			_ => target => target!.CreateAggregateCountFunction())
		{ Target = ArgumentConstraint.Collection },
		new([ArgumentConstraint.Bool], ResultTypes.Fixed(typeof(int)),
			FilteringSelectors.Implementations.Bind(SelectorDefaults.CountAggregateFunction, MethodInfos.CountPredicateMethodInfo))
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.CountAggregateFunction, Table,
		new() { Arguments = ArgumentScope.TargetElement, Category = FunctionCategory.Aggregation });
}
