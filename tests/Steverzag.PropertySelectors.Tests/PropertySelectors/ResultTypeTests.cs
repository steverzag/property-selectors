using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.Tests;

/// <summary><c>Parse&lt;T, TResult&gt;</c> and <c>TryParse&lt;T, TResult&gt;</c> check the type a selector gives (decision 175).</summary>
public class ResultTypeTests
{
    public class Line
    {
        public int Quantity { get; set; }
    }

    public class Order
    {
        public int Quantity { get; set; } = 3;
        public decimal Total { get; set; } = 150;
        public string Name { get; set; } = "Ann";
        public bool Paid { get; set; }
        public bool? Flagged { get; set; }
        public int? Rating { get; set; }
        public List<Line> Lines { get; set; } = [];
    }

    private interface IExtras;

    private static readonly SelectorPolicy Policy = SelectorPolicy.All.Hide<Order>(o => o.Name);

    private static void Gives<TResult>(string text)
    {
        var selector = SelectorPolicy.All.Parse<Order, TResult>(text);
        Assert.Equal(SelectorPolicy.All.Parse<Order>(text).ToString(), selector.ToString());
        Assert.NotNull(SelectorExpressions.CreateLambda<Order, TResult>(selector).Compile());

        Assert.True(SelectorPolicy.All.TryParse<Order, TResult>(text, out var tried, out var error));
        Assert.Null(error);
        Assert.Equal(selector.ToString(), tried.ToString());
    }

    private static void Refuses<TResult>(string text, string detail)
    {
        var exception = Assert.Throws<SelectorParseException>(() => SelectorPolicy.All.Parse<Order, TResult>(text));
        Assert.Equal((SelectorErrorCode.ResultType, detail, text), (exception.Code, exception.Detail, exception.Selector));
        Assert.Null(exception.Position);

        Assert.False(SelectorPolicy.All.TryParse<Order, TResult>(text, out var selector, out var error));
        Assert.Null(selector);
        Assert.Equal((exception.Code, exception.Message), (error.Code, error.ToString()));

        // What it refuses, CreateLambda refuses.
        Assert.Throws<ArgumentException>(() => SelectorExpressions.CreateLambda<Order, TResult>(SelectorPolicy.All.Parse<Order>(text)));
    }

    [Fact]
    public void WhatCreateLambdaTakes_IsTaken()
    {
        Gives<bool>("Total > 100");
        Gives<bool>("Paid");
        Gives<bool?>("Paid");
        Gives<bool?>("Flagged");
        Gives<string>("Name|ToUpper()");
        Gives<object>("Name");
        Gives<decimal>("If(Total > 100, 0, 9.99m)");
        Gives<decimal>("Quantity * 2m");
        Gives<decimal>("Quantity|ToDecimal()");
        Gives<int?>("Lines|Max(Quantity)");
        Gives<List<Line>>("Lines");
        Gives<IEnumerable<Line>>("Lines");
        Gives<IEnumerable<int>>("Lines.Quantity");
        Gives<Order>("$root");
    }

    [Fact]
    public void AnotherType_IsRefused()
    {
        Refuses<bool>("Name", "The selector must give bool, and 'Name' gives string.");
        Refuses<decimal>("Quantity * 2", "The selector must give decimal, and 'Quantity * 2' gives int.");
        Refuses<long>("Quantity", "The selector must give long, and 'Quantity' gives int.");
        Refuses<int>("Rating", "The selector must give int, and 'Rating' gives int?.");
        Refuses<object>("Quantity", "The selector must give object, and 'Quantity' gives int.");
        Refuses<List<int>>("Lines.Quantity", "The selector must give List<int>, and 'Lines.Quantity' gives IEnumerable<int>.");
    }

    [Fact]
    public void ANullableBool_GetsTheHintConditionsGive()
    {
        Refuses<bool>("Flagged", "The selector must give bool, and 'Flagged' is bool?. Write 'Flagged == true' (null counts as false) or 'Flagged != false' (null counts as true).");
        Gives<bool>("Flagged == true");
        Gives<bool>("Flagged != false");
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void TheEmptyText_IsAnError(string? text)
    {
        var exception = Assert.Throws<SelectorParseException>(() => SelectorPolicy.All.Parse<Order, Order>(text!));
        Assert.Equal((SelectorErrorCode.Syntax, "The selector is empty."), (exception.Code, exception.Detail));
        Assert.False(SelectorPolicy.All.TryParse<Order, Order>(text, out _, out var error));
        Assert.Equal(SelectorErrorCode.Syntax, error.Code);
    }

    [Fact]
    public void AnInvalidSelector_KeepsItsOwnError_AndThePolicyApplies()
    {
        Assert.False(Policy.TryParse<Order, bool>("Totl > 100", out _, out var error));
        Assert.Equal(SelectorErrorCode.UnknownProperty, error.Code);

        // Not "gives string", which would tell a client that the hidden member exists.
        Assert.False(Policy.TryParse<Order, bool>("Name", out _, out error));
        Assert.Equal(SelectorErrorCode.UnknownProperty, error.Code);
    }

    [Fact]
    public void NamesAndFunctionSets_AreTaken()
    {
        var names = SelectorNames.Empty.AddValue("limit", 100m);
        Assert.NotNull(names.Parse<Order, bool>("Total > :limit"));
        Assert.Equal(SelectorErrorCode.ResultType, Assert.Throws<SelectorParseException>(() => names.Parse<Order, bool>(":limit")).Code);
        Assert.NotNull(Policy.Parse<Order, decimal>(":limit", names));
        Assert.True(Policy.TryParse<Order, decimal>(":limit", names, out _, out _));

        var set = SelectorRegistry.Set<IExtras>();
        Assert.NotNull(Policy.Parse<Order, bool>("Total > :limit", names, set));
        Assert.False(Policy.TryParse<Order, int>("Total", names, out _, out var error, set));
        Assert.Equal(SelectorErrorCode.ResultType, error.Code);

        Assert.Throws<ArgumentNullException>(() => Policy.Parse<Order, bool>("Paid", null!));
        Assert.Throws<ArgumentNullException>(() => Policy.TryParse<Order, bool>("Paid", null!, out _, out _));
    }

    [Fact]
    public void APolicysFunction_IsCheckedByWhatItGives()
    {
        var policy = SelectorPolicy.All.WithFunctions(SelectorFunction.Define("Twice", (int value) => value * 2));
        Assert.NotNull(policy.Parse<Order, int>("Quantity|Twice()"));
        Assert.Equal(SelectorErrorCode.ResultType, Assert.Throws<SelectorParseException>(() => policy.Parse<Order, bool>("Quantity|Twice()")).Code);
    }
}
