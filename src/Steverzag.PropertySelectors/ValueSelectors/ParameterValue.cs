using System.Linq.Expressions;
using Steverzag.PropertySelectors.ArithmeticSelectors;

namespace Steverzag.PropertySelectors.ValueSelectors
{
	internal interface IParameterValue
	{
		object? Boxed { get; }
	}

	internal sealed class ParameterValue<T>(T value) : IParameterValue
	{
		public T Value { get; } = value;

		object? IParameterValue.Boxed => Value;
	}

	internal static class ParameterValue
	{
		[ThreadStatic]
		private static IReadOnlySet<Type>? _inlined;

		internal static IReadOnlySet<Type>? Inlined => _inlined;

		internal static T Using<T>(IReadOnlySet<Type>? inlined, Func<T> action)
		{
			if (inlined == _inlined)
				return action();

			var previous = _inlined;
			_inlined = inlined;
			try
			{
				return action();
			}
			finally
			{
				_inlined = previous;
			}
		}

		internal static bool IsInlined(Type type) => _inlined is { } inlined && inlined.Contains(Nullable.GetUnderlyingType(type) ?? type);

		internal static Expression Create(object? value, Type type)
		{
			if (IsInlined(type))
				return Expression.Constant(value, type);

			var holder = Activator.CreateInstance(typeof(ParameterValue<>).MakeGenericType(type), [value])!;
			return Expression.Property(Expression.Constant(holder), nameof(ParameterValue<object>.Value));
		}

		internal static bool TryRead(Expression expression, out object? value)
		{
			switch (expression)
			{
				case ConstantExpression constant:
					value = constant.Value;
					return true;
				case MemberExpression { Expression: ConstantExpression { Value: IParameterValue holder } }:
					value = holder.Boxed;
					return true;
				default:
					value = null;
					return false;
			}
		}

		internal static Expression ConvertTo(Expression expression, Type type)
		{
			if (expression.Type == type)
				return expression;
			// A known double is converted here, not by a cast that runs later: what a cast gives depends on the .NET version.
			if ((Nullable.GetUnderlyingType(type) ?? type) == typeof(decimal) && TryRead(expression, out var known)
				&& (known is double or float || (IsInlined(type) && expression is MemberExpression)))
			{
				var value = known is null ? null : ArithmeticUtils.Fit(known, typeof(decimal));
				if (known is null || value is not null)
					return expression is ConstantExpression ? Expression.Constant(value, type) : Create(value, type);
			}
			return Expression.Convert(expression, type);
		}
	}
}
