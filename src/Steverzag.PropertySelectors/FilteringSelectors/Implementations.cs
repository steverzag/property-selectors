using System.Linq.Expressions;
using System.Reflection;
using Steverzag.PropertySelectors.ArithmeticSelectors;
using Steverzag.PropertySelectors.Metadata;
using Steverzag.PropertySelectors.SelectorImplementations;
using Steverzag.PropertySelectors.ValueSelectors;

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

		internal static ArgumentConstraint Count { get; } = ArgumentConstraint.Of(typeof(int));

		internal static Func<IReadOnlyList<PropertySelector>, Func<Expression?, Expression>> BindCount(string function, MethodInfo method)
			=> arguments =>
			{
				var argument = arguments[0];
				if (ArithmeticUtils.NumericLiteral(argument) is { Value: int and < 0 })
					throw new CodedOperationException(SelectorErrorCode.InvalidLiteral,
						$"{function}: the count ('{argument}') can't be negative: '{SignatureResolver.Written(function, arguments)}'.");
				CheckCount(function, argument, argument.Type);

				return target => Building(function, arguments, () =>
				{
					var element = ElementOf(target);
					var count = argument is ILiteralSelector { Value: int literal }
						? Expression.Constant(literal)
						: SelectorExpressions.ResolveArgument(target, argument);
					CheckCount(function, argument, count.Type);

					return Expression.Call(method.MakeGenericMethod(element), target!, count.Type == typeof(int) ? count : Expression.Convert(count, typeof(int)));
				});
			};

		private static void CheckCount(string function, PropertySelector argument, Type? type)
		{
			if (type is not null && NullPropagation.IsNullableValue(type))
				throw new InvalidOperationException(
					$"{function}: the count ('{argument}') is {TypeDisplay.Name(type)}, and a count can't be null. Give it a default, such as '{argument}|Coalesce(0)'.");
		}

		internal static MethodCallExpression CreateDistinctFunction(this Expression target)
			=> Expression.Call(MethodInfos.DistinctMethodInfo.MakeGenericMethod(ElementOf(target)), target);

		internal static Func<Expression?, Expression> BindDistinctBy(IReadOnlyList<PropertySelector> arguments)
			=> target => Building(SelectorDefaults.FilterDistinctBy, arguments, () =>
			{
				var item = Expression.Parameter(ElementOf(target), "x");
				var key = SelectorExpressions.CreateMemberAccess(item, arguments[0]);

				return Expression.Call(MethodInfos.DistinctByMethodInfo.MakeGenericMethod(item.Type, key.Type), target!, Expression.Lambda(key, item));
			});

		internal static Type ElementOf(Expression? target)
			=> target is not null && SelectorExpressions.TryGetEnumerableElementType(target.Type, out var element) && element is not null
				? element
				: throw new InvalidOperationException("Target is not an enumerable type.");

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

		internal static Expression Building(string function, IReadOnlyList<PropertySelector> arguments, Func<Expression> build)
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
