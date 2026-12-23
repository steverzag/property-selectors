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
        public List<int> Numbers { get; set; } = [1, 3];
        public List<int?> MaybeNumbers { get; set; } = [null, 7];
        public double[] Ratios { get; set; } = [2.5, 10.5];
        public Status[] Statuses { get; set; } = [Status.Pending];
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
    [InlineData("Quantity|In(1, Tags)", "In: value 2 ('Tags') doesn't fit. '==' can't compare 'Quantity' (int) with its elements (string).")]
    [InlineData("Status|In(Tags)", "In: value 1 ('Tags') doesn't fit. '==' can't compare 'Status' (Status) with its elements (string).")]
    [InlineData("\"Shut\"|In(Statuses)", "In: value 1 ('Statuses') doesn't fit. 'Shut' is not a member of Status. Member names are case-sensitive.")]
    [InlineData("Quantity|In(Lines)", "In: value 1 ('Lines') doesn't fit. '==' can't compare 'Quantity' (int) with its elements (Line).")]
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

    // ---- collections (decision 174)

    private static readonly SelectorNames Lists = SelectorNames.Empty
        .AddValue("statuses", new[] { Status.Open, Status.Pending })
        .AddValue("names", new HashSet<string> { "Hoe", "Rake" })
        .AddValue("text", new[] { "Open", "Pending" })
        .AddValue("longs", new List<long> { 1, 3 })
        .AddValue("ints", new[] { 1, 3 })
        .AddValue("bigs", new[] { 9007199254740993 })
        .AddValue("doubles", new[] { double.NaN, 1e30, 10.5 })
        .AddValue("decimals", new[] { 1m, 10.5m })
        .AddValue("ids", new[] { Guid.Parse("11111111-1111-1111-1111-111111111111") })
        .AddValue("withNull", new string?[] { null, "x" })
        .AddValue("maybeInts", new int?[] { null, 1 })
        .AddValue("empty", Array.Empty<string>())
        .AddValue("missing", (string[]?)null)
        .Add("query", new[] { "Rake" }.AsQueryable().Where(n => n != "x").Expression)
        .Add<Order, IEnumerable<string>>("skus", o => o.Lines.Select(l => l.Sku));

    [Theory]
    [InlineData("City|In(Tags)", false)]
    [InlineData("\"b\"|In(Tags)", true)]
    [InlineData("In(\"b\", Tags)", true)]
    [InlineData("\"Pending\"|In(Statuses)", true)]
    [InlineData("Status|In(Statuses)", true)]
    [InlineData("Status|In(\"Closed\", Statuses)", true)]
    [InlineData("Quantity|In(1, Reserved + 1, Numbers)", true)]
    [InlineData("Quantity|In(Lines.Quantity)", true)]
    [InlineData("Quantity|In(Lines|Select(Quantity + 1))", false)]
    [InlineData("Quantity|In(Numbers|Where($ < 3))", false)]
    [InlineData("Views|In(Numbers)", false)]
    [InlineData("Tiny|In(Numbers)", false)]
    [InlineData("Price|In(Ratios)", true)]
    [InlineData("Score|In(Numbers, Ratios)", true)]
    [InlineData("3|In(Numbers)", true)]
    [InlineData("Lines|Any(Quantity|In($root.Numbers))", true)]
    [InlineData("Lines|All(Sku|In($root.Tags))", false)]
    [InlineData("Tags|Any($|In($root.Tags))", true)]
    public void ACollection_StandsForItsElements(string text, bool expected)
        => AssertBoth(text, expected);

    [Theory]
    [InlineData("Status|In(:statuses)", true)]
    [InlineData("Status|In(\"Closed\", :statuses)", true)]
    [InlineData("\"Closed\"|In(:statuses)", false)]
    [InlineData("Name|In(:names)", true)]
    [InlineData("Quantity|In(:longs)", true)]
    [InlineData("Views|In(:ints)", false)]
    [InlineData("Views|In(:bigs, 2.5)", true)]
    [InlineData("Price|In(:doubles)", true)]
    [InlineData("Score|In(:decimals)", false)]
    [InlineData("Id|In(:ids)", true)]
    [InlineData("Name|In(:query)", true)]
    [InlineData("Name|In(:skus)", false)]
    [InlineData("\"y\"|In(:skus)", true)]
    [InlineData("Name|In(:empty)", false)]
    [InlineData("!Name|In(:empty)", true)]
    [InlineData("Tags|Any($|In(:names))", false)]
    [InlineData("Lines|Any(Quantity|In(:longs))", true)]
    public void ANameCanCarryTheList(string text, bool expected)
    {
        var selector = Lists.Parse<Order>(text);
        Assert.Equal(typeof(bool), selector.Type);
        Assert.Equal(expected, Evaluate(selector, Sample));
        Assert.Equal(expected, Evaluate(((PropertySelector)text).ToGeneric<Order>(Lists), Sample));
    }

    [Fact]
    public void ANullValue_IsInACollectionThatHasANull_AndInNoOther()
    {
        foreach (var text in new[] { "Rating|In(:ints)", "Rating|In(:longs)", "ParentId|In(:ids)", "PreviousStatus|In(:statuses)", "Nickname|In(:names)", "Rating|In(Numbers)" })
            Assert.Equal(false, Evaluate(Lists.Parse<Order>(text), Sample));

        foreach (var text in new[] { "Nickname|In(:withNull)", "Rating|In(:maybeInts)", "Rating|In(MaybeNumbers)", "Discount|In(:maybeInts)", "Discount|In(MaybeNumbers)" })
            Assert.Equal(true, Evaluate(Lists.Parse<Order>(text), Sample));

        Assert.Equal(false, Evaluate(Lists.Parse<Order>("Quantity|In(:maybeInts)"), Sample));
        Assert.Equal(true, Evaluate(Lists.Parse<Order>("Rating|In(:ints)"), new Order { Rating = 3 }));
    }

    [Theory]
    [InlineData("Name|In(:missing)")]
    [InlineData("!Name|In(:missing)")]
    public void ANullCollection_Throws_AsInCSharp(string text)
    {
        var error = Assert.Throws<System.Reflection.TargetInvocationException>(() => Evaluate(Lists.Parse<Order>(text), Sample));
        Assert.IsType<ArgumentNullException>(error.InnerException);
    }

    [Fact]
    public void ANamedListOfText_IsNotReadAsEnumMembers()
        => Assert.Equal("In: value 1 (':text') doesn't fit. '==' can't compare 'Status' (Status) with its elements (string).",
            Assert.Throws<SelectorParseException>(() => Lists.Parse<Order>("Status|In(:text)")).Detail);

    [Theory]
    [InlineData("Quantity|In(:ints)", typeof(int[]))]
    [InlineData("Quantity|In(:longs)", typeof(List<long>))]
    [InlineData("Views|In(:ints)", typeof(long[]))]
    [InlineData("Rating|In(:ints)", typeof(int?[]))]
    [InlineData("ParentId|In(:ids)", typeof(Guid?[]))]
    public void ANamedList_IsOneParameter_InTheTypeTheyAreComparedIn(string text, Type list)
    {
        var call = Assert.IsAssignableFrom<MethodCallExpression>(Build(Lists.Parse<Order>(text)));
        Assert.Equal(nameof(Enumerable.Contains), call.Method.Name);
        var parameter = Assert.IsAssignableFrom<MemberExpression>(call.Arguments[0]);
        Assert.IsAssignableFrom<ConstantExpression>(parameter.Expression);
        Assert.Equal(list, parameter.Type);
    }

    [Theory]
    [InlineData("Price|In(:decimals)")]
    [InlineData("Discount|In(:decimals)")]
    public void UnderAPolicyThatInlinesDecimals_ANamedListsValuesAreConstants(string text)
    {
        var selector = SelectorPolicy.All.InlineValuesOf(typeof(decimal)).Parse<Order>(text, Lists);
        var list = Assert.IsAssignableFrom<NewArrayExpression>(Assert.IsAssignableFrom<MethodCallExpression>(Build(selector)).Arguments[0]);
        Assert.Equal([1m, 10.5m], list.Expressions.Select(e => Assert.IsAssignableFrom<ConstantExpression>(e).Value));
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
