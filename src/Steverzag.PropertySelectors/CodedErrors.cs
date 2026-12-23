namespace Steverzag.PropertySelectors
{
	internal interface ICodedError
	{
		SelectorErrorCode Code { get; }
	}

	internal sealed class CodedArgumentException(SelectorErrorCode code, string message, Exception? innerException = null)
		: ArgumentException(message, innerException), ICodedError
	{
		public SelectorErrorCode Code => code;
	}

	internal sealed class CodedOperationException(SelectorErrorCode code, string message)
		: InvalidOperationException(message), ICodedError
	{
		public SelectorErrorCode Code => code;
	}
}
