using System.Text.Json.Serialization;

namespace Steverzag.PropertySelectors
{
	/// <summary>
	/// The kind of error in a selector, so an app can act on it or show its own text without reading the message.
	/// </summary>
	/// <remarks>
	/// The values are broad on purpose: which one an error has is part of the contract, the wording of its message isn't. A
	/// new version may add values, so treat one you don't know as <see cref="Other"/>. System.Text.Json writes the name.
	/// </remarks>
	[JsonConverter(typeof(JsonStringEnumConverter<SelectorErrorCode>))]
	public enum SelectorErrorCode
	{
		/// <summary>None of the others, such as an error a custom function throws.</summary>
		Other,
		/// <summary>The text doesn't follow the grammar: unbalanced parentheses, an empty part, a reserved character, or something written where it can't be.</summary>
		Syntax,
		/// <summary>No such property. A property a <see cref="SelectorPolicy"/> hides has this code too, so a client can't tell the two apart.</summary>
		UnknownProperty,
		/// <summary>The property exists but can't be read here, for the reason the app gave to <see cref="SelectorMembers.AddUnavailable{TRow, TValue}(string, string)"/>.</summary>
		PropertyNotAvailable,
		/// <summary>No such function.</summary>
		UnknownFunction,
		/// <summary>The function or operator exists but isn't allowed here: a <see cref="SelectorPolicy"/> hides it, or its <see cref="Registration.FunctionSet"/> isn't turned on.</summary>
		FunctionNotAvailable,
		/// <summary>No such <c>:name</c>.</summary>
		UnknownName,
		/// <summary>A written value isn't valid: a malformed number or date, a number out of range, or text that isn't a member of the enum or a <see cref="Guid"/>.</summary>
		InvalidLiteral,
		/// <summary>A function is called with a number of arguments it doesn't take.</summary>
		ArgumentCount,
		/// <summary>A piped value, an argument or an operand has a type that doesn't fit.</summary>
		TypeMismatch,
		/// <summary>The text is longer than <see cref="SelectorLimits.MaxLength"/>.</summary>
		TooLong,
		/// <summary>The selector nests deeper than <see cref="SelectorLimits.MaxDepth"/> or the depth its <see cref="SelectorMembers"/> allow.</summary>
		TooDeep,
		/// <summary>The selector is valid but gives another type than the one asked for, as in <see cref="SelectorPolicy.Parse{T, TResult}(string)"/>.</summary>
		ResultType,
	}
}
