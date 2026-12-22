using System.Linq.Expressions;

namespace Steverzag.PropertySelectors.Tests.FilteringSelectors;

/// <summary><c>$root</c>, the object the whole selector starts from (decision 165).</summary>
public class RootReferenceTests
{
    public class Line
    {
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }

    public class Order
    {
        public int Total { get; set; }
        public int Size { get; set; }
        public string? Note { get; set; }
        public DateTime Created { get; set; }
        public Customer? Buyer { get; set; }
        public List<Line> Lines { get; set; } = [];
        public List<int> Numbers { get; set; } = [];
    }

    public class Customer
    {
        public string Name { get; set; } = "Ann";
        public int Limit { get; set; }
        public int Size { get; set; }
        public List<Order> Orders { get; set; } = [];
    }

    private static Order SampleOrder() => new()
    {
        Total = 5,
        Size = 2,
        Buyer = new() { Limit = 8 },
        Lines = [new() { Quantity = 2, Price = 1m }, new() { Quantity = 6, Price = 2m }, new() { Quantity = 9, Price = 6m }],
        Numbers = [1, 5, 7],
    };

    private static Customer SampleCustomer() => new() { Limit = 7, Size = 1, Orders = [SampleOrder(), new() { Total = 1, Size = 3, Lines = [new() { Quantity = 3 }] }] };

    private static object? Evaluate<T>(PropertySelector selector, T row)
    {
        var parameter = Expression.Parameter(typeof(T), "r");
        var body = SelectorExpressions.CreateMemberAccess(parameter, selector);
        return Expression.Lambda<Func<T, object?>>(Expression.Convert(body, typeof(object)), parameter).Compile()(row);
    }

    private static void Check<T>(string text, Type type, object? expected, T row)
    {
        PropertySelector<T> generic = text;
        PropertySelector nonGeneric = text;

        Assert.Equal(type, generic.Type);
        Assert.Equal(expected, Evaluate(generic, row));
        Assert.Equal(expected, Evaluate(nonGeneric, row));
        Assert.Equal(text, generic.ToString());
        Assert.Equal(text, nonGeneric.ToString());
        Assert.Equal(expected, Evaluate(nonGeneric.ToGeneric<T>(), row));
    }

    [Theory]
    [InlineData("Lines|Any(Quantity > $root.Total)", typeof(bool), true)]
    [InlineData("Lines|Count(Quantity > $root.Total)", typeof(int), 2)]
    [InlineData("Lines|Count($.Quantity > $root.Total)", typeof(int), 2)]
    [InlineData("Lines|Count(Price > $root.Lines|Average(Price))", typeof(int), 1)]
    [InlineData("Lines|Sum(Quantity - $root.Total)", typeof(int), 2)]
    [InlineData("Lines|Where(Quantity > $root.Total)|Sum(Quantity)", typeof(int), 15)]
    [InlineData("Lines|Sum(Quantity)|Greatest($root.Total)", typeof(int), 17)]
    [InlineData("Numbers|Any($ == $root.Total)", typeof(bool), true)]
    [InlineData("Lines|OrderByDescending(Quantity * $root.Size)|First()|Quantity", typeof(int?), 9)]
    [InlineData("Lines|Take($root.Size)|Count()", typeof(int), 2)]
    [InlineData("Lines|Count($root|Lines|Count() > Quantity)", typeof(int), 1)]
    [InlineData("Lines|Count(Quantity > $root.Buyer.Limit)", typeof(int), 1)]
    public void InsideAnElementArgument_ItIsTheRow(string text, Type type, object expected) => Check(text, type, expected, SampleOrder());

    [Theory]
    [InlineData("Orders|Any(Lines|Any(Quantity > $root.Limit))", typeof(bool), true)]
    [InlineData("Orders|Count(Lines|Any(Quantity > $root.Limit))", typeof(int), 1)]
    [InlineData("Orders|Sum(Lines|Take($root.Size)|Count())", typeof(int), 2)]
    [InlineData("Orders|Sum(Lines|Take(Size)|Count())", typeof(int), 3)]
    [InlineData("Orders|Any($root.Orders|Any(Total > $root.Limit))", typeof(bool), false)]
    public void HoweverDeep_ItIsTheOutermost(string text, Type type, object expected) => Check(text, type, expected, SampleCustomer());

    // The piped value comes from the row, and a bare name in the next function's arguments is still the element's.
    [Theory]
    [InlineData("Lines|Sum($root.Total|Greatest(Quantity))", 5 + 6 + 9)]
    [InlineData("Lines|Sum(($root.Total + 1)|Greatest(Quantity))", 6 + 6 + 9)]
    [InlineData("Lines|Sum(($root.Total + Quantity)|Greatest(Quantity))", 7 + 11 + 14)]
    [InlineData("Lines|Sum(Greatest($root.Total, Quantity))", 5 + 6 + 9)]
    [InlineData("Lines|Sum($root.Lines|Count()|Greatest(Quantity))", 3 + 6 + 9)]
    [InlineData("Lines|Sum($root.Lines|Take(Quantity)|Count())", 2 + 3 + 3)]
    public void AfterRoot_ArgumentsStillReadTheElement(string text, int expected) => Check(text, typeof(int), expected, SampleOrder());

    [Fact]
    public void AfterRoot_CoalesceAndStringArguments_StillReadTheElement()
    {
        var customer = new Customer { Name = "Ann", Orders = [new() { Note = "A" }, new() { Note = "B" }] };

        Check("Orders|Count($root.Name|StartsWith(Note))", typeof(int), 1, customer);
        Check("Lines|Sum($root.Buyer.Limit|Coalesce(Quantity))", typeof(int), 17, new Order { Lines = SampleOrder().Lines });
    }

    [Theory]
    [InlineData("$root.Total", typeof(int), 5)]
    [InlineData("$root.Total + 1", typeof(int), 6)]
    [InlineData("-$root.Total", typeof(int), -5)]
    [InlineData("$root.Lines|Count()", typeof(int), 3)]
    [InlineData("$root|Total", typeof(int), 5)]
    [InlineData("$root.Buyer.Limit", typeof(int?), 8)]
    [InlineData("Total|Greatest($root.Size)", typeof(int), 5)]
    [InlineData("$root.Total > 4 && $root.Size == 2", typeof(bool), true)]
    [InlineData("If($root.Total > 4, 1, 0)", typeof(int), 1)]
    public void AtTheTopLevel_ItIsTheRowItself(string text, Type type, object expected) => Check(text, type, expected, SampleOrder());

    [Fact]
    public void AnOptionalNavigation_StillGivesNull()
    {
        var order = new Order { Total = 1, Lines = [new() { Quantity = 1 }] };

        Check<Order>("$root.Buyer.Limit", typeof(int?), null, order);
        Check("Lines|Any($root.Buyer.Limit == null)", typeof(bool), true, order);
    }

    [Theory]
    [InlineData("Lines|$root.Total", "'$root' can't follow '|': it would discard the value before it.", 6)]
    [InlineData("$root.", "'$' is reserved; write it inside a quoted string to use it as text.", 0)]
    [InlineData("$rooty.Total", "'$' is reserved; write it inside a quoted string to use it as text.", 0)]
    [InlineData("$Root.Total", "'$' is reserved; write it inside a quoted string to use it as text.", 0)]
    [InlineData("$root(1)", "'$' is reserved; write it inside a quoted string to use it as text.", 0)]
    public void AWrongUse_IsRejected_InBothForms(string text, string detail, int position)
    {
        foreach (var parse in new Action[] { () => _ = (PropertySelector<Order>)text, () => _ = (PropertySelector)text })
        {
            var exception = Assert.Throws<SelectorParseException>(parse);
            Assert.Equal(detail, exception.Detail);
            Assert.Equal(position, exception.Position);
        }
    }

    [Theory]
    [InlineData("Lines|Any(Quantity > $root.Missing)")]
    [InlineData("Lines|Any(Quantity > $root.Quantity)")]
    public void AnUnknownMember_NamesTheRootType_AndItsPlace(string text)
    {
        PropertySelector nonGeneric = text;
        var parsed = Assert.Throws<SelectorParseException>(() => (PropertySelector<Order>)text);
        var built = Assert.Throws<SelectorParseException>(() => Evaluate(nonGeneric, SampleOrder()));

        foreach (var exception in new[] { parsed, built })
        {
            Assert.Contains("was not found on type 'Order'", exception.Detail);
            Assert.Equal(text.IndexOf("$root.") + "$root.".Length, exception.Position);
        }
    }

    [Fact]
    public void APolicy_HidesAMemberReadThroughRoot()
    {
        var policy = SelectorPolicy.All.Hide<Order>(o => o.Total);

        Assert.Throws<SelectorParseException>(() => policy.Parse<Order>("$root.Total"));
        Assert.Throws<SelectorParseException>(() => policy.Parse<Order>("Lines|Any(Quantity > $root.Total)"));
        Assert.Throws<SelectorParseException>(() => policy.Parse<Order>("Lines|Any(Quantity > $root|Total)"));
        Assert.DoesNotContain("Total", policy.Complete<Order>("Lines|Any(Quantity > $root.").Members.Select(m => m.Name));
    }

    [Fact]
    public void APolicyRule_SeesTheMemberBeforeAPipe()
    {
        var policy = SelectorPolicy.All.Except(m => m.Property.Name == nameof(DateTime.Year) && m.Source?.Name == nameof(Order.Created));

        foreach (var text in new[] { "Created|Year", "$root.Created|Year", "$root.Created.Year", "Lines|Any(Quantity > $root.Created|Year)" })
            Assert.Throws<SelectorParseException>(() => policy.Parse<Order>(text));
    }

    [Fact]
    public void Completion_OffersTheRoot()
    {
        var inside = SelectorPolicy.All.Complete<Order>("Lines|Any(Quantity > ");
        Assert.Equal(typeof(Order), inside.RootReferenceType);
        Assert.Equal(typeof(Line), inside.ElementReferenceType);

        var members = SelectorPolicy.All.Complete<Order>("Lines|Any(Quantity > $root.");
        Assert.Contains("Total", members.Members.Select(m => m.Name));
        Assert.DoesNotContain("Quantity", members.Members.Select(m => m.Name));
        Assert.Null(members.RootReferenceType);

        Assert.Equal(typeof(Customer), SelectorPolicy.All.Complete<Customer>("Orders|Any(Lines|Any(").RootReferenceType);
        Assert.Contains("Limit", SelectorPolicy.All.Complete(typeof(Customer), "Orders|Any(Lines|Any($root.").Members.Select(m => m.Name));
        Assert.Contains("Average", SelectorPolicy.All.Complete<Order>("Lines|Any($root.Lines|").Functions.Select(f => f.Function.Name));
        Assert.Equal(typeof(Order), SelectorPolicy.All.Complete<Order>("").RootReferenceType);
    }

    [Fact]
    public void AFailedParseOrBuild_LeavesNoRootBehind()
    {
        Assert.Throws<SelectorParseException>(() => (PropertySelector<Customer>)"Orders|Any($root.Nope)");
        PropertySelector nonGeneric = "Orders|Any($root.Nope > 1)";
        Assert.Throws<SelectorParseException>(() => Evaluate(nonGeneric, SampleCustomer()));

        Check("$root.Total", typeof(int), 5, SampleOrder());
    }

    [Fact]
    public void ThePathCountsTowardsTheDepthLimit()
    {
        var path = "$root" + string.Concat(Enumerable.Repeat(".Next", 200));

        Assert.Throws<SelectorParseException>(() => (PropertySelector)path);
    }
}
