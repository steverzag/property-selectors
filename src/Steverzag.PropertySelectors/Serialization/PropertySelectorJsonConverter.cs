using System.Text.Json;
using System.Text.Json.Serialization;

namespace Steverzag.PropertySelectors.Serialization
{
	/// <summary>
	/// Reads and writes a <see cref="PropertySelector"/> as its selector text, so a DTO field or a saved definition can
	/// hold one directly. <see cref="PropertySelector"/> names it with <see cref="JsonConverterAttribute"/>; nothing needs
	/// registering.
	/// </summary>
	/// <remarks>
	/// Only the non-generic form binds (decision 161): binding can't know which <see cref="SelectorPolicy"/> applies, so
	/// convert with <c>policy.Parse&lt;T&gt;</c> or <see cref="PropertySelectorExtensions.ToGeneric{T}(PropertySelector)"/>
	/// once it can. An invalid selector is a <see cref="JsonException"/> whose message is the selector's error and whose
	/// inner exception is the <see cref="SelectorParseException"/>, so ASP.NET answers 400.
	/// </remarks>
	public sealed class PropertySelectorJsonConverter : JsonConverter<PropertySelector>
	{
		/// <inheritdoc/>
		/// <remarks>The empty string is the empty selector, the root itself, which is <see langword="null"/> in this form.</remarks>
		public override PropertySelector? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType is not JsonTokenType.String)
				throw new JsonException($"A selector must be a string, not {Describe(reader.TokenType)}.");

			var text = reader.GetString()!;
			try
			{
				return PropertySelectorBinding.Parse(text);
			}
			catch (SelectorParseException e)
			{
				throw new JsonException(e.Message, e);
			}
		}

		/// <inheritdoc/>
		public override void Write(Utf8JsonWriter writer, PropertySelector value, JsonSerializerOptions options)
		{
			ArgumentNullException.ThrowIfNull(writer);
			ArgumentNullException.ThrowIfNull(value);
			writer.WriteStringValue(value.ToString());
		}

		private static string Describe(JsonTokenType token) => token switch
		{
			JsonTokenType.Number => "a number",
			JsonTokenType.True or JsonTokenType.False => "a boolean",
			JsonTokenType.StartObject => "an object",
			JsonTokenType.StartArray => "an array",
			_ => token.ToString(),
		};
	}
}
