using System.Linq.Expressions;
using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.ProjectionSelectors;

internal static class Select
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([ArgumentConstraint.Any], (_, a) => a[0] is { } value ? TypeLookups.EnumerableOf(value) : null, Bind)
		{ Target = ArgumentConstraint.Collection },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.ProjectSelect, Table,
		new() { Arguments = ArgumentScope.TargetElement, Category = FunctionCategory.Projection });

	private static Func<Expression?, Expression> Bind(IReadOnlyList<PropertySelector> arguments)
		=> target => FilteringSelectors.Implementations.Building(SelectorDefaults.ProjectSelect, arguments, () =>
		{
			var item = Expression.Parameter(FilteringSelectors.Implementations.ElementOf(target), "x");
			var value = SelectorExpressions.CreateMemberAccess(item, arguments[0]);

			return Expression.Call(MethodInfos.SelectMethodInfo.MakeGenericMethod(item.Type, value.Type), target!, Expression.Lambda(value, item));
		});
}
