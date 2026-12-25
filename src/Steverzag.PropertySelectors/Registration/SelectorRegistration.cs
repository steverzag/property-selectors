namespace Steverzag.PropertySelectors.Registration
{
	internal sealed record SelectorRegistration(Type? OpenGenericSelectorType, Type? NonGenericSelectorType, FunctionTable? Table = null);

	internal sealed record FunctionTable(string Name, IReadOnlyList<FunctionSignature> Signatures, FunctionOptions Options)
	{
		private readonly FunctionTable? _piped = SplitsByForm(Signatures)
			? new(Name, [.. Signatures.Where(s => s.Piped != PipedForm.Rejected)], Options) : null;

		private readonly FunctionTable? _static = SplitsByForm(Signatures)
			? new(Name, [.. Signatures.Where(s => s.Piped == PipedForm.Rejected)], Options with { Piped = PipedForm.Rejected }) : null;

		internal bool IsTyped { get; init; }

		internal FunctionTable For(bool piped) => (piped ? _piped : _static) ?? this;

		private static bool SplitsByForm(IReadOnlyList<FunctionSignature> signatures) =>
			signatures.Any(s => s.Piped == PipedForm.Rejected) && signatures.Any(s => s.Piped != PipedForm.Rejected);

		internal bool SameAs(FunctionTable other) =>
			Options == other.Options && Signatures.SequenceEqual(other.Signatures);
	}

	internal sealed record TableFunctionSelector<T> : FunctionPropertySelector<T>
	{
		internal TableFunctionSelector(string token, List<PropertySelector> parameters, FunctionTable table)
			: base(token, parameters, table.Signatures, table.Options.Arguments)
		{
		}
	}

	internal sealed record TableFunctionSelector : FunctionPropertySelector
	{
		internal TableFunctionSelector(string token, List<PropertySelector> parameters, FunctionTable table)
			: base(token, parameters, table.Signatures, table.Options.Arguments)
		{
		}
	}
}
