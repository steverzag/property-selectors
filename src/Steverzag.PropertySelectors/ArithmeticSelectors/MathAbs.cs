using System.Linq.Expressions;
using Steverzag.PropertySelectors.Registration;
using Steverzag.PropertySelectors.SelectorImplementations;

namespace Steverzag.PropertySelectors.ArithmeticSelectors;

internal static class MathAbs
{
	internal static readonly IReadOnlyList<FunctionSignature> Table =
	[
		new([ArgumentConstraint.Numeric], (_, a) => a[0] is { } type ? NullPropagation.LiftIfAnyNullable(ResultType(NullPropagation.Unwrap(type)), [type]) : null,
			p => target => NullPropagation.GuardAll([SelectorExpressions.ResolveArgument(target, p[0])], operands => Build(operands[0]))),
	];

	internal static readonly BuiltInFunction Function = new(SelectorDefaults.MathAbs, Table,
		new() { Piped = PipedForm.FirstArgument, Category = FunctionCategory.Math });

	// The overload C# picks. It has none for a ulong, which is never negative, so that one is returned as it is.
	private static Type ResultType(Type type) => Type.GetTypeCode(type) switch
	{
		TypeCode.Byte => typeof(short),
		TypeCode.UInt16 => typeof(int),
		TypeCode.UInt32 => typeof(long),
		_ => type,
	};

	private static Expression Build(Expression value)
	{
		if (value.Type == typeof(ulong))
			return value;

		var type = ResultType(value.Type);
		return Expression.Call(typeof(Math).GetMethod(nameof(Math.Abs), [type])!, value.Type == type ? value : Expression.Convert(value, type));
	}
}
