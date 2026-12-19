using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;

namespace Steverzag.PropertySelectors.Tests.FilteringSelectors;

/// <summary>
/// <c>Where</c>, <c>Any</c>, <c>All</c>, <c>Count(cond)</c> and <c>LongCount(cond)</c> (decision PS-160): a condition read on
/// each element of a collection.
/// </summary>
public class FilteringSelectorTests
{
    public class Line
    {
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public bool Returned { get; set; }
        public bool? Checked { get; set; }
        public string Status { get; set; } = "Open";
        public List<Part> Parts { get; set; } = [];
    }

    public class Part
    {
        public double Weight { get; set; }
    }

    public class Order
    {
        public string Status { get; set; } = "Closed";
        public int Quantity { get; set; } = 1000;
        public List<Line> Lines { get; set; } = [];
        public List<string> Tags { get; set; } = [];
        public List<int> Numbers { get; set; } = [];
        public List<bool> Flags { get; set; } = [];
        public Customer? Customer { get; set; }
    }

    public class Customer
    {
        public List<Order> Orders { get; set; } = [];
    }

    private static Order Sample() => new()
    {
        Lines =
        [
            new() { Quantity = 2, UnitPrice = 10m, Returned = false, Checked = true, Parts = [new() { Weight = 1 }, new() { Weight = 7 }] },
            new() { Quantity = 6, UnitPrice = 1.5m, Returned = true, Checked = null, Status = "Closed", Parts = [new() { Weight = 2 }] },
            new() { Quantity = 9, UnitPrice = 2m, Returned = true, Checked = false },
        ],
        Tags = ["red", "blue"],
        Numbers = [3, 8, 12],
        Flags = [true, true],
    };

    private static object? Evaluate(PropertySelector selector, Order order)
    {
        var parameter = Expression.Parameter(typeof(Order), "o");
        var body = SelectorExpressions.CreateMemberAccess(parameter, selector);
        return Expression.Lambda<Func<Order, object?>>(Expression.Convert(body, typeof(object)), parameter).Compile()(order);
    }

    public static TheoryData<string, Type, object> Results => new()
    {
        { "Lines|Where(Returned)|Sum(Quantity)", typeof(int), 15 },
        { "Lines|Where($.Returned)|Sum($.Quantity)", typeof(int), 15 },
        { "Lines|Where(Quantity > 5)|Count()", typeof(int), 2 },
        { "Lines|Where(!Returned)|Sum(Quantity * UnitPrice)", typeof(decimal), 20m },
        { "Lines|Where(Returned && Quantity < 9)|First()|Quantity", typeof(int?), 6 },
        { "Lines|Where(Returned)|OrderByDescending(Quantity)|First()|Quantity", typeof(int?), 9 },
        { "Lines|Any()", typeof(bool), true },
        { "Lines|Any(Quantity > 8)", typeof(bool), true },
        { "Lines|Any(Quantity > 9)", typeof(bool), false },
        { "Lines|Any(Status == \"Closed\")", typeof(bool), true },
        { "Lines|All(Quantity > 0)", typeof(bool), true },
        { "Lines|All(Returned)", typeof(bool), false },
        { "Lines|Count(Returned)", typeof(int), 2 },
        { "Lines|LongCount(Quantity >= 6)", typeof(long), 2L },
        { "Lines|Count()", typeof(int), 3 },
        { "Tags|Any($ == \"red\")", typeof(bool), true },
        { "Tags|Any($ == \"green\")", typeof(bool), false },
        { "Tags|Where($.Length > 3)|Count()", typeof(int), 1 },
        { "Numbers|Where($ > 5)|Sum()", typeof(int), 20 },
        { "Numbers|Count($ * 2 > 10)", typeof(int), 2 },
        { "Numbers|Sum($ * 2)", typeof(int), 46 },
        { "Numbers|OrderByDescending($)|First()", typeof(int), 12 },
        { "Flags|All($)", typeof(bool), true },
        { "Lines|Sum($.Quantity * $.UnitPrice)", typeof(decimal), 47m },
        { "Lines|Any($.Parts|Any($.Weight > 5))", typeof(bool), true },
        { "Lines|Count($.Parts|Any())", typeof(int), 2 },
        { "Lines|Where(Returned)|Any(Parts|Sum(Weight) > 1)", typeof(bool), true },
        { "Lines|Any(Checked == true)", typeof(bool), true },
        { "Lines|Count(Checked != false)", typeof(int), 2 },
        { "Lines|Sum(If($.Returned, 0, $.Quantity))", typeof(int), 2 },
        { "Lines|Where(Returned)|Count() + 1", typeof(int), 3 },
        { "Lines|Any(Quantity > 8) && Tags|Any($ == \"blue\")", typeof(bool), true },
    };

    [Theory]
    [MemberData(nameof(Results))]
    public void TheCondition_IsReadOnEachElement(string text, Type type, object expected)
    {
        PropertySelector<Order> generic = text;
        PropertySelector nonGeneric = text;

        Assert.Equal(type, generic.Type);
        Assert.Equal(expected, Evaluate(generic, Sample()));
        Assert.Equal(expected, Evaluate(nonGeneric, Sample()));
    }

    [Fact]
    public void ABareName_IsTheElements_NotTheRows()
    {
        // Order also has Status and Quantity; inside the condition they are the line's (PS-160.3).
        PropertySelector<Order> status = "Lines|Count(Status == \"Closed\")";
        PropertySelector<Order> quantity = "Lines|Count(Quantity > 5)";

        Assert.Equal(1, Evaluate(status, Sample()));
        Assert.Equal(2, Evaluate(quantity, Sample()));
    }

    [Fact]
    public void AnEmptyCollection_HasNoneAndAllTrue()
    {
        var order = new Order();

        Assert.Equal(false, Evaluate((PropertySelector<Order>)"Lines|Any()", order));
        Assert.Equal(false, Evaluate((PropertySelector<Order>)"Lines|Any(Returned)", order));
        Assert.Equal(true, Evaluate((PropertySelector<Order>)"Lines|All(Returned)", order));
        Assert.Equal(0, Evaluate((PropertySelector<Order>)"Lines|Count(Returned)", order));
        Assert.Equal(0, Evaluate((PropertySelector<Order>)"Lines|Where(Returned)|Sum(Quantity)", order));
    }

    [Theory]
    [InlineData("Customer.Orders|Any()", typeof(bool))]
    [InlineData("Customer.Orders|All(Status == \"x\")", typeof(bool))]
    [InlineData("Customer.Orders|Count(Status == \"x\")", typeof(int))]
    [InlineData("Customer.Orders|Count()", typeof(int))]
    public void AfterAnOptionalNavigation_ACollectionIsNotNull_As076Says(string text, Type type)
    {
        PropertySelector<Order> selector = text;

        Assert.Equal(type, selector.Type);
    }

    [Theory]
    [InlineData("Lines|Where(Quantity)", "Where: argument 1 ('Quantity') must be a boolean, not an int: 'Where(Quantity)'.")]
    [InlineData("Lines|Any(Status)", "Any: argument 1 ('Status') must be a boolean, not a string: 'Any(Status)'.")]
    [InlineData("Lines|Where(Checked)", "Where: the condition ('Checked') is bool?, and a condition must be bool. Write 'Checked == true' (null counts as false) or 'Checked != false' (null counts as true).")]
    [InlineData("Lines|All(Checked)", "All: the condition ('Checked') is bool?, and a condition must be bool. Write 'Checked == true' (null counts as false) or 'Checked != false' (null counts as true).")]
    [InlineData("Lines|Count(Checked)", "Count: the condition ('Checked') is bool?, and a condition must be bool. Write 'Checked == true' (null counts as false) or 'Checked != false' (null counts as true).")]
    [InlineData("Status|Where(true)", "Where must be applied to a collection, not a string: 'Where(true)'.")]
    public void AWrongCondition_IsRejectedWhenParsed(string text, string detail)
    {
        var exception = Assert.Throws<SelectorParseException>(() => (PropertySelector<Order>)text);

        Assert.Equal(detail, exception.Detail);
    }

    [Theory]
    [InlineData("Lines|Where(Quantity)", "must be a boolean")]
    [InlineData("Lines|Where(Checked)", "is bool?, and a condition must be bool")]
    [InlineData("Lines|Count(Checked)", "is bool?, and a condition must be bool")]
    public void AWrongCondition_IsRejectedWhenBuilt_InTheNonGenericForm(string text, string detail)
    {
        PropertySelector selector = text;

        var exception = Assert.Throws<SelectorParseException>(() => Evaluate(selector, Sample()));

        Assert.Contains(detail, exception.Detail);
    }

    [Theory]
    [InlineData("Lines|All()")]
    [InlineData("Lines|Where()")]
    [InlineData("Lines|Any(Returned, Returned)")]
    public void AWrongArgumentCount_IsRejected(string text)
    {
        Assert.Throws<SelectorParseException>(() => (PropertySelector<Order>)text);
    }

    [Theory]
    [InlineData("Lines|Where(Returned)|Sum(Quantity)")]
    [InlineData("Lines|Where($.Returned)|Sum($.Quantity * $.UnitPrice)")]
    [InlineData("Tags|Any($ == \"red\")")]
    [InlineData("Lines|Any($.Parts|Any($.Weight > 5))")]
    [InlineData("Numbers|Where($ > 5)|Count()")]
    [InlineData("Lines|Count(Returned)")]
    [InlineData("Lines|Any()")]
    [InlineData("Lines|Sum($.Quantity|Greatest($.Parts|Count()))")]
    [InlineData("Lines|Where($.Returned) == null")]
    public void ToString_KeepsTheTextAsWritten(string text)
    {
        Assert.Equal(text, ((PropertySelector<Order>)text).ToString());
        Assert.Equal(text, ((PropertySelector)text).ToString());
    }

    [Fact]
    public void LiteralsInTheCondition_AreParameters()
    {
        PropertySelector<Order> selector = "Lines|Any(Quantity > 8)";
        var parameter = Expression.Parameter(typeof(Order), "o");

        var body = SelectorExpressions.CreateMemberAccess(parameter, selector);

        Assert.DoesNotContain("8", body.ToString().Replace("Order", ""));
    }

    [Fact]
    public void TheFunctions_AreInTheCatalog()
    {
        Assert.Equal(FunctionCategory.Filtering, FunctionCatalog.Find("Where")!.Category);
        Assert.Equal(FunctionCategory.Filtering, FunctionCatalog.Find("Any")!.Category);
        Assert.Equal(FunctionCategory.Filtering, FunctionCatalog.Find("All")!.Category);
        Assert.Equal(ArgumentScope.TargetElement, FunctionCatalog.Find("Where")!.Arguments);
        Assert.Equal(2, FunctionCatalog.Find("Count")!.Signatures.Count);
    }
}
