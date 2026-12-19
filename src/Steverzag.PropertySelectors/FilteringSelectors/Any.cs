using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.FilteringSelectors;

internal static class Any
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([], ResultTypes.Fixed(typeof(bool)),
			_ => target => target!.CreateAnyFunction())
		{ Target = ArgumentConstraint.Collection },
		new([ArgumentConstraint.Bool], ResultTypes.Fixed(typeof(bool)),
			Implementations.Bind(SelectorDefaults.FilterAny, MethodInfos.AnyPredicateMethodInfo))
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.FilterAny, Table,
		new() { Arguments = ArgumentScope.TargetElement, Category = FunctionCategory.Filtering });
}
