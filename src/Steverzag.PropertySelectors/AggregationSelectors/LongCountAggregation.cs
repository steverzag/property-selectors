using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.AggregationSelectors;

internal static class LongCountAggregation
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([], ResultTypes.Fixed(typeof(long)),
			_ => target => target!.CreateAggregateLongCountFunction())
		{ Target = ArgumentConstraint.Collection },
		new([ArgumentConstraint.Bool], ResultTypes.Fixed(typeof(long)),
			FilteringSelectors.Implementations.Bind(SelectorDefaults.LongCountAggregateFunction, MethodInfos.LongCountPredicateMethodInfo))
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.LongCountAggregateFunction, Table,
		new() { Arguments = ArgumentScope.TargetElement, Category = FunctionCategory.Aggregation });
}
