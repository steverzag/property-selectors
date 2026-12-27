using System.Diagnostics.CodeAnalysis;
using Steverzag.PropertySelectors.SelectorImplementations;
using System.Collections.Concurrent;
using System.Linq.Expressions;

namespace Steverzag.PropertySelectors
{
	/// <summary>Builds LINQ expressions from selectors, for callers and for custom functions.</summary>
	[RequiresUnreferencedCode(TrimmingMessages.Unreferenced), RequiresDynamicCode(TrimmingMessages.Dynamic)]
	public static class SelectorExpressions
	{
		private static readonly ConcurrentDictionary<Type, Type?> EnumerableElementTypeCache = new();
		private static readonly ConcurrentDictionary<Type, (Type? Key, Type? Element)?> EnumerableGroupingTypeCache = new();

		/// <summary>
		/// Gets the element type of a collection type, by the rule selectors use: arrays and anything that implements
		/// <see cref="IEnumerable{T}"/> are collections, and <see cref="string"/> isn't.
		/// </summary>
		/// <param name="type">The type to check.</param>
		/// <param name="elementType">The element type, or <see langword="null"/> if the type isn't a collection.</param>
		/// <returns><see langword="true"/> if the type is a collection.</returns>
		public static bool TryGetEnumerableElementType(Type type, out Type? elementType)
		{
			if (EnumerableElementTypeCache.TryGetValue(type, out elementType))
				return elementType is not null;

			if (type == typeof(string))
			{
				elementType = null;
				EnumerableElementTypeCache[type] = null;
				return false;
			}

			if (type.IsArray)
			{
				elementType = type.GetElementType();
				EnumerableElementTypeCache[type] = elementType;
				return elementType is not null;
			}

			if (type.IsGenericType)
			{
				var gdef = type.GetGenericTypeDefinition();
				if (gdef == typeof(IEnumerable<>))
				{
					elementType = type.GetGenericArguments()[0];
					EnumerableElementTypeCache[type] = elementType;
					return true;
				}
			}

			var interfaces = type.GetInterfaces();
			for (int i = 0; i < interfaces.Length; i++)
			{
				var it = interfaces[i];
				if (!it.IsGenericType) continue;
				if (it.GetGenericTypeDefinition() == typeof(IEnumerable<>))
				{
					elementType = it.GetGenericArguments()[0];
					EnumerableElementTypeCache[type] = elementType;
					return true;
				}
			}

			elementType = null;
			EnumerableElementTypeCache[type] = null;
			return false;
		}

		[ThreadStatic]
		private static Expression? _scopeRoot;

		[ThreadStatic]
		private static Expression? _outermostRoot;

		[ThreadStatic]
		private static bool _hasOutermostRoot;

		internal static Expression? OutermostRoot => _outermostRoot;

		internal static T FromOutermostRoot<T>(Expression? root, Func<T> build)
		{
			if (_hasOutermostRoot)
				return build();

			_hasOutermostRoot = true;
			_outermostRoot = root;
			try
			{
				return build();
			}
			finally
			{
				_hasOutermostRoot = false;
				_outermostRoot = null;
			}
		}

		/// <summary>
		/// Builds the expression for a function argument. A custom function calls it for each argument when it builds its
		/// expression.
		/// </summary>
		/// <remarks>
		/// The placeholder a piped function receives as argument 0 becomes the piped value. Any other argument is resolved
		/// against the scope root, not against the piped value: the value the whole selector starts from, or the element inside an
		/// argument read on each element.
		/// </remarks>
		/// <param name="target">The function's target, as its expression builder receives it.</param>
		/// <param name="argument">One of the function's arguments.</param>
		/// <returns>The argument's expression.</returns>
		public static Expression ResolveArgument(Expression? target, PropertySelector argument) =>
			argument is PipedValueSelector
				? target!
				: CreateMemberAccess(ArgumentRoot(target), argument);

		internal static Expression? ArgumentRoot(Expression? target)
		{
			var parameter = FindRootParameter(target);
			// A value read through $root starts from another scope's parameter, and the arguments still read this scope.
			if (parameter is not null && FindRootParameter(_scopeRoot) is { } scope && scope != parameter)
				return _scopeRoot;
			return parameter ?? _scopeRoot ?? target;
		}

		/// <summary>Builds the expression for a whole selector, applying each part of the chain in turn.</summary>
		/// <param name="target">The expression the selector starts from, usually a lambda parameter of the root type.</param>
		/// <param name="selector">The selector.</param>
		/// <returns>The selector's expression, or <paramref name="target"/> itself for an empty selector.</returns>
		/// <exception cref="SelectorParseException">
		/// In the non-generic form, a property doesn't exist on the type it's read from, or a function's arguments turn out
		/// to have the wrong types.
		/// </exception>
		/// <example>
		/// <code>
		/// var order = Expression.Parameter(typeof(Order), "o");
		/// var body = SelectorExpressions.CreateMemberAccess(order, (PropertySelector&lt;Order&gt;)"Lines.Amount|Sum()");
		/// var total = Expression.Lambda&lt;Func&lt;Order, decimal&gt;&gt;(body, order); // o => o.Lines.Select(y => y.Amount).Sum()
		/// </code>
		/// </example>
		public static Expression CreateMemberAccess(Expression? target, PropertySelector selector)
		{
			if (selector is null || string.IsNullOrEmpty(selector.PlainValue)) return target!;

			return ValueSelectors.ParameterValue.Using(selector.InlinedTypes, () => selector.NullHint is { } hint && hint != NullPropagation.Hint
				? NullPropagation.UsingHint(hint, () => BuildMemberAccess(target, selector))
				: BuildMemberAccess(target, selector));
		}

		/// <summary>
		/// Builds a lambda over <typeparamref name="T"/> that reads the selector. Its result type is the one the selector
		/// produces, so use it when that type is known only at run time.
		/// </summary>
		/// <typeparam name="T">The type the selector starts from, and the lambda's parameter type.</typeparam>
		/// <param name="selector">The selector.</param>
		/// <param name="parameterName">The name of the lambda's parameter, which shows in its <c>ToString()</c>.</param>
		/// <returns>The lambda, a <c>Func&lt;T, TResult&gt;</c> where <c>TResult</c> is the selector's type.</returns>
		/// <exception cref="ArgumentNullException"><paramref name="selector"/> is <see langword="null"/>.</exception>
		/// <example>
		/// <code>
		/// var lambda = SelectorExpressions.CreateLambda((PropertySelector&lt;Order&gt;)"Customer.Name");
		/// // x => x.Customer.Name, a Func&lt;Order, string&gt;
		/// </code>
		/// </example>
		public static LambdaExpression CreateLambda<T>(PropertySelector<T> selector, string parameterName = "x")
		{
			ArgumentNullException.ThrowIfNull(selector);

			var parameter = Expression.Parameter(typeof(T), parameterName);
			return Expression.Lambda(CreateMemberAccess(parameter, selector), parameter);
		}

		/// <summary>
		/// Builds a typed lambda over <typeparamref name="T"/> that reads the selector, for a result type known when you
		/// compile.
		/// </summary>
		/// <remarks>
		/// <typeparamref name="TResult"/> must be the type the selector produces, or one it converts to without changing
		/// the query: the nullable form of a value type (<c>decimal</c> as <c>decimal?</c>), or a base type or interface of a
		/// reference type (<c>List&lt;Line&gt;</c> as <c>IEnumerable&lt;Line&gt;</c>). A value type isn't boxed to
		/// <see cref="object"/>: use <see cref="CreateLambda{T}(PropertySelector{T}, string)"/> for a result type you don't
		/// know.
		/// </remarks>
		/// <typeparam name="T">The type the selector starts from, and the lambda's parameter type.</typeparam>
		/// <typeparam name="TResult">The lambda's result type.</typeparam>
		/// <param name="selector">The selector.</param>
		/// <param name="parameterName">The name of the lambda's parameter, which shows in its <c>ToString()</c>.</param>
		/// <returns>The lambda.</returns>
		/// <exception cref="ArgumentNullException"><paramref name="selector"/> is <see langword="null"/>.</exception>
		/// <exception cref="ArgumentException">The selector produces a type that doesn't convert to <typeparamref name="TResult"/>.</exception>
		/// <example>
		/// <code>
		/// var byTotal = SelectorExpressions.CreateLambda&lt;Order, decimal&gt;("Lines|Sum(Quantity * UnitPrice)");
		/// var biggest = await db.Orders.OrderByDescending(byTotal).Take(10).ToListAsync();
		/// </code>
		/// </example>
		public static Expression<Func<T, TResult>> CreateLambda<T, TResult>(PropertySelector<T> selector, string parameterName = "x")
		{
			ArgumentNullException.ThrowIfNull(selector);

			var parameter = Expression.Parameter(typeof(T), parameterName);
			var body = CreateMemberAccess(parameter, selector);
			var resultType = typeof(TResult);

			if (body.Type != resultType)
			{
				if (!CanGive(body.Type, resultType))
					throw new ArgumentException(
						$"The selector '{selector}' produces {Metadata.TypeDisplay.Name(body.Type)}, not {Metadata.TypeDisplay.Name(resultType)}.",
						nameof(selector));
				if (body.Type.IsValueType)
					body = Expression.Convert(body, resultType);
			}

			return Expression.Lambda<Func<T, TResult>>(body, parameter);
		}

		/// <summary>
		/// Lists the members the selector's text reads, each with its path from the object the selector starts from, for an
		/// audit, for loading what an in-memory selector needs, or to know which types a cached result depends on.
		/// </summary>
		/// <remarks>
		/// Every step of a path is a member of its own, listed once, in the order it's first read. Conditions, arguments and
		/// both branches of an <c>If</c> count, whether or not a given row reaches them. What a built-in function reads by
		/// itself doesn't, nor does what is inside an expression the caller supplied: a <see cref="SelectorNames"/> name, a
		/// member from <see cref="SelectorMembers"/> (listed as that member) or a function's own lambda. A selector that gives
		/// a whole object lists that object, not its members.
		/// </remarks>
		/// <typeparam name="T">The type the selector starts from.</typeparam>
		/// <param name="selector">The selector.</param>
		/// <returns>The members, or an empty list for a selector that reads none.</returns>
		/// <exception cref="ArgumentNullException"><paramref name="selector"/> is <see langword="null"/>.</exception>
		/// <example>
		/// <code>
		/// var reads = SelectorExpressions.GetMemberReads&lt;Order&gt;("Lines|Where(Returned)|Sum(Quantity)");
		/// var paths = reads.Select(read => read.Path); // Lines, Lines.Returned, Lines.Quantity
		/// </code>
		/// </example>
		public static IReadOnlyList<SelectorMemberRead> GetMemberReads<T>(PropertySelector<T> selector)
		{
			ArgumentNullException.ThrowIfNull(selector);

			var root = Expression.Parameter(typeof(T), "x");
			return MemberReadRecorder.Record(root, () => CreateMemberAccess(root, selector));
		}

		internal static bool CanGive(Type type, Type resultType)
			=> type == resultType || (type.IsValueType ? Nullable.GetUnderlyingType(resultType) == type : resultType.IsAssignableFrom(type));

		private static Expression BuildMemberAccess(Expression? target, PropertySelector selector)
			=> FromOutermostRoot(target, () => BuildInScope(target, selector));

		private static Expression BuildInScope(Expression? target, PropertySelector selector)
		{
			var previousRoot = _scopeRoot;
			_scopeRoot = target;
			try
			{
				var temp = selector;

				Expression memberAccess = target!;
				var first = true;
				while (temp is not null)
				{
					var part = temp;
					memberAccess = !first && GuardsNull(part, memberAccess)
						? NullPropagation.Guard(memberAccess, input => BuildPart(part, input))
						: BuildPart(part, memberAccess);
					temp = temp.ChildSelector;
					first = false;
				}

				MemberReadRecorder.Built(memberAccess);
				return memberAccess;
			}
			finally
			{
				_scopeRoot = previousRoot;
			}
		}

		private static Expression BuildPart(PropertySelector part, Expression? input)
		{
			try
			{
				return part.PropertyAccess(input);
			}
			catch (SelectorParseException e) when (part.SourceText is not null && !e.IsLocated && !e.IsLimit)
			{
				throw e.At(part);
			}
		}

		private static bool GuardsNull(PropertySelector part, Expression input)
		{
			if (NullPropagation.IsCollection(input.Type) || !NullPropagation.CanBeNull(input))
				return false;

			return part switch
			{
				IPipeableFunctionSelector { IsPiped: true } function => !function.HandlesNull,
				_ => IsPathPart(part) && !input.Type.IsValueType,
			};
		}

		internal static bool IsPathPart(PropertySelector part)
			=> part.GetType() == typeof(PropertySelector)
				|| (part.GetType().IsGenericType && part.GetType().GetGenericTypeDefinition() == typeof(PropertySelector<>));

		internal static ParameterExpression? FindRootParameter(Expression? expression) => expression switch
		{
			ParameterExpression parameter => parameter,
			MemberExpression member => FindRootParameter(member.Expression),
			// Extension method calls (Select, FirstOrDefault, …) carry the source as the
			// first argument, instance calls carry it as the object.
			MethodCallExpression call => FindRootParameter(call.Object) ?? FirstRootParameter(call.Arguments),
			UnaryExpression unary => FindRootParameter(unary.Operand),
			BinaryExpression binary => FindRootParameter(binary.Left) ?? FindRootParameter(binary.Right),
			ConditionalExpression conditional => FindRootParameter(conditional.Test) ?? FindRootParameter(conditional.IfTrue) ?? FindRootParameter(conditional.IfFalse),
			NewArrayExpression array => FirstRootParameter(array.Expressions),
			_ => null,
		};

		private static ParameterExpression? FirstRootParameter(IEnumerable<Expression> expressions)
		{
			foreach (var expression in expressions)
			{
				if (FindRootParameter(expression) is { } parameter)
					return parameter;
			}

			return null;
		}

		internal static Expression CreateMemberAccessRec(Expression target, string[] parts, int index, SelectorMembers? members = null)
		{
			Expression current = target;
			var memberMayBeNull = false;

			for (int i = index; i < parts.Length; i++)
			{
				if (i > index && !current.Type.IsValueType && !NullPropagation.IsCollection(current.Type) && (memberMayBeNull || NullPropagation.CanBeNull(current)))
				{
					var rest = i;
					return NullPropagation.Guard(current, guarded => CreateMemberAccessRec(guarded, parts, rest, members));
				}

				var part = parts[i].StartsWith(SelectorDefaults.PropertyNameEscape)
					? TypesExtensions.UnescapePropertyName(parts[i], string.Join('.', parts), parts.Take(i).Sum(p => p.Length + 1))
					: parts[i];
				var propertyInfo = TypesExtensions.FindProperty(current.Type, part, members);

				if (propertyInfo is null)
				{
					if (Nullable.GetUnderlyingType(current.Type) is not null)
						return CreateLiftedMemberAccess(current, parts, i, members);

					if (!TryGetGroupingTypes(target.Type, out var _, out var groupElementType) || groupElementType is null)
					{
						if (i != index || !TryGetEnumerableElementType(target.Type, out groupElementType) || groupElementType is null)
							throw TypesExtensions.PropertyNotFound(part, current.Type, string.Join('.', parts), parts.Take(i).Sum(p => p.Length + 1) + parts[i].Length - part.Length);
					}

					var param = Expression.Parameter(groupElementType, "y");
					var innerAccess = CreateMemberAccessRec(param, parts, index, members);

					if (TryGetEnumerableElementType(innerAccess.Type, out var innerElement) && innerElement != null)
					{
						var enumerableOfResultType = typeof(IEnumerable<>).MakeGenericType(innerElement);
						var lambdaType = typeof(Func<,>).MakeGenericType(param.Type, enumerableOfResultType);
						var lambda = Expression.Lambda(lambdaType, innerAccess, param);

						var method = MethodInfos.SelectManyMethodInfo.MakeGenericMethod(groupElementType, innerElement);
						current = Expression.Call(method, target, lambda);
					}
					else
					{
						var lambda = Expression.Lambda(innerAccess, param);
						var resultType = innerAccess.Type;
						var method = MethodInfos.SelectMethodInfo.MakeGenericMethod(groupElementType, resultType);

						current = Expression.Call(method, target, lambda);
					}

					break;
				}

				Expression property = propertyInfo is SelectorMemberProperty member ? member.Build(current) : Expression.Property(current, propertyInfo);
				MemberReadRecorder.Read(current, propertyInfo, property);
				memberMayBeNull = propertyInfo is SelectorMemberProperty { MayBeNull: true };
				var propertyType = property.Type;

				if (TryGetEnumerableElementType(propertyType, out var elementType) && elementType != null)
				{
					var param = Expression.Parameter(elementType, "y");

					var nextIndex = i + 1;
					if (nextIndex >= parts.Length)
					{
						current = property;
						break;
					}

					var innerAccess = CreateMemberAccessRec(param, parts, nextIndex, members);

					if (TryGetEnumerableElementType(innerAccess.Type, out var innerElement) && innerElement != null)
					{
						var enumerableOfResultType = typeof(IEnumerable<>).MakeGenericType(innerElement);
						var lambdaType = typeof(Func<,>).MakeGenericType(param.Type, enumerableOfResultType);
						var lambda = Expression.Lambda(lambdaType, innerAccess, param);

						var method = MethodInfos.SelectManyMethodInfo.MakeGenericMethod(elementType, innerElement);
						current = Expression.Call(method, property, lambda);
					}
					else
					{
						var lambda = Expression.Lambda(innerAccess, param);
						var resultType = innerAccess.Type;
						var method = MethodInfos.SelectMethodInfo.MakeGenericMethod(elementType, resultType);

						current = Expression.Call(method, property, lambda);
					}

					break;
				}
				else
				{
					current = property;
				}
			}

			return current;
		}

		private static Expression CreateLiftedMemberAccess(Expression nullable, string[] parts, int index, SelectorMembers? members)
		{
			var inner = CreateMemberAccessRec(Expression.Property(nullable, nameof(Nullable<int>.Value)), parts, index, members);
			var liftedType = LiftToNullable(inner.Type);

			return Expression.Condition(
				Expression.Equal(nullable, Expression.Constant(null, nullable.Type)),
				Expression.Constant(null, liftedType),
				inner.Type == liftedType ? inner : Expression.Convert(inner, liftedType));
		}

		internal static Type LiftToNullable(Type type)
			=> type.IsValueType && TypeLookups.NullableUnderlying(type) is null
				? TypeLookups.NullableOf(type)
				: type;

		internal static bool TryGetGroupingTypes(Type type, out Type? keyType, out Type? elementType)
		{
			// fast cache hit
			if (EnumerableGroupingTypeCache.TryGetValue(type, out var cached))
			{
				if (cached.HasValue)
				{
					keyType = cached.Value.Key;
					elementType = cached.Value.Element;
					return keyType is not null && elementType is not null;
				}

				keyType = null;
				elementType = null;
				return false;
			}

			// Avoid treating string as enumerable/grouping
			if (type == typeof(string))
			{
				keyType = null;
				elementType = null;
				EnumerableGroupingTypeCache[type] = null;
				return false;
			}

			// If the type itself is a generic IGrouping<,>
			if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IGrouping<,>))
			{
				var args = type.GetGenericArguments();
				keyType = args[0];
				elementType = args[1];
				EnumerableGroupingTypeCache[type] = (keyType, elementType);
				return true;
			}

			// Inspect interfaces for IGrouping<,>
			var interfaces = type.GetInterfaces();
			for (int i = 0; i < interfaces.Length; i++)
			{
				var it = interfaces[i];
				if (!it.IsGenericType) continue;
				if (it.GetGenericTypeDefinition() == typeof(IGrouping<,>))
				{
					var args = it.GetGenericArguments();
					keyType = args[0];
					elementType = args[1];
					EnumerableGroupingTypeCache[type] = (keyType, elementType);
					return true;
				}
			}

			// Not an IGrouping
			keyType = null;
			elementType = null;
			EnumerableGroupingTypeCache[type] = null;
			return false;
		}
	}
}
