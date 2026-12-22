using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;

namespace Steverzag.PropertySelectors.Tests.ConditionalSelectors;

/// <summary>Decision 167: <c>In()</c> is <c>==</c> against each value of a list, joined with <c>||</c>.</summary>
public class InTests
{
    public enum Status { Open, Pending, Closed }

    [Flags]
    public enum Feature { None = 0, Gift = 1, Express = 2 }

    public class Customer
    {
        public string Name { get; set; } = "Ann";
        public Status Status { get; set; } = Status.Open;
    }

    public class Line
    {
        public string Sku { get; set; } = "";
        public int Quantity { get; set; }
    }

    public class Order
    {
        public int Quantity { get; set; } = 3;
        public int Reserved { get; set; } = 3;
        public byte Tiny { get; set; } = 2;
        public uint Unsigned { get; set; } = 4;
        public long Views { get; set; } = 9007199254740993;
        public decimal Price { get; set; } = 10.5m;
        public decimal? Discount { get; set; }
        public double Score { get; set; } = 2.5;
        public double Ratio { get; set; } = double.NaN;
        public int? Rating { get; set; }
        public int? OtherRating { get; set; }
        public string Name { get; set; } = "Rake";
        public string City { get; set; } = "Lima";
        public string BillingCity { get; set; } = "Lima";
        public string? Nickname { get; set; }
        public bool IsActive { get; set; } = true;
        public bool? IsGift { get; set; }
        public DateOnly Day { get; set; } = new(2026, 1, 10);
        public Guid Id { get; set; } = Guid.Parse("11111111-1111-1111-1111-111111111111");
        public Guid? ParentId { get; set; }
        public Status Status { get; set; } = Status.Pending;
        public Status? PreviousStatus { get; set; }
        public Feature Features { get; set; } = Feature.Gift | Feature.Express;
        public Customer? Customer { get; set; }
        public List<string> Tags { get; set; } = ["a", "b"];
        public List<Line> Lines { get; set; } = [new() { Sku = "x", Quantity = 1 }, new() { Sku = "y", Quantity = 3 }];
    }

    private static readonly Order Sample = new();

    private static IEnumerable<PropertySelector> BothForms(string text)
    {
        yield return (PropertySelector<Order>)text;
        yield return (PropertySelector)text;
    }

    private static Expression Build(PropertySelector selector)
        => SelectorExpressions.CreateMemberAccess(Expression.Parameter(typeof(Order), "x"), selector);

    private static object? Evaluate(PropertySelector selector, Order order)
    {
        var parameter = Expression.Parameter(typeof(Order), "x");
        return Expression.Lambda(SelectorExpressions.CreateMemberAccess(parameter, selector), parameter).Compile().DynamicInvoke(order);
    }

    private static void AssertBoth(string text, object expected, Order? order = null)
    {
        foreach (var selector in BothForms(text))
            Assert.Equal(expected, Evaluate(selector, order ?? Sample));
    }

    [Theory]
    [InlineData("Status|In(\"Open\", \"Pending\")", true)]
    [InlineData("Status|In(\"Open\", \"Closed\")", false)]
    [InlineData("In(Status, \"Pending\")", true)]
    [InlineData("Features|In(\"Gift\", \"Gift, Express\")", true)]
    [InlineData("Name|In(\"Hoe\", \"Rake\")", true)]
    [InlineData("Name|In(\"rake\")", false)]
    [InlineData("Name|ToUpper()|In(\"RAKE\")", true)]
    [InlineData("Quantity|In(1, 2, 3)", true)]
    [InlineData("Quantity|In(1, 2)", false)]
    [InlineData("Quantity|In(-3, 3L)", true)]
    [InlineData("Quantity|In(2.5, 3)", true)]
    [InlineData("Tiny|In(1, 2)", true)]
    [InlineData("Unsigned|In(4)", true)]
    [InlineData("Unsigned|In(-1)", false)]
    [InlineData("Price|In(1, 10.5)", true)]
    [InlineData("Score|In(2.5)", true)]
    [InlineData("IsActive|In(true)", true)]
    [InlineData("Day|In(DateOnly(\"2026-01-09\"), DateOnly(\"2026-01-10\"))", true)]
    [InlineData("Id|In(\"22222222-2222-2222-2222-222222222222\", \"{11111111-1111-1111-1111-111111111111}\")", true)]
    [InlineData("Lines|Count()|In(2, 4)", true)]
    public void AValue_IsInTheListOfLiterals(string text, bool expected)
        => AssertBoth(text, expected);

    [Theory]
    [InlineData("City|In(\"Quito\", BillingCity)", true)]
    [InlineData("City|In(BillingCity)", true)]
    [InlineData("City|In(Name, Nickname)", false)]
    [InlineData("Quantity|In(1, Reserved + 1, Lines|Count() + 1)", true)]
    [InlineData("Status|In(\"Open\", If(IsActive, Status))", true)]
    [InlineData("3|In(Quantity, Rating)", true)]
    [InlineData("10.5|In(Price)", true)]
    [InlineData("In(10.5, Price, 1)", true)]
    [InlineData("\"Pending\"|In(Status, PreviousStatus)", true)]
    [InlineData("\"11111111-1111-1111-1111-111111111111\"|In(ParentId, Id)", true)]
    [InlineData("3|In(1, 3)", true)]
    public void AnyValueThatEqualsTakes_CanBeInTheList(string text, bool expected)
        => AssertBoth(text, expected);

    [Theory]
    [InlineData("Quantity|In(1, 3, 2.5)", "Quantity == 1 || Quantity == 3 || Quantity == 2.5")]
    [InlineData("Views|In(9007199254740992, 2.5)", "Views == 9007199254740992 || Views == 2.5")]
    [InlineData("Ratio|In(Ratio)", "Ratio == Ratio")]
    [InlineData("Rating|In(OtherRating)", "Rating == OtherRating")]
    [InlineData("Price|In(Score, 10.5)", "Price == Score || Price == 10.5")]
    public void ItGivesWhatEqualsGives(string text, string spelledOut)
    {
        foreach (var (selector, expected) in BothForms(text).Zip(BothForms(spelledOut)))
            Assert.Equal(Evaluate(expected, Sample), Evaluate(selector, Sample));
    }

    [Fact]
    public void ANullValue_IsNotInAListOfLiterals_AndTheResultIsBool()
    {
        foreach (var text in new[] { "Rating|In(1, 2)", "Nickname|In(\"a\")", "PreviousStatus|In(\"Open\")", "ParentId|In(\"11111111-1111-1111-1111-111111111111\")",
            "IsGift|In(true, false)", "Discount|In(1.5)", "Customer.Name|In(\"Ann\")", "Customer.Status|In(\"Open\")" })
        {
            AssertBoth(text, false);
            AssertBoth($"!{text}", true);
            Assert.Equal(typeof(bool), ((PropertySelector<Order>)text).Type);
        }

        AssertBoth("Rating|In(1, 2)", true, new Order { Rating = 2 });
        AssertBoth("Customer.Status|In(\"Open\") && IsActive", true, new Order { Customer = new() });
    }

    [Fact]
    public void AnUnsignedValue_IsComparedWithANegativeLiteralAsALong()
        => AssertBoth("Unsigned|In(-1)", false, new Order { Unsigned = uint.MaxValue });

    [Fact]
    public void InsideAnElementArgument_ItReadsTheElement()
    {
        AssertBoth("Lines|Where(Sku|In(\"y\", \"z\"))|Sum(Quantity)", 3);
        AssertBoth("Tags|Any($|In(\"b\", \"c\"))", true);
        AssertBoth("Lines|Any(Quantity|In($root.Reserved))", true);
        AssertBoth("If(Status|In(\"Open\", \"Pending\"), \"Active\", \"Done\")", "Active");
    }

    [Theory]
    [InlineData("Status|In(\"Open\", \"Shut\")", "In: value 2 ('\"Shut\"') doesn't fit. 'Shut' is not a member of Status. Member names are case-sensitive.")]
    [InlineData("Id|In(\"abc\")", "In: value 1 ('\"abc\"') doesn't fit. 'abc' is not a valid Guid.")]
    [InlineData("Name|In(\"a\", 1)", "In: value 2 ('1') doesn't fit. '==' can't compare 'Name' (string) with '1' (int).")]
    [InlineData("Name|In(Tags)", "In: value 1 ('Tags') is a collection, and each value must be a single one. To look inside a collection, write 'Tags|Any($ == …)'.")]
    [InlineData("Tags|In(\"a\")", "In: the piped value 'Tags' must be a single value, not a List<string>: 'Tags|In(\"a\")'.")]
    public void AValueThatDoesntFit_IsRejected(string text, string detail)
    {
        Assert.Equal(detail, Assert.Throws<SelectorParseException>(() => (PropertySelector<Order>)text).Detail);
        Assert.Equal(detail, Assert.Throws<SelectorParseException>(() => Build((PropertySelector)text)).Detail);
    }

    [Theory]
    [InlineData("Status|In()")]
    [InlineData("In(Status)")]
    [InlineData("In()")]
    [InlineData("Price|In(1e30)")]
    [InlineData("Rating|In(null)")]
    public void WhatHasNoMeaning_IsRejected(string text)
    {
        Assert.Throws<SelectorParseException>(() => (PropertySelector<Order>)text);
        Assert.Throws<SelectorParseException>(() => Build((PropertySelector)text));
    }

    [Fact]
    public void Literals_AreOneParameter_WhateverTheirCount()
    {
        foreach (var one in BothForms("Status|In(\"Open\")"))
        foreach (var three in BothForms("Status|In(\"Open\", \"Pending\", \"Closed\")"))
        {
            Assert.Equal(Build(one).ToString(), Build(three).ToString());
            var call = Assert.IsAssignableFrom<MethodCallExpression>(Build(three));
            Assert.Equal(typeof(Status[]), Assert.IsAssignableFrom<MemberExpression>(call.Arguments[0]).Type);
        }
    }

    [Fact]
    public void UnderAPolicyThatInlinesDecimals_TheirValuesAreConstants()
    {
        var policy = SelectorPolicy.All.InlineValuesOf(typeof(decimal));
        foreach (var name in new[] { "Price", "Discount" })
        {
            var call = Assert.IsAssignableFrom<MethodCallExpression>(Build(policy.Parse<Order>($"{name}|In(1, 10.504)")));
            var list = Assert.IsAssignableFrom<NewArrayExpression>(call.Arguments[0]);
            Assert.Equal([1m, 10.504m], list.Expressions.Select(e => Assert.IsAssignableFrom<ConstantExpression>(e).Value));
        }
    }

    [Fact]
    public void ItWorksWithNamesAndAPolicysFunctions()
    {
        var names = SelectorNames.Empty.AddValue("n", 3).AddValue("s", "Rake");
        Assert.Equal(true, Evaluate(names.Parse<Order>("Quantity|In(1, :n)"), Sample));
        Assert.Equal(true, Evaluate(names.Parse<Order>(":s|In(\"Hoe\", Name)"), Sample));

        var policy = SelectorPolicy.All.WithFunctions(SelectorFunction.Define("Twice", (int value) => value * 2));
        Assert.Equal(true, Evaluate(policy.Parse<Order>("Quantity|Twice()|In(5, 6)"), Sample));
        Assert.Equal(true, Evaluate(policy.Parse<Order>("6|In(Quantity|Twice())"), Sample));
    }

    [Theory]
    [InlineData("Status|In(\"Open\",\"Pending\")", "Status|In(\"Open\", \"Pending\")")]
    [InlineData("In(Price,1.5)", "In(Price, 1.5)")]
    public void ToString_IsCanonical(string text, string expected)
    {
        foreach (var selector in BothForms(text))
            Assert.Equal(expected, selector.ToString());
    }

    [Fact]
    public void ItIsInTheCatalog()
    {
        Assert.Equal(FunctionCategory.Conditional, FunctionCatalog.Find("In")!.Category);
        Assert.Contains(FunctionCatalog.After(typeof(Status)), f => f.Function.Name == "In");
        Assert.DoesNotContain(FunctionCatalog.After(typeof(List<int>)), f => f.Function.Name == "In");
    }
}
