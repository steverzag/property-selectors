using System.Linq.Expressions;
using System.Reflection;

namespace Steverzag.PropertySelectors
{
	internal sealed class MemberReadRecorder : ExpressionVisitor
	{
		[ThreadStatic]
		private static MemberReadRecorder? _active;

		private static readonly HashSet<string> SameElements =
		[
			nameof(Enumerable.Where), nameof(Enumerable.OrderBy), nameof(Enumerable.OrderByDescending), nameof(Enumerable.ThenBy),
			nameof(Enumerable.ThenByDescending), nameof(Enumerable.Reverse), nameof(Enumerable.Take), nameof(Enumerable.Skip),
			nameof(Enumerable.Distinct), nameof(Enumerable.DistinctBy), nameof(Enumerable.First), nameof(Enumerable.FirstOrDefault),
			nameof(Enumerable.Last), nameof(Enumerable.LastOrDefault), nameof(Enumerable.Single), nameof(Enumerable.SingleOrDefault),
			nameof(Enumerable.ElementAt), nameof(Enumerable.ElementAtOrDefault), nameof(Enumerable.AsEnumerable),
			nameof(Enumerable.ToList), nameof(Enumerable.ToArray), nameof(Queryable.AsQueryable),
		];

		private readonly ParameterExpression _root;
		private readonly List<(Expression Target, PropertyInfo Property)> _reads = [];
		private readonly Dictionary<Expression, (Expression Target, string Name)> _places = new(ReferenceEqualityComparer.Instance);
		private readonly Dictionary<ParameterExpression, Expression> _sources = new(ReferenceEqualityComparer.Instance);
		private readonly HashSet<Expression> _scanned = new(ReferenceEqualityComparer.Instance);

		private MemberReadRecorder(ParameterExpression root) => _root = root;

		internal static IReadOnlyList<SelectorMemberRead> Record(ParameterExpression root, Action build)
		{
			var recorder = new MemberReadRecorder(root);
			Using(recorder, () =>
			{
				build();
				return true;
			});
			return recorder.Result();
		}

		internal static T Paused<T>(Func<T> build) => _active is null ? build() : Using(null, build);

		internal static void Read(Expression target, PropertyInfo property, Expression value)
		{
			if (_active is not { } recorder)
				return;

			recorder._reads.Add((target, property));
			// A caller-supplied member can be the row itself, which already has its place.
			if (!ReferenceEquals(target, value))
				recorder._places.TryAdd(value, (target, property.Name));
		}

		internal static void Built(Expression? expression) => _active?.Visit(expression);

		private static T Using<T>(MemberReadRecorder? recorder, Func<T> build)
		{
			var previous = _active;
			_active = recorder;
			try
			{
				return build();
			}
			finally
			{
				_active = previous;
			}
		}

		private List<SelectorMemberRead> Result()
			=> [.. _reads.Select(read => new SelectorMemberRead(PathOf(read.Target) is { } path ? Join(path, read.Property.Name) : null, read.Property)).Distinct()];

		// Null guards use their input twice, so without the set a long chain would be walked an exponential number of times.
		public override Expression? Visit(Expression? node)
			=> node is null || !_scanned.Add(node) ? node : base.Visit(node);

		protected override Expression VisitMethodCall(MethodCallExpression node)
		{
			if ((node.Object ?? node.Arguments.FirstOrDefault()) is { } source && ElementOf(source.Type) is { } element)
			{
				foreach (var argument in node.Arguments)
				{
					if (Lambda(argument) is { Parameters: [var item, ..] } && item.Type == element)
						_sources.TryAdd(item, source);
				}
			}
			return base.VisitMethodCall(node);
		}

		private static Type? ElementOf(Type type) => SelectorExpressions.TryGetEnumerableElementType(type, out var element) ? element : null;

		private static LambdaExpression? Lambda(Expression argument)
			=> argument as LambdaExpression ?? (argument as UnaryExpression)?.Operand as LambdaExpression;

		private static string Join(string path, string name) => path.Length == 0 ? name : $"{path}.{name}";

		// The path of the place a value comes from: empty for the root, null when it isn't one place.
		private string? PathOf(Expression expression)
		{
			if (_places.TryGetValue(expression, out var place))
				return PathOf(place.Target) is { } path ? Join(path, place.Name) : null;

			return expression switch
			{
				ParameterExpression parameter when parameter == _root => string.Empty,
				ParameterExpression parameter => _sources.TryGetValue(parameter, out var source) ? PathOf(source) : null,
				UnaryExpression { NodeType: ExpressionType.Convert } convert => PathOf(convert.Operand),
				MemberExpression { Expression: { } nullable, Member.Name: nameof(Nullable<int>.Value) } when NullPropagation.IsNullableValue(nullable.Type) => PathOf(nullable),
				ConditionalExpression conditional => PathOfEither(conditional.IfTrue, conditional.IfFalse),
				BinaryExpression { NodeType: ExpressionType.Coalesce } coalesce => PathOfEither(coalesce.Left, coalesce.Right),
				MethodCallExpression call when call.Method.DeclaringType == typeof(Enumerable) || call.Method.DeclaringType == typeof(Queryable) => PathOfCall(call),
				_ => null,
			};
		}

		private string? PathOfEither(Expression first, Expression second)
		{
			if (IsNull(first))
				return PathOf(second);
			if (IsNull(second))
				return PathOf(first);
			return PathOf(first) is { } path && path == PathOf(second) ? path : null;
		}

		private static bool IsNull(Expression expression) => expression is ConstantExpression { Value: null };

		private string? PathOfCall(MethodCallExpression call)
			=> call.Method.Name switch
			{
				nameof(Enumerable.Select) or nameof(Enumerable.SelectMany) when call.Arguments.Count == 2 && Lambda(call.Arguments[1]) is { } value => PathOf(value.Body),
				nameof(Enumerable.Min) or nameof(Enumerable.Max) => PathOf(call.Arguments.Count > 1 && Lambda(call.Arguments[1]) is { } value ? value.Body : call.Arguments[0]),
				var name when SameElements.Contains(name) => PathOf(call.Arguments[0]),
				_ => null,
			};
	}
}
