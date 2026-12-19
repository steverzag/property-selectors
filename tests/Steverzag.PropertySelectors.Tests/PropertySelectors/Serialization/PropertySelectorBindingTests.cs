using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Steverzag.PropertySelectors.Serialization;

namespace Steverzag.PropertySelectors.Tests.Serialization;

/// <summary>
/// The non-generic <see cref="PropertySelector"/> binds from text through System.Text.Json, a <see cref="TypeConverter"/>
/// and <see cref="IParsable{TSelf}"/>; the generic form doesn't (decision 161).
/// </summary>
public class PropertySelectorBindingTests
{
    public record Request(PropertySelector? Total);

    public record GenericRequest(PropertySelector<Order> Total);

    public class Order
    {
        public int Quantity { get; set; }
    }

    private static T ParseWith<T>(string text) where T : IParsable<T> => T.Parse(text, null);

    private static bool TryParseWith<T>(string? text, out T? result) where T : IParsable<T> => T.TryParse(text, null, out result);

    #region System.Text.Json

    [Theory]
    [InlineData("Lines|Sum(Quantity * UnitPrice)")]
    [InlineData("Customer.Address.City")]
    [InlineData(":total")]
    [InlineData("Price > Cost")]
    public void Json_ReadsSelectorText(string text)
    {
        var request = JsonSerializer.Deserialize<Request>($$"""{"Total":{{JsonSerializer.Serialize(text)}}}""");

        Assert.Equal(((PropertySelector)text).ToString(), request!.Total!.ToString());
    }

    [Fact]
    public void Json_WritesTheNormalizedText_AndReadsItBack()
    {
        var original = new Request("((Amount + 2)) * 3");

        var json = JsonSerializer.Serialize(original);
        var back = JsonSerializer.Deserialize<Request>(json);

        Assert.Equal("(Amount + 2) * 3", JsonSerializer.Deserialize<JsonElement>(json).GetProperty("Total").GetString());
        Assert.Equal(original.Total!.ToString(), back!.Total!.ToString());
    }

    [Fact]
    public void Json_Null_IsNull()
    {
        var request = JsonSerializer.Deserialize<Request>("""{"Total":null}""");

        Assert.Null(request!.Total);
    }

    [Fact]
    public void Json_EmptyString_IsTheEmptySelector_WhichIsNull()
    {
        var request = JsonSerializer.Deserialize<Request>("""{"Total":""}""");

        Assert.Null(request!.Total);
        Assert.Null((PropertySelector)"");
    }

    [Fact]
    public void Json_InvalidSelector_IsAJsonException_WithTheSelectorError()
    {
        var e = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Request>("""{"Total":"Lines|Summ("}"""));

        var inner = Assert.IsType<SelectorParseException>(e.InnerException);
        Assert.Equal(inner.Message, e.Message);
        Assert.Equal("$.Total", e.Path);
    }

    [Fact]
    public void Json_SelectorOverTheLimits_IsAJsonException()
    {
        var text = new string('A', SelectorLimits.MaxLength + 1);

        var e = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Request>($$"""{"Total":"{{text}}"}"""));

        Assert.IsType<SelectorParseException>(e.InnerException);
    }

    [Theory]
    [InlineData("3", "a number")]
    [InlineData("true", "a boolean")]
    [InlineData("{}", "an object")]
    [InlineData("[]", "an array")]
    public void Json_NotAString_IsAJsonException(string value, string described)
    {
        var e = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Request>($$"""{"Total":{{value}}}"""));

        Assert.Contains($"A selector must be a string, not {described}.", e.Message);
    }

    [Fact]
    public void Json_GenericForm_DoesNotBind()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<GenericRequest>("""{"Total":"Quantity"}"""));
    }

    [Fact]
    public void Json_WorksWithSourceGeneration()
    {
        var request = JsonSerializer.Deserialize("""{"Total":"Lines|Count()"}""", BindingJsonContext.Default.Request);

        Assert.Equal("Lines|Count()", request!.Total!.ToString());
        Assert.Equal("""{"Total":"Lines|Count()"}""", JsonSerializer.Serialize(request, BindingJsonContext.Default.Request));
    }

    #endregion

    #region TypeConverter

    [Fact]
    public void TypeConverter_ConvertsFromAndToText()
    {
        var converter = TypeDescriptor.GetConverter(typeof(PropertySelector));

        var selector = Assert.IsAssignableFrom<PropertySelector>(converter.ConvertFromInvariantString("Lines|Sum(Quantity)"));

        Assert.True(converter.CanConvertFrom(typeof(string)));
        Assert.Equal("Lines|Sum(Quantity)", converter.ConvertToInvariantString(selector));
    }

    [Fact]
    public void TypeConverter_EmptyString_IsNull()
    {
        Assert.Null(TypeDescriptor.GetConverter(typeof(PropertySelector)).ConvertFromInvariantString(""));
    }

    [Fact]
    public void TypeConverter_InvalidSelector_IsASelectorParseException()
    {
        var converter = TypeDescriptor.GetConverter(typeof(PropertySelector));

        Assert.Throws<SelectorParseException>(() => converter.ConvertFromInvariantString("Lines|Summ("));
    }

    [Fact]
    public void TypeConverter_GenericForm_IsRefusedWithWhatToDo()
    {
        var converter = TypeDescriptor.GetConverter(typeof(PropertySelector<Order>));

        var e = Assert.Throws<NotSupportedException>(() => converter.ConvertFromInvariantString("Quantity"));

        Assert.Contains("PropertySelector<Order>", e.Message);
        Assert.Contains("ToGeneric<T>()", e.Message);
    }

    #endregion

    #region IParsable

    [Fact]
    public void Parsable_Parse_ParsesTheText()
    {
        var selector = ParseWith<PropertySelector>("Customer.Name");

        Assert.Equal("Customer.Name", selector.ToString());
    }

    [Fact]
    public void Parsable_Parse_InvalidSelector_IsASelectorParseException()
    {
        Assert.Throws<SelectorParseException>(() => ParseWith<PropertySelector>("Lines|Summ("));
    }

    [Fact]
    public void Parsable_Parse_Null_IsAnArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ParseWith<PropertySelector>(null!));
    }

    [Fact]
    public void Parsable_Parse_Empty_IsRefused_AsItHasNoValue()
    {
        var e = Assert.Throws<SelectorParseException>(() => ParseWith<PropertySelector>(""));

        Assert.Contains("root itself", e.Message);
    }

    [Theory]
    [InlineData("Lines|Summ(")]
    [InlineData(" ")]
    [InlineData("")]
    [InlineData(null)]
    public void Parsable_TryParse_InvalidEmptyOrNull_IsFalse(string? text)
    {
        Assert.False(TryParseWith<PropertySelector>(text, out var result));
        Assert.Null(result);
    }

    [Fact]
    public void Parsable_TryParse_Valid_IsTrue()
    {
        Assert.True(TryParseWith<PropertySelector>("Lines|Count()", out var result));
        Assert.Equal("Lines|Count()", result!.ToString());
    }

    #endregion
}

[JsonSerializable(typeof(PropertySelectorBindingTests.Request))]
internal partial class BindingJsonContext : JsonSerializerContext;
