using System.Diagnostics;
using System.Linq.Expressions;

namespace Steverzag.PropertySelectors.Tests;

/// <summary><c>SelectorExpressions.GetMemberReads</c> lists the members a selector's text reads (decision 176).</summary>
public class MemberReadsTests
{
    public class Product
    {
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public List<string> Tags { get; set; } = [];
    }

    public class Line
    {
        public int Quantity { get; set; }
        public bool Returned { get; set; }
        public Product Product { get; set; } = new();
        public Product? Gift { get; set; }
    }

    public class Customer
    {
        public string? Name { get; set; }
        public Customer? Parent { get; set; }
        public DateTime? Since { get; set; }
    }

    public class Order
    {
        public decimal Total { get; set; }
        public decimal Budget { get; set; }
        public bool Paid { get; set; }
        public DateTime Created { get; set; }
        public DateTime? Shipped { get; set; }
        public Customer? Customer { get; set; }
        public Customer? Payer { get; set; }
        public List<Line> Lines { get; set; } = [];
        public List<string> Codes { get; set; } = [];
    }

    private static string Reads(string text, SelectorNames? names = null, SelectorPolicy? policy = null)
        => Reads((policy ?? SelectorPolicy.All).Parse<Order>(text, names ?? SelectorNames.Empty));

    private static string Reads<T>(PropertySelector<T> selector)
        => string.Join(", ", SelectorExpressions.GetMemberReads(selector).Select(read => read.Path ?? $"?{read}"));

    [Theory]
    [InlineData("Total", "Total")]
    [InlineData("Customer.Parent.Name", "Customer, Customer.Parent, Customer.Parent.Name")]
    [InlineData("Customer|Parent|Name|Trim()|ToUpper()", "Customer, Customer.Parent, Customer.Parent.Name")]
    [InlineData("Customer", "Customer")]
    [InlineData("Total > 100 && Paid || Total < Budget", "Total, Paid, Budget")]
    [InlineData("(Total + Budget) * 2", "Total, Budget")]
    [InlineData("Lines.Product.Tags", "Lines, Lines.Product, Lines.Product.Tags")]
    [InlineData("1 + 2", "")]
    public void PathsAndOperators(string text, string expected) => Assert.Equal(expected, Reads(text));

    [Theory]
    [InlineData("Lines|Count()", "Lines")]
    [InlineData("Lines|Where(Returned)|Sum(Quantity)", "Lines, Lines.Returned, Lines.Quantity")]
    [InlineData("Lines|Where($.Returned)|Sum($.Quantity * $.Product.Price)", "Lines, Lines.Returned, Lines.Quantity, Lines.Product, Lines.Product.Price")]
    [InlineData("Lines|Any(Product.Price > $root.Budget)", "Lines, Lines.Product, Lines.Product.Price, Budget")]
    [InlineData("Lines|All(Product.Tags|Any($ == $root.Customer.Name))", "Lines, Lines.Product, Lines.Product.Tags, Customer, Customer.Name")]
    [InlineData("Codes|Any($ == \"x\")", "Codes")]
    [InlineData("Lines|OrderByDescending(Quantity)|Take(3)|First()|Product.Name", "Lines, Lines.Quantity, Lines.Product, Lines.Product.Name")]
    [InlineData("Lines|DistinctBy(Product.Name)|Count(Returned)", "Lines, Lines.Product, Lines.Product.Name, Lines.Returned")]
    [InlineData("Lines|Select(Product)|Select(Price)|Max()", "Lines, Lines.Product, Lines.Product.Price")]
    [InlineData("Lines|Select(Gift.Name)|CountDistinct()", "Lines, Lines.Gift, Lines.Gift.Name")]
    [InlineData("Lines.Product.Tags|Any($ == \"x\")", "Lines, Lines.Product, Lines.Product.Tags")]
    [InlineData("Lines|Last()|Product.Tags|Count()", "Lines, Lines.Product, Lines.Product.Tags")]
    public void Collections_ContinueTheirPath(string text, string expected) => Assert.Equal(expected, Reads(text));

    [Theory]
    [InlineData("If(Paid, Total, Budget)", "Paid, Total, Budget")]
    [InlineData("Switch(Customer.Name, \"a\", Total, Budget)", "Customer, Customer.Name, Total, Budget")]
    [InlineData("Total|In(Budget, 5)", "Total, Budget")]
    [InlineData("Customer.Name|Coalesce(Payer.Name)", "Customer, Customer.Name, Payer, Payer.Name")]
    [InlineData("Shipped|DiffMonths(Created)", "Shipped, Created")]
    [InlineData("Created.Year", "Created, Created.Year")]
    [InlineData("Shipped.Year", "Shipped, Shipped.Year")]
    [InlineData("Customer.Since.Year", "Customer, Customer.Since, Customer.Since.Year")]
    [InlineData("Customer.Name.Length", "Customer, Customer.Name, Customer.Name.Length")]
    public void Functions_ListWhatTheTextSays(string text, string expected) => Assert.Equal(expected, Reads(text));

    [Fact]
    public void AValueFromTwoPlaces_HasNoPath()
    {
        Assert.Equal("Paid, Customer, Payer, ?Customer.Name", Reads("If(Paid, Customer, Payer)|Name"));
        Assert.Equal("Paid, Customer, Customer.Name", Reads("If(Paid, Customer, Customer)|Name"));

        var read = SelectorExpressions.GetMemberReads(SelectorPolicy.All.Parse<Order>("If(Paid, Customer, Payer)|Name"))[^1];
        Assert.Null(read.Path);
        Assert.Equal(typeof(Customer).GetProperty(nameof(Customer.Name)), read.Property);
    }

    [Fact]
    public void WhatTheCallerSupplies_IsNotOpened()
    {
        var names = SelectorNames.Empty
            .AddValue("limit", 5m)
            .Add<Order, decimal>("left", o => o.Budget - o.Total)
            .Add<Order, Customer?>("parent", o => o.Customer!.Parent);
        Assert.Equal("Total", Reads("Total > :limit", names));
        Assert.Equal("", Reads(":left > 0", names));
        Assert.Equal("?Customer.Name", Reads(":parent|Name", names));

        var members = SelectorMembers.Empty
            .Add<Order, IEnumerable<Line>>("Kept", o => o.Lines.Where(l => !l.Returned))
            .Add<Order, Order>("Self", o => o)
            .Add<Line, Customer?>("Buyer", l => null);
        var policy = SelectorPolicy.All.WithMembers(members)
            .WithFunctions(SelectorFunction.Define("Twice", (decimal d) => d * 2), SelectorFunction.Define("Boss", (Customer c) => c.Parent));
        Assert.Equal("Kept, Kept.Quantity", Reads("Kept|Sum(Quantity)", policy: policy));
        Assert.Equal("Lines, Lines.Buyer, Lines.Buyer.Name", Reads("Lines|Select(Buyer.Name)", policy: policy));
        Assert.Equal("Self, Total", Reads("Self.Total", policy: policy));
        Assert.Equal("Total", Reads("Total|Twice()", policy: policy));
        Assert.Equal("Customer, ?Customer.Name", Reads("Customer|Boss()|Name", policy: policy));

        var kept = SelectorExpressions.GetMemberReads(policy.Parse<Order>("Kept|Count()"))[0].Property;
        Assert.Equal((typeof(Order), "Kept", typeof(IEnumerable<Line>)), (kept.DeclaringType, kept.Name, kept.PropertyType));
    }

    [Fact]
    public void AnArgumentAFunctionIgnores_IsListedWithItsPath()
    {
        var policy = SelectorPolicy.All.WithFunctions(SelectorFunction.Define("Ignore", (decimal a, int b) => a));
        Assert.Equal("Total, Lines, Lines.Quantity", Reads("Total|Ignore(Lines|Sum(Quantity))", policy: policy));
    }

    [Fact]
    public void ACollectionAsTheRoot_AddsNothingToThePath()
    {
        Assert.Equal("Quantity", Reads(SelectorPolicy.All.Parse<IEnumerable<Line>>("$root|Sum(Quantity)")));
        Assert.Equal("Key", Reads(SelectorPolicy.All.Parse<IGrouping<int, Line>>("Key")));
    }

    [Fact]
    public void ASelectorConvertedFromTheNonGenericForm_ListsTheSame()
    {
        PropertySelector untyped = "Lines|Where(Product.Price > 5)|Sum(Quantity)";
        Assert.Equal("Lines, Lines.Product, Lines.Product.Price, Lines.Quantity", Reads(untyped.ToGeneric<Order>()));
    }

    [Fact]
    public void NoSelector_IsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => SelectorExpressions.GetMemberReads<Order>(null!));
    }

    [Fact]
    public void Listing_ChangesNothingAboutTheSelector()
    {
        var selector = SelectorPolicy.All.Parse<Order>("Lines|Any(Product.Price > $root.Budget)");
        var before = SelectorExpressions.CreateLambda(selector).ToString();
        Assert.Equal(Reads(selector), Reads(selector));
        Assert.Equal(before, SelectorExpressions.CreateLambda(selector).ToString());
    }

    [Fact]
    public void TheLongestNullableChain_IsListedQuickly()
    {
        var text = "Customer.Name" + string.Concat(Enumerable.Repeat("|Trim()", 30));
        var watch = Stopwatch.StartNew();
        Assert.Equal("Customer, Customer.Name", Reads(text));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"It took {watch.Elapsed}.");
    }
}
