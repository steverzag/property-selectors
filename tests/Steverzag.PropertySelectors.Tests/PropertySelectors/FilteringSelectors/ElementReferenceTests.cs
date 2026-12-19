using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;
using static Steverzag.PropertySelectors.Tests.MetaData.SelectorCompletionTests;

namespace Steverzag.PropertySelectors.Tests.FilteringSelectors;

/// <summary>
/// <c>$</c>, the element of the collection an element-scoped function reads (decision PS-160): where it parses, what it
/// builds, its errors, policies and completion.
/// </summary>
public class ElementReferenceTests
{
    private static PropertySelector Parse(string text, bool generic)
        => generic ? (PropertySelector<Product>)text : (PropertySelector)text;

    private static object? Evaluate(PropertySelector selector, Product product)
    {
        var parameter = Expression.Parameter(typeof(Product), "p");
        var body = SelectorExpressions.CreateMemberAccess(parameter, selector);
        return Expression.Lambda<Func<Product, object?>>(Expression.Convert(body, typeof(object)), parameter).Compile()(product);
    }

    private static Product Sample() => new()
    {
        Name = "Lamp",
        Reviews =
        [
            new() { Stars = 5, Customer = new() { Name = "Ann" } },
            new() { Stars = 2, Customer = new() { Name = "Bo" } },
        ],
    };

    [Theory]
    [InlineData("Reviews|Where($.Stars > 3)|Count()", 1)]
    [InlineData("Reviews|Count($.Customer.Name == \"Bo\")", 1)]
    [InlineData("Reviews|Sum($.Stars)", 7)]
    [InlineData("Reviews|OrderBy($.Stars)|First()|Stars", 2)]
    [InlineData("Reviews|Max($.Customer|Name)", "Bo")]
    [InlineData("Reviews|Sum(-$.Stars)", -7)]
    [InlineData("Reviews|Sum($.Stars|Greatest(3))", 8)]
    [InlineData("Reviews|Sum(Round($.Stars * 1.5))", 11.0)]
    public void InAnElementScopedArgument_DollarIsTheElement(string text, object expected)
    {
        Assert.Equal(expected, Evaluate(Parse(text, true), Sample()));
        Assert.Equal(expected, Evaluate(Parse(text, false), Sample()));
    }

    [Theory]
    [InlineData("Reviews|Sum(Stars)", "Reviews|Sum($.Stars)")]
    [InlineData("Reviews|Any(Customer.Name == \"Ann\")", "Reviews|Any($.Customer.Name == \"Ann\")")]
    public void DollarDot_IsTheSameAsTheBareName(string bare, string withDollar)
    {
        Assert.Equal(Evaluate(Parse(bare, true), Sample()), Evaluate(Parse(withDollar, true), Sample()));
        Assert.Equal(((PropertySelector<Product>)bare).Type, ((PropertySelector<Product>)withDollar).Type);
    }

    public static TheoryData<string, int, bool> OutsideAnElementScope
    {
        get
        {
            var data = new TheoryData<string, int, bool>();
            foreach (var generic in new[] { true, false })
            {
                data.Add("$", 0, generic);
                data.Add("$.Name", 0, generic);
                data.Add("$ == 1", 0, generic);
                data.Add("Price + $", 8, generic);
                data.Add("Greatest(Price, $.Price)", 16, generic);
                data.Add("Name|Concat($.Name)", 12, generic);
                data.Add("Reviews|First()|Stars|Greatest($)", 31, generic);
            }
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(OutsideAnElementScope))]
    public void OutsideAnElementScopedArgument_DollarIsRejected(string text, int position, bool generic)
    {
        var exception = Assert.Throws<SelectorParseException>(() => Parse(text, generic));

        Assert.StartsWith("'$' is the element of a collection, and works only inside the argument of a function that reads each element", exception.Detail);
        Assert.Equal("$", exception.Token);
        Assert.Equal(position, exception.Position);
        Assert.Equal(text, exception.Selector);
    }

    [Theory]
    [InlineData("$Stars", 12)]
    [InlineData("$5", 12)]
    [InlineData("$FN_ELM_FIRST", 12)]
    [InlineData("Stars$", 17)]
    [InlineData("$.5", 12)]
    public void OtherTextStartingWithDollar_StaysReserved(string argument, int position)
    {
        var text = $"Reviews|Sum({argument})";

        var exception = Assert.Throws<SelectorParseException>(() => (PropertySelector<Product>)text);

        Assert.Equal("'$' is reserved; write it inside a quoted string to use it as text.", exception.Detail);
        Assert.Equal(position, exception.Position);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DollarAfterAPipe_IsRejected(bool generic)
    {
        var exception = Assert.Throws<SelectorParseException>(() => Parse("Reviews|Sum(Stars|$)", generic));

        Assert.Equal("'$' can't follow '|': it would discard the value before it.", exception.Detail);
        Assert.Equal(18, exception.Position);
    }

    [Fact]
    public void AMissingMember_IsReportedAtItsPosition()
    {
        var generic = Assert.Throws<SelectorParseException>(() => (PropertySelector<Product>)"Reviews|Sum($.Nope)");
        Assert.Equal(14, generic.Position);
        Assert.Equal("Nope", generic.Token);

        PropertySelector nonGeneric = "Reviews|Sum($.Nope)";
        var built = Assert.Throws<SelectorParseException>(() => Evaluate(nonGeneric, Sample()));
        Assert.Equal("Nope", built.Token);
        Assert.Equal(14, built.Position);
    }

    [Fact]
    public void InNestedFunctions_DollarIsTheInnermostElement()
    {
        PropertySelector<Buyer> selector = "Orders|Any($.Lines|Any($.Quantity > 5))";

        Assert.Equal(typeof(bool), selector.Type);
    }

    public class Buyer
    {
        public List<Order> Orders { get; set; } = [];
    }

    public class Order
    {
        public List<Line> Lines { get; set; } = [];
    }

    public class Line
    {
        public int Quantity { get; set; }
    }

    [Fact]
    public void APolicy_HidesAMemberBehindDollar_AsABareOne()
    {
        var policy = SelectorPolicy.All.Hide<Customer>(c => c.PasswordHash);

        var bare = Assert.Throws<SelectorParseException>(() => policy.Parse<Product>("Reviews|Any(Customer.PasswordHash == \"x\")"));
        var dollar = Assert.Throws<SelectorParseException>(() => policy.Parse<Product>("Reviews|Any($.Customer.PasswordHash == \"x\")"));

        Assert.Equal(bare.Detail, dollar.Detail);
        Assert.Equal("PasswordHash", dollar.Token);
    }

    [Fact]
    public void Completion_OffersDollar_AtTheStartOfAnElementScopedArgument()
    {
        var next = SelectorPolicy.All.Complete<Product>("Reviews|Where(");

        Assert.Equal(typeof(Review), next.ElementReferenceType);
        Assert.Equal(typeof(Review), next.Argument!.ScopeType);
    }

    [Theory]
    [InlineData("Reviews|Where(Stars > 1 && ")]
    [InlineData("Reviews|Sum(")]
    [InlineData("Reviews|OrderBy(")]
    [InlineData("Reviews|Sum(Round(")]
    public void Completion_OffersDollar_AtEveryOperandStartInside(string text)
    {
        Assert.Equal(typeof(Review), SelectorPolicy.All.Complete<Product>(text).ElementReferenceType);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Name|Concat(")]
    [InlineData("Price + ")]
    [InlineData("Reviews|Where(Customer|")]
    [InlineData("Reviews|Where(Customer.")]
    public void Completion_DoesNotOfferDollar_Elsewhere(string text)
    {
        Assert.Null(SelectorPolicy.All.Complete<Product>(text).ElementReferenceType);
    }

    [Fact]
    public void Completion_AfterDollarDot_OffersTheElementsMembers()
    {
        var next = SelectorPolicy.All.Complete<Product>("Reviews|Where($.");

        Assert.Equal(SelectorSeparator.Dot, next.Separator);
        Assert.Equal("$", next.Prefix);
        Assert.Equal(typeof(Review), next.ChainType);
        Assert.Equal(["Stars", "CreatedAt", "Customer", "True"], next.Members.Select(m => m.Name));
    }

    [Fact]
    public void Completion_AfterDollarDot_FollowsThePolicy()
    {
        var policy = SelectorPolicy.All.Hide<Customer>(c => c.PasswordHash);

        var next = policy.Complete<Product>("Reviews|Where($.Customer.");

        Assert.Equal(["Name"], next.Members.Select(m => m.Name));
    }

    [Fact]
    public void Completion_AfterDollar_OffersOperatorsForTheElement()
    {
        var next = SelectorPolicy.All.Complete<Product>("Reviews|Where($.Stars ");

        Assert.Contains(next.Operators, o => o.Text == ">");
    }

    [Fact]
    public void Completion_InANestedArgument_UsesTheInnermostElement()
    {
        var next = SelectorPolicy.All.Complete<Buyer>("Orders|Any($.Lines|Any($.");

        Assert.Equal(typeof(Line), next.ChainType);
        Assert.Equal(["Quantity"], next.Members.Select(m => m.Name));
        Assert.Equal(typeof(Line), SelectorPolicy.All.Complete<Buyer>("Orders|Any($.Lines|Any(").ElementReferenceType);
    }

    [Fact]
    public void Completion_AfterADollarPipe_OffersTheElementsFunctions()
    {
        var next = SelectorPolicy.All.Complete<Product>("Reviews|Where($.Customer|");

        Assert.Equal(SelectorSeparator.Pipe, next.Separator);
        Assert.Equal(typeof(Customer), next.ChainType);
        Assert.Contains("Name", next.Members.Select(m => m.Name));
    }
}
