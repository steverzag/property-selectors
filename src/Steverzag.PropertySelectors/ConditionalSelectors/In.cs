using System.Collections;
using System.Globalization;
using System.Linq.Expressions;
using Steverzag.PropertySelectors.ArithmeticSelectors;
using Steverzag.PropertySelectors.ConditionSelectors;
using Steverzag.PropertySelectors.Metadata;
using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;
using Steverzag.PropertySelectors.ValueSelectors;

namespace Steverzag.PropertySelectors.ConditionalSelectors;

internal static class In
{
	private static readonly ArgumentConstraint SingleValue = ArgumentConstraint.Family("a single value", type => !NullPropagation.IsCollection(type));

	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([SingleValue, ArgumentConstraint.Any], ResultTypes.Fixed(typeof(bool)), Bind) { Rest = ArgumentConstraint.Any },
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.In, Table,
		new() { Piped = PipedForm.FirstArgument, Category = FunctionCategory.Conditional, HandlesNull = true });

	private static Func<Expression?, Expression> Bind(IReadOnlyList<PropertySelector> arguments)
	{
		var subject = Implementations.Subject(arguments);
		for (var i = 1; i < arguments.Count; i++)
			Operands(subject, arguments[0].Type, arguments[i], arguments[i].Type, i);

		return target => Implementations.Building(SelectorDefaults.In, arguments, () =>
		{
			var builtSubject = SelectorExpressions.ResolveArgument(target, arguments[0]);
			var lists = new List<(Type Type, Expression Subject, List<object?> Values)>();
			var comparisons = new List<Expression>();

			for (var i = 1; i < arguments.Count; i++)
			{
				var builtValue = SelectorExpressions.ResolveArgument(target, arguments[i]);
				var (left, right) = Operands(subject, builtSubject.Type, arguments[i], builtValue.Type, i);
				var leftExpression = AsLiteral(left) is { } literalSubject ? ParameterValue.Create(literalSubject.Value, literalSubject.Value.GetType()) : builtSubject;

				if (ElementType(builtValue.Type) is { } elementType)
				{
					if (ConditionUtils.TextOperand(left, leftExpression.Type, right, elementType) is { } text)
					{
						ConditionUtils.TryReadText(text.Type, text.Text, out var read);
						leftExpression = ParameterValue.Create(read, text.Type);
					}
					comparisons.Add(ContainedIn(builtValue, elementType, leftExpression));
					continue;
				}

				if (AsLiteral(right) is not { } literal)
				{
					comparisons.Add(ConditionSelectors.Implementations.BuildComparison(ConditionOperator.Equal, left, leftExpression, right, builtValue));
					continue;
				}

				var (value, type) = ListValue(left, leftExpression.Type, right, literal.Value);
				var index = lists.FindIndex(l => l.Type == type);
				if (index < 0)
				{
					index = lists.Count;
					lists.Add((type, leftExpression, []));
				}
				lists[index].Values.Add(value);
			}

			return lists.Select(l => Contains(l.Type, l.Values, l.Subject)).Concat(comparisons).Aggregate(Expression.OrElse);
		});
	}

	private static (PropertySelector Subject, PropertySelector Value) Operands(PropertySelector subject, Type? subjectType, PropertySelector value, Type? valueType, int position)
	{
		var role = $"{SelectorDefaults.In}: value {position} ('{value}')";
		var elementType = ElementType(valueType);
		valueType = elementType ?? valueType;

		if (ConditionUtils.Check(ConditionOperator.Equal, subject, subjectType, value, valueType) is { } error)
		{
			var detail = elementType is not null && subjectType is not null && error.Code == SelectorErrorCode.TypeMismatch
				? $"'==' can't compare '{ConditionUtils.OperandText(subject)}' ({TypeDisplay.Name(subjectType)}) with its elements ({TypeDisplay.Name(elementType)})."
				: error.Detail;
			throw new CodedOperationException(error.Code, $"{role} doesn't fit. {detail}");
		}

		var adapted = ArithmeticUtils.AdaptLiterals([subject, value], [subjectType, valueType], [0, 1], [],
			(literal, type) => $"{SelectorDefaults.In}: {ArithmeticUtils.DoesntFitDetail(literal.ToString(), type)}");
		return (adapted[0], adapted[1]);
	}

	private static Type? ElementType(Type? type)
		=> type is not null && NullPropagation.IsCollection(type) && SelectorExpressions.TryGetEnumerableElementType(type, out var element) ? element : null;

	private static Expression ContainedIn(Expression collection, Type elementType, Expression subject)
	{
		// A list the caller supplied is converted here, so it stays one parameter. A query isn't: it runs in the database.
		var values = ParameterValue.TryRead(collection, out var known) && known is IEnumerable and not IQueryable ? (IEnumerable)known : null;
		var type = ComparedAs(subject, elementType, values is not null);

		if (values is not null && (type != elementType || ParameterValue.IsInlined(type)))
		{
			return Contains(type, ConvertValues(values, NullPropagation.Unwrap(type)), subject);
		}

		if (type != elementType)
		{
			var element = Expression.Parameter(elementType, "x");
			collection = Expression.Call(MethodInfos.SelectMethodInfo.MakeGenericMethod(elementType, type), collection,
				Expression.Lambda(Expression.Convert(element, type), element));
		}

		return Expression.Call(MethodInfos.ContainsMethodInfo.MakeGenericMethod(type), collection, ParameterValue.ConvertTo(subject, type));
	}

	private static Type ComparedAs(Expression subject, Type elementType, bool elementsAreKnown)
	{
		var subjectType = subject.Type;
		var underlying = NullPropagation.Unwrap(subjectType);
		var element = NullPropagation.Unwrap(elementType);
		if (underlying != element)
		{
			// Known doubles are compared with a decimal as decimals, as '==' does.
			var known = underlying == typeof(decimal) ? elementsAreKnown : ArithmeticUtils.FitsDecimal(subject);
			return known && ArithmeticUtils.IsDecimalWithFloating(underlying, element)
				? ArithmeticUtils.DecimalFor(subjectType, elementType)
				: ArithmeticUtils.ComparisonType(subjectType, elementType);
		}

		return NullPropagation.IsNullableValue(elementType) ? elementType : subjectType;
	}

	private static List<object?> ConvertValues(IEnumerable values, Type type)
	{
		var converted = new List<object?>();
		foreach (var value in values)
		{
			if (value is null || value.GetType() == type)
				converted.Add(value);
			else if (ArithmeticUtils.Fit(value, type) is { } fits)
				converted.Add(fits);
		}
		return converted;
	}

	private static ILiteralSelector? AsLiteral(PropertySelector selector)
		=> selector is ILiteralSelector literal && selector.ChildSelector is null ? literal : null;

	// The literal as the type '==' would compare it in, so one list holds only values the subject is compared with alike.
	private static (object Value, Type Type) ListValue(PropertySelector subject, Type subjectType, PropertySelector selector, object value)
	{
		if (ConditionUtils.TextOperand(subject, subjectType, selector, value.GetType()) is { } text)
		{
			ConditionUtils.TryReadText(text.Type, text.Text, out var read);
			return (read, subjectType);
		}

		var underlying = Nullable.GetUnderlyingType(subjectType) ?? subjectType;
		if (underlying == value.GetType())
			return (value, subjectType);

		var wider = ArithmeticUtils.Promote(underlying, value.GetType())
			?? throw new CodedOperationException(SelectorErrorCode.InvalidLiteral, $"{SelectorDefaults.In}: {ArithmeticUtils.DoesntFitDetail(value.ToString()!, underlying)}");
		return (Convert.ChangeType(value, wider, CultureInfo.InvariantCulture), underlying == subjectType ? wider : typeof(Nullable<>).MakeGenericType(wider));
	}

	private static MethodCallExpression Contains(Type type, List<object?> values, Expression subject)
	{
		Expression list;
		if (ParameterValue.IsInlined(type))
		{
			list = Expression.NewArrayInit(type, values.Select(v => ParameterValue.Create(v, type)));
		}
		else
		{
			var array = Array.CreateInstance(type, values.Count);
			for (var i = 0; i < values.Count; i++)
				array.SetValue(values[i], i);
			list = ParameterValue.Create(array, type.MakeArrayType());
		}

		return Expression.Call(MethodInfos.ContainsMethodInfo.MakeGenericMethod(type), list, ParameterValue.ConvertTo(subject, type));
	}
}
