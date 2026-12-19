using System.Linq.Expressions;
using System.Reflection;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.FilteringSelectors
{
	internal static class Implementations
	{
		internal static Type? FilteredType(Type? target)
			=> ResultTypes.ElementOf(target) is { } element ? TypeLookups.EnumerableOf(element) : null;

		internal static Func<IReadOnlyList<PropertySelector>, Func<Expression?, Expression>> Bind(string function, MethodInfo method)
			=> arguments =>
			{
				CheckCondition(function, arguments[0], arguments[0].Type);

				return target => Building(function, arguments, () =>
				{
					if (target is null || !SelectorExpressions.TryGetEnumerableElementType(target.Type, out var element) || element is null)
						throw new InvalidOperationException("Target is not an enumerable type.");

					var item = Expression.Parameter(element, "x");
					var condition = SelectorExpressions.CreateMemberAccess(item, arguments[0]);
					CheckCondition(function, arguments[0], condition.Type);

					return Expression.Call(method.MakeGenericMethod(element), target, Expression.Lambda(condition, item));
				});
			};

		internal static MethodCallExpression CreateAnyFunction(this Expression target)
		{
			if (!SelectorExpressions.TryGetEnumerableElementType(target.Type, out var element) || element is null)
				throw new InvalidOperationException("Target is not an enumerable type.");

			return Expression.Call(MethodInfos.AnyMethodInfo.MakeGenericMethod(element), target);
		}

		private static void CheckCondition(string function, PropertySelector argument, Type? type)
		{
			if (type is null || type == typeof(bool))
				return;

			var text = argument.ToString();
			if (type == typeof(bool?))
				throw new InvalidOperationException(
					$"{function}: the condition ('{text}') is bool?, and a condition must be bool. Write '{text} == true' (null counts as false) or '{text} != false' (null counts as true).");

			throw new InvalidOperationException($"{function}: the condition ('{text}') must be a bool, not {TypeNames.WithArticle(type)}.");
		}

		private static Expression Building(string function, IReadOnlyList<PropertySelector> arguments, Func<Expression> build)
		{
			try
			{
				return build();
			}
			catch (InvalidOperationException e)
			{
				throw SignatureResolver.BuildError(function, arguments, e);
			}
		}
	}
}
