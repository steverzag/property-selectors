using System.Linq.Expressions;

namespace Steverzag.PropertySelectors.Tests;

public class BuildTimeTypeErrorTests
{
    public class Line
    {
        public int Id { get; set; }
    }

    public class Item
    {
        public int Age { get; set; } = 30;
        public string Name { get; set; } = "Ann";
        public DateTime Created { get; set; }
        public decimal Price { get; set; }
        public double Ratio { get; set; }
        public List<Line> Lines { get; set; } = [new()];
        public List<string> Tags { get; set; } = ["a"];
    }

    private static void Build(PropertySelector selector)
        => SelectorExpressions.CreateMemberAccess(Expression.Parameter(typeof(Item), "x"), selector);

    public static TheoryData<string> Mismatches =>
    [
        "true|Trim()",
        "Age|Trim()",
        "Created|ToUpper()",
        "Count()",
        "Age|Sum()",
        "Tags|Sum()",
        "Tags|Average()",
        "Age|First()",
        "Name|Sqrt()",
        "Lines|Round()",
        "Greatest(Name, 1)",
        "Age|Pow(Name)",
        "Name|AddDays(1)",
        "Created|AddDays(Name)",
        "Name|Concat(Age)",
        "Age|Coalesce(Name)",
        "Lines|OrderBy(Id)|Trim()",
    ];

    [Theory]
    [MemberData(nameof(Mismatches))]
    public void ATypeMismatch_IsASelectorParseException_WithTheSameDetailInBothForms(string text)
    {
        var generic = Assert.Throws<SelectorParseException>(() => (PropertySelector<Item>)text);

        PropertySelector nonGeneric = text;
        var whenBuilt = Assert.Throws<SelectorParseException>(() => Build(nonGeneric));

        Assert.Equal(generic.Detail, whenBuilt.Detail);
    }

    [Theory]
    [InlineData("true|Trim()", 5, "Trim()")]
    [InlineData("Name|Sqrt()", 5, "Sqrt()")]
    [InlineData("Greatest(Name, 1)", 0, "Greatest(Name, 1)")]
    [InlineData("Created|AddDays(Name)", 8, "AddDays(Name)")]
    [InlineData("Lines|Where(Id)", 6, "Where(Id)")]
    [InlineData("Age + Tags|Sum()", 11, "Sum()")]
    [InlineData("Age > 1 && Lines|Where(Id)|Any()", 17, "Where(Id)")]
    [InlineData("If(Age > 1, Name|First(), 1)", 17, "First()")]
    [InlineData("Lines|Any(Id > 1 && $.Id|Trim() == \"a\")", 25, "Trim()")]
    [InlineData("Lines|Any($root.Age|Trim() == \"a\")", 20, "Trim()")]
    [InlineData("(Age + 1)|Trim()", 10, "Trim()")]
    [InlineData("Age  +  Round( Name , 2 )", 8, "Round( Name , 2 )")]
    [InlineData("Age|Greatest(Age * Name)", 17, "*")]
    [InlineData("(Name > 1) == true", 6, ">")]
    [InlineData("Age * -Name", 6, "-")]
    [InlineData("Age > 1 && Price > 1e30", 19, "1e30")]
    public void TheErrorPointsAtTheSamePlace_InTheWholeText_InBothForms(string text, int position, string token)
    {
        var generic = Assert.Throws<SelectorParseException>(() => (PropertySelector<Item>)text);
        Assert.Equal((text, position, token), (generic.Selector, generic.Position, generic.Token));

        PropertySelector nonGeneric = text;
        var exception = Assert.Throws<SelectorParseException>(() => Build(nonGeneric));

        Assert.Equal(text, exception.Selector);
        Assert.Equal(position, exception.Position);
        Assert.Equal(token, exception.Token);
    }

    [Theory]
    [InlineData("Age > 1 && $root.Price % -Ratio > 0", 23, "%")]
    [InlineData("Coalesce($root)", 0, "Coalesce($root)")]
    public void AnErrorBothFormsFindWhenBuilt_PointsIntoTheWholeText(string text, int position, string token)
    {
        PropertySelector<Item> generic = text;
        PropertySelector nonGeneric = text;

        foreach (var selector in new[] { generic, nonGeneric })
        {
            var exception = Assert.Throws<SelectorParseException>(() => Build(selector));
            Assert.Equal((text, position, token), (exception.Selector, exception.Position, exception.Token));
        }
    }

    [Theory]
    [InlineData("Lines|Count()")]
    [InlineData("Name|Length")]
    [InlineData("Age|Sqrt()")]
    [InlineData("Created|AddDays(Age)")]
    [InlineData("DateOnly(\"2024-01-31\")")]
    [InlineData("Now()|Year")]
    public void AWellTypedNonGenericSelector_StillBuilds(string text)
    {
        PropertySelector nonGeneric = text;

        Build(nonGeneric);
    }
}
