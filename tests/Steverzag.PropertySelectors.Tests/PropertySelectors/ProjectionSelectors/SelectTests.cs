using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;

namespace Steverzag.PropertySelectors.Tests.ProjectionSelectors;

/// <summary><c>Select(value)</c> on a collection (decision 169).</summary>
public class SelectTests
{
    public class Product
    {
        public string Name { get; set; } = "";
    }

    public class Line
    {
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public int? Discount { get; set; }
        public Product? Product { get; set; }
        public List<string> Tags { get; set; } = [];
    }

    public class Order
    {
        public int Factor { get; set; } = 10;
        public string Name { get; set; } = "First";
        public List<Line> Lines { get; set; } = [];
        public int[] Numbers { get; set; } = [];
        public List<Line> Empty { get; set; } = [];
    }

    private static Order Sample() => new()
    {
        Lines =
        [
            new() { Quantity = 2, Price = 10m, Discount = 1, Product = new() { Name = "Lamp" }, Tags = ["a", "b"] },
            new() { Quantity = 4, Price = 5m, Discount = null, Product = null, Tags = [] },
            new() { Quantity = 1, Price = 50m, Discount = 3, Product = new() { Name = "Desk" }, Tags = ["a"] },
        ],
        Numbers = [3, 8, 3],
    };

    private static Expression Build(PropertySelector selector, out ParameterExpression parameter)
        => SelectorExpressions.CreateMemberAccess(parameter = Expression.Parameter(typeof(Order), "o"), selector);

    private static object? Evaluate(PropertySelector selector)
    {
        var body = Build(selector, out var parameter);
        return Expression.Lambda<Func<Order, object?>>(Expression.Convert(body, typeof(object)), parameter).Compile()(Sample());
    }

    public static TheoryData<string, Type, object?> Results => new()
    {
        { "Lines|Select(Quantity * Price)|Distinct()|Count()", typeof(int), 2 },
        { "Lines|Select(Quantity * Price)|OrderByDescending($)|Take(2)|Sum()", typeof(decimal), 70m },
        { "Lines|Select(Quantity * Price)|OrderByDescending()|First()", typeof(decimal), 50m },
        { "Lines|Select(Quantity * Price)|Where($ > 20)|Count()", typeof(int), 1 },
        { "Lines|Select(Quantity * Price)|Max()", typeof(decimal?), 50m },
        { "Lines|OrderBy(Price)|Select(Quantity)|First()", typeof(int), 4 },
        { "Lines|Where(Price > 5)|Select($.Quantity)|Sum()", typeof(int), 3 },
        { "Lines|Select(Quantity > 1)|All($)", typeof(bool), false },
        { "Lines|Select(Quantity * $root.Factor)|Sum()", typeof(int), 70 },
        { "Lines|Select(Quantity)|Any($ == $root.Numbers|Count() + 1)", typeof(bool), true },
        { "Lines|Select(Quantity)|Select($ + 1)|Sum()", typeof(int), 10 },
        { "Lines|Select($)|Sum(Quantity)", typeof(int), 7 },
        { "Lines|Select(1)|Sum()", typeof(int), 3 },
        { "Numbers|Select($ * 2)|Sum()", typeof(int), 28 },
        { "Lines|Select(Discount)|Sum()", typeof(int?), 4 },
        { "Lines|Select(Discount)|Distinct()|Count()", typeof(int), 3 },
        { "Lines|Select(Product.Name)|Distinct()|Count()", typeof(int), 3 },
        { "Lines|Select(Product.Name|Length)|Max()", typeof(int?), 4 },
        { "Lines|Select(Tags|Count())|Max()", typeof(int?), 2 },
        { "Lines|Select(Tags)|Count()", typeof(int), 3 },
        { "Lines|Select(Tags|Where($ == \"a\"))|Count($|Any())", typeof(int), 2 },
        { "Empty|Select(Quantity)|First()", typeof(int), 0 },
        { "Empty|Select(Quantity)|Max()", typeof(int?), null },
        { "Lines|Select(Quantity)|Count() + 1", typeof(int), 4 },
    };

    [Theory]
    [MemberData(nameof(Results))]
    public void TheValues_AreLinqs(string text, Type type, object? expected)
    {
        PropertySelector<Order> generic = text;
        PropertySelector nonGeneric = text;

        Assert.Equal(type, generic.Type);
        Assert.Equal(type, Build(generic, out _).Type);
        Assert.Equal(type, Build(nonGeneric, out _).Type);
        Assert.Equal(expected, Evaluate(generic));
        Assert.Equal(expected, Evaluate(nonGeneric));
        Assert.Equal(text, generic.ToString());
        Assert.Equal(text, nonGeneric.ToString());
    }

    public static TheoryData<string, Type> ElementTypes => new()
    {
        { "Lines|Select(Quantity)", typeof(IEnumerable<int>) },
        { "Lines|Select(Discount)", typeof(IEnumerable<int?>) },
        { "Lines|Select(Product.Name|Length)", typeof(IEnumerable<int?>) },
        { "Lines|Select(Product)", typeof(IEnumerable<Product>) },
        { "Lines|Select(Quantity > 1)", typeof(IEnumerable<bool>) },
        { "Lines|Select(Tags)", typeof(IEnumerable<List<string>>) },
        { "Lines|Select(Tags|Take(1))", typeof(IEnumerable<IEnumerable<string>>) },
    };

    [Theory]
    [MemberData(nameof(ElementTypes))]
    public void TheElementType_IsTheValuesType(string text, Type type)
    {
        PropertySelector<Order> selector = text;

        Assert.Equal(type, selector.Type);
        Assert.Equal(type, Build(selector, out _).Type);
    }

    [Fact]
    public void ACollectionAsTheValue_Nests_WhileAPathFlattens()
    {
        Assert.Equal(3, Evaluate((PropertySelector<Order>)"Lines|Select(Tags)|Count()"));
        Assert.Equal(3, Assert.IsAssignableFrom<IEnumerable<string>>(Evaluate((PropertySelector<Order>)"Lines.Tags")).Count());
        Assert.Equal(typeof(IEnumerable<string>), ((PropertySelector<Order>)"Lines.Tags").Type);
    }

    [Fact]
    public void AMemberAlone_BuildsWhatThePathBuilds()
    {
        Assert.Equal(
            Build((PropertySelector<Order>)"Lines.Quantity", out _).ToString().Replace("y", "x"),
            Build((PropertySelector<Order>)"Lines|Select(Quantity)", out _).ToString().Replace("y", "x"));
    }

    [Theory]
    [InlineData("Lines|Select()")]
    [InlineData("Lines|Select(Quantity, Price)")]
    [InlineData("Lines|Select(null)")]
    [InlineData("Lines|Select(Factor)")]
    [InlineData("Lines|Select(Quantity)|Sum(Price)")]
    [InlineData("Lines|OrderBy(Price)|Select(Quantity)|ThenBy($)")]
    [InlineData("Name|Select(Length)")]
    [InlineData("Factor|Select($)")]
    [InlineData("Select(Lines, Quantity)")]
    public void AWrongCall_IsRejected(string text)
    {
        Assert.Throws<SelectorParseException>(() => (PropertySelector<Order>)text);
    }

    [Fact]
    public void Completion_OffersTheElementInside_AndTheValueAfter()
    {
        var inside = SelectorPolicy.All.Complete<Order>("Lines|Select(");
        Assert.Contains("Quantity", inside.Members.Select(m => m.Name));
        Assert.DoesNotContain("Factor", inside.Members.Select(m => m.Name));
        Assert.Equal(typeof(Line), inside.ElementReferenceType);

        var after = SelectorPolicy.All.Complete<Order>("Lines|Select(Quantity * Price)|");
        Assert.DoesNotContain("Quantity", after.Members.Select(m => m.Name));
        var functions = after.Functions.Select(f => f.Function.Name).ToList();
        Assert.Contains("Sum", functions);
        Assert.Contains("Distinct", functions);
        Assert.DoesNotContain("ThenBy", functions);
        Assert.Equal(typeof(decimal), SelectorPolicy.All.Complete<Order>("Lines|Select(Quantity * Price)|Where(").ElementReferenceType);
    }

    [Fact]
    public void AHiddenMember_StaysHiddenInside()
    {
        var policy = SelectorPolicy.All.Hide<Line>(l => l.Price);

        Assert.Throws<SelectorParseException>(() => policy.Parse<Order>("Lines|Select(Price)"));
        Assert.Equal(7, Evaluate(policy.Parse<Order>("Lines|Select(Quantity)|Sum()")));
    }

    [Fact]
    public void TheFunction_IsInTheCatalog()
    {
        var function = FunctionCatalog.Find(SelectorDefaults.ProjectSelect)!;

        Assert.True(function.IsBuiltIn);
        Assert.Equal(FunctionCategory.Projection, function.Category);
        Assert.Equal(ArgumentScope.TargetElement, function.Arguments);
    }
}
