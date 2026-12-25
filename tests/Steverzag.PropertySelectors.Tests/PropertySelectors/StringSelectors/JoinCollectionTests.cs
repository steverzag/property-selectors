using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;
using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.Tests;

public class JoinCollectionTests
{
    public class Order
    {
        public string Name { get; set; } = "";
        public string Separator { get; set; } = "-";
        public List<string> Tags { get; set; } = [];
        public string[] Codes { get; set; } = [];
        public List<Guid> Ids { get; set; } = [];
        public List<Line> Lines { get; set; } = [];
    }

    public class Line
    {
        public string? Name { get; set; }
        public int Quantity { get; set; }
        public List<string> Notes { get; set; } = [];
    }

    private static readonly Order Sample = new()
    {
        Name = "o1",
        Tags = ["b", "a"],
        Codes = ["x"],
        Lines = [new() { Name = "z", Quantity = 2, Notes = ["n1", "n2"] }, new() { Quantity = 1 }, new() { Name = "y", Quantity = 3 }],
    };

    [Theory]
    [InlineData("Tags|Join(\", \")", "b, a")]
    [InlineData("Codes|Join(\", \")", "x")]
    [InlineData("Lines.Name|Join(\", \")", "z, , y")]
    [InlineData("Lines.Name|Where($ != null)|Join(\", \")", "z, y")]
    [InlineData("Lines|Where(Quantity > 1)|OrderBy(Name)|Select(Name)|Join(\", \")", "y, z")]
    [InlineData("Lines|Select(Quantity|ToText())|Join(\"+\")", "2+1+3")]
    [InlineData("Lines.Quantity|Select($|ToText())|Join(\"+\")", "2+1+3")]
    [InlineData("Lines.Notes|Join(\"/\")", "n1/n2")]
    [InlineData("Lines|Select(Notes|Join(\"/\"))|First()", "n1/n2")]
    [InlineData("Lines|Select(Notes|Join($root.Separator))|First()", "n1-n2")]
    [InlineData("Tags|Join(\", \")|ToUpper()", "B, A")]
    [InlineData("Tags|Join(Separator)", "b-a")]
    [InlineData("Tags|Join(Join(\"\", Separator, \">\"))", "b->a")]
    [InlineData("Join(\": \", Name, Tags|Join(\", \"))", "o1: b, a")]
    [InlineData("$root|Tags|Join(\", \")", "b, a")]
    public void JoinsTheElements_InBothForms(string text, string expected)
    {
        PropertySelector<Order> generic = text;
        Assert.Equal(typeof(string), generic.Type);
        Assert.Equal(expected, Evaluate(generic, Sample));
        Assert.Equal(expected, Evaluate((PropertySelector<Order>)generic.ToString(), Sample));

        if (!text.Contains("$root"))
            Assert.Equal(expected, Evaluate((PropertySelector)text, Sample));
    }

    [Fact]
    public void ACollectionWithNoElements_GivesAnEmptyText()
        => Assert.Equal("", Evaluate((PropertySelector<Order>)"Tags|Join(\", \")", new Order()));

    [Fact]
    public void ItBuildsTheOverloadForACollection()
    {
        var call = Assert.IsAssignableFrom<MethodCallExpression>(Build((PropertySelector<Order>)"Tags|Join(\", \")").Body);

        Assert.Equal(typeof(string).GetMethod("Join", [typeof(string), typeof(IEnumerable<string>)]), call.Method);
    }

    [Theory]
    [InlineData("Name|Join(\", \")",
        "Join must be applied to a collection of strings, not a string: 'Join(\", \")'. To join separate strings, start the chain with it: 'Join(separator, first, second)'.")]
    [InlineData("Lines.Quantity|Join(\", \")",
        "Join must be applied to a collection of strings, not an IEnumerable<int>: 'Join(\", \")'. Turn each element into text first: 'Select($|ToText())'.")]
    [InlineData("Lines|Join(\", \")",
        "Join must be applied to a collection of strings, not a List<Line>: 'Join(\", \")'. Choose the text of each element first, with 'Select(…)'.")]
    [InlineData("Ids|Join(\", \")",
        "Join must be applied to a collection of strings, not a List<Guid>: 'Join(\", \")'. Choose the text of each element first, with 'Select(…)'.")]
    [InlineData("Join(\", \", Tags)",
        "Join: argument 2 ('Tags') must be a string, not a List<string>: 'Join(\", \", Tags)'. To join a collection, pipe it: 'Tags|Join(\", \")'.")]
    [InlineData("Join(Tags, \", \")",
        "Join: argument 1 ('Tags') must be a string, not a List<string>: 'Join(Tags, \", \")'. To join a collection, pipe it: 'Tags|Join(\", \")'.")]
    [InlineData("Join(\", \", Name, Tags)",
        "Join: argument 3 ('Tags') must be a string, not a List<string>: 'Join(\", \", Name, Tags)'.")]
    [InlineData("Tags|Join()", "Join can't be called with no arguments: 'Join()'. It takes 1 argument.")]
    [InlineData("Tags|Join(\", \", Name)", "Join can't be called with 2 arguments: 'Join(\", \", Name)'. It takes 1 argument.")]
    [InlineData("Tags|Join(1)", "Join: argument 1 ('1') must be a string, not an int: 'Join(1)'.")]
    public void ACallThatDoesntFit_SaysWhatToWrite(string text, string expected)
    {
        Assert.Equal(expected, Assert.Throws<SelectorParseException>(() => (PropertySelector<Order>)text).Detail);
        Assert.Throws<SelectorParseException>(() => Evaluate((PropertySelector)text, Sample));
    }

    [Fact]
    public void TheCatalogOffersIt_OnlyAfterACollectionOfStrings()
    {
        var match = Assert.Single(FunctionCatalog.After(typeof(List<string>)), m => m.Function.Name == "Join");
        Assert.Equal("Join(", match.Text);
        Assert.Equal(typeof(string), match.ResultType);
        Assert.Single(match.Parameters);
        Assert.Null(match.Rest);

        foreach (var type in new[] { typeof(string), typeof(int), typeof(List<int>), typeof(List<Line>) })
            Assert.DoesNotContain(FunctionCatalog.After(type), m => m.Function.Name == "Join");
    }

    [Fact]
    public void Completion_AsksForOneArgument_WhenPiped()
    {
        Assert.Contains(SelectorPolicy.All.Complete<Order>("Tags|").Functions, m => m.Function.Name == "Join");
        Assert.Single(SelectorPolicy.All.Complete<Order>("Tags|Join(").Argument!.Constraints);
        Assert.Empty(SelectorPolicy.All.Complete<Order>("Tags|Join(\", \", ").Argument!.Constraints);
        Assert.Single(SelectorPolicy.All.Complete<Order>("Join(\", \", Name, ").Argument!.Constraints);
    }

    private static LambdaExpression Build(PropertySelector selector)
    {
        var root = Expression.Parameter(typeof(Order), "o");
        return Expression.Lambda(SelectorExpressions.CreateMemberAccess(root, selector), root);
    }

    private static object? Evaluate(PropertySelector selector, Order order) => Build(selector).Compile().DynamicInvoke(order);
}
