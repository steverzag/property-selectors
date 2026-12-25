namespace Steverzag.PropertySelectors.Tests;

/// <summary>
/// In memory, functions on text follow the current culture, as C#'s own methods do; reading a selector never does
/// (decision 177).
/// </summary>
public class CultureTests
{
    public class Row
    {
        public decimal Price { get; set; } = 10.50m;
        public string Upper { get; set; } = "INFO";
        public string Hungarian { get; set; } = "csak";
        public string Lower { get; set; } = "info";
        public List<string> Words { get; set; } = ["z", "ö"];
    }

    private static void Gives(string culture, string text, object expected)
        => TestCulture.Under(culture, () => Assert.Equal(expected, SelectorExpressions.CreateLambda(SelectorPolicy.All.Parse<Row>(text)).Compile().DynamicInvoke(new Row())));

    [Theory]
    [InlineData("", "Price|ToText()", "10.50")]
    [InlineData("de-DE", "Price|ToText()", "10,50")]
    [InlineData("", "Upper|ToLower()", "info")]
    [InlineData("tr-TR", "Upper|ToLower()", "ınfo")]
    [InlineData("", "Lower|ToUpper()", "INFO")]
    [InlineData("tr-TR", "Lower|ToUpper()", "İNFO")]
    [InlineData("", "Upper|ToLower() == \"info\"", true)]
    [InlineData("tr-TR", "Upper|ToLower() == \"info\"", false)]
    [InlineData("", "Upper|Compare(\"info\") > 0", true)]
    [InlineData("tr-TR", "Upper|Compare(\"info\") > 0", false)]
    [InlineData("", "Hungarian|StartsWith(\"c\")", true)]
    [InlineData("hu-HU", "Hungarian|StartsWith(\"c\")", false)]
    [InlineData("", "Hungarian|IndexOf(\"s\")", 1)]
    [InlineData("hu-HU", "Hungarian|IndexOf(\"s\")", -1)]
    [InlineData("de-DE", "Words|OrderBy($)|First()", "ö")]
    [InlineData("sv-SE", "Words|OrderBy($)|First()", "z")]
    [InlineData("de-DE", "Words|Max()", "z")]
    [InlineData("sv-SE", "Words|Max()", "ö")]
    public void TextFunctions_FollowTheCurrentCulture(string culture, string text, object expected) => Gives(culture, text, expected);

    [Theory]
    [InlineData("tr-TR")]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    [InlineData("hu-HU")]
    public void ReadingASelector_AndComparingCharacters_DoNot(string culture)
    {
        Gives(culture, "Price * -1.5", -15.75m);
        Gives(culture, "Upper == \"INFO\"", true);
        Gives(culture, "Hungarian|Contains(\"c\")", true);
        TestCulture.Under(culture, () =>
        {
            Assert.Equal("Price * -1.5", SelectorPolicy.All.Parse<Row>("Price * -1.5").ToString());
            Assert.Throws<SelectorParseException>(() => SelectorPolicy.All.Parse<Row>("price"));
        });
    }
}
