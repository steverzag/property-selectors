namespace Steverzag.PropertySelectors
{
	/// <summary>
	/// What is wrong with a selector's text, from <see cref="SelectorPolicy.TryParse{T}(string, out PropertySelector{T}, out SelectorError)"/>.
	/// It holds only what a client may see, so it can go into a response as it is.
	/// </summary>
	public sealed record SelectorError
	{
		private readonly string _message;

		internal SelectorError(SelectorParseException exception)
		{
			Code = exception.Code;
			Detail = exception.Detail;
			Selector = exception.Selector;
			Position = exception.Position;
			Token = exception.Token;
			_message = exception.Message;
		}

		/// <summary>The kind of error.</summary>
		public SelectorErrorCode Code { get; }

		/// <summary>What is wrong, without the position, for example "Property 'Missing' was not found on type 'Order'."</summary>
		public string Detail { get; }

		/// <summary>The text that <see cref="Position"/> refers to.</summary>
		public string Selector { get; }

		/// <summary>The 0-based offset of the token at fault in <see cref="Selector"/>, or <see langword="null"/> if it isn't known.</summary>
		public int? Position { get; }

		/// <summary>The text at fault, such as a property name, a function name, an operator or an argument, if known.</summary>
		public string? Token { get; }

		/// <summary>Returns <see cref="Detail"/> with the position, the same text as <see cref="SelectorParseException.Message"/>.</summary>
		public override string ToString() => _message;
	}
}
