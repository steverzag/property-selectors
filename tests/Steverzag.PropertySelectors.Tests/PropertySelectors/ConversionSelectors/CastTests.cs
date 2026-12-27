using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;
using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.Tests.ConversionSelectors;

/// <summary>Decision 093.7: the casts, strict and provider-translated; no text to number, which is the Parse family's.</summary>
public class CastTests
{
    public enum Priority { Low = 1, High = 5 }

    public enum Small : byte { One = 1 }

    public enum Wide : long { One = 1, Huge = 9_000_000_000 }

    public enum Unsigned : ulong { Huge = ulong.MaxValue }

    public class Line
    {
        public int Quantity { get; set; } = 7;
        public int? MaybeQuantity { get; set; }
        public long Big { get; set; } = 9_000_000_000;
        public short Small { get; set; } = -3;
        public byte Tiny { get; set; } = 200;
        public double Real { get; set; } = 2.7;
        public float Single { get; set; } = -2.7f;
        public decimal Price { get; set; } = 10.50m;
        public decimal? MaybePrice { get; set; }
        public bool Active { get; set; } = true;
        public string Text { get; set; } = "12";
        public Priority Priority { get; set; } = Priority.High;
        public Priority? MaybePriority { get; set; }
        public Small SmallCode { get; set; } = CastTests.Small.One;
        public Wide WideCode { get; set; } = Wide.Huge;
        public Unsigned UnsignedCode { get; set; } = Unsigned.Huge;
        public Guid Code { get; set; } = Guid.Parse("3F2504E0-4F89-11D3-9A0C-0305E82C3301");
        public Guid? MaybeCode { get; set; }
        public DateTime When { get; set; } = new(2026, 1, 2);
    }

    private static object? Evaluate(string text, bool generic, Line? line = null)
    {
        PropertySelector selector = generic ? (PropertySelector<Line>)text : (PropertySelector)text;
        var parameter = Expression.Parameter(typeof(Line), "l");
        var body = SelectorExpressions.CreateMemberAccess(parameter, selector);
        if (generic) Assert.Equal(body.Type, selector.Type);
        return Expression.Lambda(body, parameter).Compile().DynamicInvoke(line ?? new Line());
    }

    private static Type TypeOf(string text) => ((PropertySelector)(PropertySelector<Line>)text).Type!;

    public static TheoryData<string, object?, Type> Values => new()
    {
        { "Real|ToInt()", 2, typeof(int) },
        { "Single|ToInt()", -2, typeof(int) },
        { "(Real * -1)|ToInt()", -2, typeof(int) },
        { "Price|ToInt()", 10, typeof(int) },
        { "(Price * -1)|ToInt()", -10, typeof(int) },
        { "Small|ToInt()", -3, typeof(int) },
        { "Quantity|ToInt()", 7, typeof(int) },
        { "Big|ToLong()", 9_000_000_000L, typeof(long) },
        { "Real|ToLong()", 2L, typeof(long) },
        { "Quantity|ToDouble()", 7d, typeof(double) },
        { "Price|ToDouble()", 10.5d, typeof(double) },
        { "Single|ToDouble()", (double)-2.7f, typeof(double) },
        { "Quantity|ToDecimal()", 7m, typeof(decimal) },
        { "Big|ToDecimal()", 9_000_000_000m, typeof(decimal) },
        { "Quantity|ToText()", "7", typeof(string) },
        { "Price|ToText()", "10.50", typeof(string) },
        { "Active|ToText()", "True", typeof(string) },
        { "Tiny|ToText()", "200", typeof(string) },
        { "Priority|ToText()", "High", typeof(string) },
        { "MaybePriority|ToText()", null, typeof(string) },
        { "WideCode|ToText()", "Huge", typeof(string) },
        { "Code|ToText()", "3f2504e0-4f89-11d3-9a0c-0305e82c3301", typeof(string) },
        { "MaybeCode|ToText()", null, typeof(string) },
        { "(Quantity / 2)|ToDouble()", 3d, typeof(double) },
        { "Quantity / 2|ToDouble()", 3.5d, typeof(double?) },
        { "MaybeQuantity|ToLong()", null, typeof(long?) },
        { "Priority|ToInt()", 5, typeof(int) },
        { "Priority|ToLong()", 5L, typeof(long) },
        { "SmallCode|ToInt()", 1, typeof(int) },
        { "WideCode|ToLong()", 9_000_000_000L, typeof(long) },
        { "MaybePriority|ToInt()", null, typeof(int?) },
        { "Priority|ToInt() * Price", 52.5m, typeof(decimal) },
        { "Priority|ToInt() == 5", true, typeof(bool) },
        { "MaybePrice|ToInt()", null, typeof(int?) },
        { "MaybeQuantity|ToText()", null, typeof(string) },
    };

    [Theory]
    [MemberData(nameof(Values))]
    public void ACast_ConvertsThePipedValue_InBothForms(string text, object? expected, Type type)
    {
        Assert.Equal(type, TypeOf(text));
        // ToText() writes the current culture's decimal separator (CultureTests).
        TestCulture.Under("", () =>
        {
            Assert.Equal(expected, Evaluate(text, generic: true));
            Assert.Equal(expected, Evaluate(text, generic: false));
        });
    }

    [Fact]
    public void ANullableValue_ConvertsWhenSet()
    {
        Assert.Equal(4L, Evaluate("MaybeQuantity|ToLong()", generic: true, new Line { MaybeQuantity = 4 }));
        Assert.Equal(-3, Evaluate("MaybePrice|ToInt()", generic: true, new Line { MaybePrice = -3.99m }));
        Assert.Equal("4", Evaluate("MaybeQuantity|ToText()", generic: true, new Line { MaybeQuantity = 4 }));
    }

    [Theory]
    [InlineData("Big|ToInt()")]
    [InlineData("WideCode|ToInt()")]
    [InlineData("UnsignedCode|ToLong()")]
    [InlineData("(Real * 1e10)|ToInt()")]
    [InlineData("(Real * 1e30)|ToLong()")]
    [InlineData("(Price * 1000000000)|ToInt()")]
    public void AValueOutOfRange_Throws_RatherThanWrapping(string text)
    {
        var exception = Assert.Throws<System.Reflection.TargetInvocationException>(() => Evaluate(text, generic: true));
        Assert.IsType<OverflowException>(exception.InnerException);
    }

    [Theory]
    [InlineData("Text|ToInt()")]
    [InlineData("Priority|ToDouble()")]
    [InlineData("Priority|ToDecimal()")]
    [InlineData("Text|ToDouble()")]
    [InlineData("Text|ToDecimal()")]
    [InlineData("Real|ToDecimal()")]
    [InlineData("Price|ToDecimal()")]
    [InlineData("Real|ToText()")]
    [InlineData("Single|ToText()")]
    [InlineData("Text|ToText()")]
    [InlineData("When|ToText()")]
    [InlineData("When|ToInt()")]
    [InlineData("Active|ToInt()")]
    public void AnUnsupportedSource_IsAParseError(string text)
    {
        Assert.ThrowsAny<SelectorParseException>(() => (PropertySelector)(PropertySelector<Line>)text);
        Assert.ThrowsAny<Exception>(() => Evaluate(text, generic: false));
    }

    [Theory]
    [InlineData("MaybeQuantity|ToLong() == null", true)]
    [InlineData("MaybePrice|ToInt() != null", false)]
    [InlineData("Quantity|ToDouble() > 6.5", true)]
    public void ACastOfANullableValue_ComparesWithNull_InBothForms(string text, bool expected)
    {
        Assert.Equal(expected, Evaluate(text, generic: true));
        Assert.Equal(expected, Evaluate(text, generic: false));
    }

    [Theory]
    [InlineData("Priority|ToText()")]
    [InlineData("MaybePriority|ToText()")]
    [InlineData("Code|ToText()")]
    public void TheTextOfAnEnumOrAGuid_CallsObjectsMethod_AsCSharpDoes(string text)
    {
        // EF Core translates an enum's text only from this method, not from the one found through the enum's own type.
        var finder = new ToStringFinder();
        finder.Visit(SelectorExpressions.CreateLambda<Line, string>((PropertySelector<Line>)text));

        Assert.Equal(typeof(object).GetMethod(nameof(ToString)), finder.Found);
        Expression<Func<Line, string>> written = line => line.Priority.ToString();
        Assert.Equal(((MethodCallExpression)written.Body).Method, finder.Found);
    }

    private sealed class ToStringFinder : ExpressionVisitor
    {
        public System.Reflection.MethodInfo? Found { get; private set; }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            Found = node.Method;
            return base.VisitMethodCall(node);
        }
    }

    [Fact]
    public void TheCasts_AreInTheCatalog_AsConversions()
    {
        foreach (var name in new[] { "ToInt", "ToLong", "ToDouble", "ToDecimal", "ToText" })
        {
            Assert.Equal(FunctionCategory.Conversion, FunctionCatalog.Find(name)!.Category);
        }
        Assert.Contains("ToText", FunctionCatalog.After(typeof(decimal)).Select(f => f.Function.Name));
        Assert.DoesNotContain("ToText", FunctionCatalog.After(typeof(double)).Select(f => f.Function.Name));
        Assert.Contains("ToInt", FunctionCatalog.After(typeof(Priority?)).Select(f => f.Function.Name));
        Assert.DoesNotContain("ToInt", FunctionCatalog.After(typeof(string)).Select(f => f.Function.Name));
    }
}
