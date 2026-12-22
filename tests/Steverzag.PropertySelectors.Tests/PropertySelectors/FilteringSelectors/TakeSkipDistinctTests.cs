using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;

namespace Steverzag.PropertySelectors.Tests.FilteringSelectors;

/// <summary><c>Take(n)</c>, <c>Skip(n)</c>, <c>Distinct()</c> (decision 163) and <c>DistinctBy(key)</c> (164) on collections.</summary>
public class TakeSkipDistinctTests
{
    public class Review
    {
        public int Stars { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? Country { get; set; }
    }

    public class Product
    {
        public string Name { get; set; } = "Lamp";
        public int Size { get; set; } = 2;
        public short Small { get; set; } = 1;
        public long Big { get; set; } = 1;
        public int? Limit { get; set; }
        public List<Review> Reviews { get; set; } = [];
        public int[] Numbers { get; set; } = [];
        public List<int?> Optional { get; set; } = [];
    }

    private static Product Sample() => new()
    {
        Reviews =
        [
            new() { Stars = 1, CreatedAt = new(2026, 1, 1), Country = "ES" },
            new() { Stars = 5, CreatedAt = new(2026, 4, 1), Country = "US" },
            new() { Stars = 4, CreatedAt = new(2026, 3, 1), Country = null },
            new() { Stars = 3, CreatedAt = new(2026, 2, 1), Country = "ES" },
        ],
        Numbers = [3, 8, 3, 12, 8],
        Optional = [1, null, 1, 2, null],
    };

    private static object? Evaluate(PropertySelector selector, Product product)
    {
        var parameter = Expression.Parameter(typeof(Product), "p");
        var body = SelectorExpressions.CreateMemberAccess(parameter, selector);
        return Expression.Lambda<Func<Product, object?>>(Expression.Convert(body, typeof(object)), parameter).Compile()(product);
    }

    public static TheoryData<string, Type, object> Results => new()
    {
        { "Reviews|OrderByDescending(CreatedAt)|Take(3)|Average(Stars)", typeof(double?), 4.0 },
        { "Reviews|OrderByDescending(CreatedAt)|Skip(1)|Take(2)|Sum(Stars)", typeof(int), 7 },
        { "Reviews|OrderBy(CreatedAt)|Skip(1)|First()|Stars", typeof(int?), 3 },
        { "Reviews|Where(Stars > 1)|Take(2)|Count()", typeof(int), 2 },
        { "Reviews|Take(2)|Any(Stars == 4)", typeof(bool), false },
        { "Reviews|Take(2)|OrderByDescending(Stars)|First()|Stars", typeof(int?), 5 },
        { "Reviews.Country|Distinct()|Count()", typeof(int), 3 },
        { "Numbers|Take(2)|Sum()", typeof(int), 11 },
        { "Numbers|Skip(3)|Sum()", typeof(int), 20 },
        { "Numbers|Distinct()|Sum()", typeof(int), 23 },
        { "Numbers|Distinct()|OrderByDescending()|Take(2)|Sum()", typeof(int), 20 },
        { "Optional|Distinct()|Count()", typeof(int), 3 },
        { "Optional|CountDistinct()", typeof(int), 2 },
        { "Reviews|DistinctBy(Country)|Count()", typeof(int), 3 },
        { "Reviews|DistinctBy(Country)|Sum(Stars)", typeof(int), 10 },
        { "Reviews|OrderByDescending(CreatedAt)|DistinctBy(Country)|Sum(Stars)", typeof(int), 12 },
        { "Reviews|DistinctBy($.Stars > 3)|Count()", typeof(int), 2 },
        { "Reviews|DistinctBy(CreatedAt.Year)|First()|Stars", typeof(int?), 1 },
        { "Numbers|DistinctBy($)|Sum()", typeof(int), 23 },
        { "Numbers|Take(Size)|Sum()", typeof(int), 11 },
        { "Numbers|Skip(Size + 1)|Sum()", typeof(int), 20 },
        { "Numbers|Take(Small)|Sum()", typeof(int), 3 },
        { "Numbers|Take(Limit|Coalesce(1))|Sum()", typeof(int), 3 },
        { "Numbers|Take(Reviews|Count())|Count()", typeof(int), 4 },
        { "Reviews|OrderBy(CreatedAt)|Take(Size)|Sum(Stars)", typeof(int), 4 },
        { "Numbers|Take(Size - 5)|Count()", typeof(int), 0 },
        { "Numbers|Take(0)|Count()", typeof(int), 0 },
        { "Numbers|Skip(0)|Count()", typeof(int), 5 },
        { "Numbers|Take(99)|Count()", typeof(int), 5 },
        { "Numbers|Skip(99)|Count()", typeof(int), 0 },
        { "Numbers|Take(2)|Count() + 1", typeof(int), 3 },
    };

    [Theory]
    [MemberData(nameof(Results))]
    public void TheElementsKept_AreLinqs(string text, Type type, object expected)
    {
        PropertySelector<Product> generic = text;
        PropertySelector nonGeneric = text;

        Assert.Equal(type, generic.Type);
        Assert.Equal(expected, Evaluate(generic, Sample()));
        Assert.Equal(expected, Evaluate(nonGeneric, Sample()));
        Assert.Equal(text, generic.ToString());
        Assert.Equal(text, nonGeneric.ToString());
    }

    [Theory]
    [InlineData("Numbers|Take(2)", new[] { 3, 8 })]
    [InlineData("Numbers|Skip(2)", new[] { 3, 12, 8 })]
    [InlineData("Numbers|Distinct()", new[] { 3, 8, 12 })]
    public void TheResult_IsACollectionOfTheSameElements(string text, int[] expected)
    {
        PropertySelector<Product> selector = text;

        Assert.Equal(typeof(IEnumerable<int>), selector.Type);
        Assert.Equal(expected, Assert.IsAssignableFrom<IEnumerable<int>>(Evaluate(selector, Sample())));
    }

    [Theory]
    [InlineData("Numbers|Take(-1)", "Take: the count ('-1') can't be negative: 'Take(-1)'.")]
    [InlineData("Numbers|Skip(-1)", "Skip: the count ('-1') can't be negative: 'Skip(-1)'.")]
    [InlineData("Numbers|Skip(1.5)", "Skip: argument 1 ('1.5') must be an int, not a double: 'Skip(1.5)'.")]
    public void AWrongCount_IsRejectedWhenParsed_InBothForms(string text, string detail)
    {
        Assert.Equal(detail, Assert.Throws<SelectorParseException>(() => (PropertySelector<Product>)text).Detail);
        Assert.Equal(detail, Assert.Throws<SelectorParseException>(() => (PropertySelector)text).Detail);
    }

    [Theory]
    [InlineData("Numbers|Take(Name)", "Take: argument 1 ('Name') must be an int, not a string: 'Take(Name)'.")]
    [InlineData("Numbers|Take(Big)", "Take: argument 1 ('Big') must be an int, not a long: 'Take(Big)'.")]
    [InlineData("Numbers|Skip(Limit)", "Skip: the count ('Limit') is int?, and a count can't be null. Give it a default, such as 'Limit|Coalesce(0)'.")]
    public void AWrongCountMember_IsRejected_WhenParsedOrBuilt(string text, string detail)
    {
        Assert.Equal(detail, Assert.Throws<SelectorParseException>(() => (PropertySelector<Product>)text).Detail);

        PropertySelector nonGeneric = text;
        Assert.Equal(detail, Assert.Throws<SelectorParseException>(() => Evaluate(nonGeneric, Sample())).Detail);
    }

    [Fact]
    public void TheCount_CanBeAName()
    {
        var selector = SelectorPolicy.All.Parse<Product>("Numbers|Take(:top)|Sum()", SelectorNames.Empty.AddValue("top", 2));

        Assert.Equal(11, Evaluate(selector, Sample()));
    }

    [Theory]
    [InlineData("Name|Take(1)")]
    [InlineData("Name|Distinct()")]
    [InlineData("Numbers|Take()")]
    [InlineData("Numbers|Take(1, 2)")]
    [InlineData("Reviews|Distinct(Country)")]
    [InlineData("Reviews|DistinctBy()")]
    [InlineData("Reviews|DistinctBy(Name)")]
    [InlineData("Name|DistinctBy(Length)")]
    [InlineData("Reviews|OrderBy(Stars)|DistinctBy(Country)|ThenBy(CreatedAt)")]
    [InlineData("Reviews|OrderBy(Stars)|Take(2)|ThenBy(CreatedAt)")]
    [InlineData("Take(Numbers, 2)")]
    public void AWrongCall_IsRejected(string text)
    {
        Assert.Throws<SelectorParseException>(() => (PropertySelector<Product>)text);
    }

    [Fact]
    public void AProviderThatCantRunIt_HidesItInItsPolicy()
    {
        var policy = SelectorPolicy.All.ExceptFunctions(f => f.IsBuiltIn && f.Name == SelectorDefaults.FilterDistinctBy);

        Assert.Throws<SelectorParseException>(() => policy.Parse<Product>("Reviews|DistinctBy(Country)|Count()"));
        Assert.DoesNotContain("DistinctBy", policy.Complete<Product>("Reviews|").Functions.Select(f => f.Function.Name));
    }

    [Fact]
    public void AProviderThatCantRunIt_ReimplementsItInItsPolicy()
    {
        var policy = SelectorPolicy.All.RewriteBuiltIn(SelectorDefaults.FilterDistinctBy, _ => true, e =>
        {
            var call = (MethodCallExpression)e;
            return Expression.Call(typeof(TakeSkipDistinctTests), nameof(FirstOfEachGroup), call.Method.GetGenericArguments(), [.. call.Arguments]);
        });
        var parameter = Expression.Parameter(typeof(Product), "p");

        var body = SelectorExpressions.CreateMemberAccess(parameter, policy.Parse<Product>("Reviews|DistinctBy(Country)|Sum(Stars)"));

        Assert.Contains(nameof(FirstOfEachGroup), body.ToString());
        Assert.Equal(10, Expression.Lambda<Func<Product, int>>(body, parameter).Compile()(Sample()));
    }

    private static IEnumerable<T> FirstOfEachGroup<T, TKey>(IEnumerable<T> source, Func<T, TKey> key) => source.GroupBy(key).Select(g => g.First());

    [Fact]
    public void Completion_OffersTheRowsMembers_AndGoesOnFromTheCollection()
    {
        var members = SelectorPolicy.All.Complete<Product>("Reviews|Take(").Members.Select(m => m.Name).ToList();
        Assert.Contains("Size", members);
        Assert.DoesNotContain("Stars", members);

        var next = SelectorPolicy.All.Complete<Product>("Reviews|Take(3)|").Functions.Select(f => f.Function.Name).ToList();
        Assert.Contains("Average", next);
        Assert.Contains("Distinct", next);
        Assert.DoesNotContain("ThenBy", next);
    }

    [Theory]
    [InlineData("Take")]
    [InlineData("Skip")]
    [InlineData("Distinct")]
    [InlineData("DistinctBy")]
    public void TheFunctions_AreInTheCatalog(string name)
    {
        Assert.Equal(FunctionCategory.Filtering, FunctionCatalog.Find(name)!.Category);
        Assert.True(FunctionCatalog.Find(name)!.IsBuiltIn);
    }
}
