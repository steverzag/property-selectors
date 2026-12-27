using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;
using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.Tests.ConversionSelectors;

/// <summary><c>Format()</c>, C#'s <c>ToString(format)</c> on a number, a date or a time, always in the invariant culture.</summary>
[Collection(Steverzag.PropertySelectors.Tests.MetaData.WholeRegistryCollection.Name)]
public class FormatTests
{
    public class Sale
    {
        public DateTime Created { get; set; } = new(2026, 12, 5, 18, 45, 30);
        public DateTime? Shipped { get; set; }
        public DateTimeOffset At { get; set; } = new(2026, 12, 5, 18, 45, 30, TimeSpan.FromHours(2));
        public DateOnly Day { get; set; } = new(2026, 12, 5);
        public TimeOnly Time { get; set; } = new(18, 45, 30);
        public TimeSpan Length { get; set; } = new(1, 2, 5, 9);
        public TimeSpan? MaybeLength { get; set; }
        public int Quantity { get; set; } = 7;
        public byte Tiny { get; set; } = 200;
        public decimal Price { get; set; } = 1234.5m;
        public decimal? MaybePrice { get; set; }
        public double Score { get; set; } = 2.675;
        public float Single { get; set; } = 1.5f;
        public string Pattern { get; set; } = "yyyy";
        public string? NoPattern { get; set; }
        public string Huge { get; set; } = "D999999999";
        public string Text { get; set; } = "x";
        public bool Active { get; set; }
        public DayOfWeek Weekday { get; set; }
        public List<DateTime> Dates { get; set; } = [new(2026, 1, 2), new(2026, 3, 4)];
        public List<Sale> Others { get; set; } = [];
    }

    private static PropertySelector Parse(string text, bool generic) => generic ? (PropertySelector<Sale>)text : (PropertySelector)text;

    private static object? Evaluate(string text, bool generic, Sale? sale = null) => Evaluate(Parse(text, generic), sale);

    private static object? Evaluate(PropertySelector selector, Sale? sale = null)
    {
        var parameter = Expression.Parameter(typeof(Sale), "s");
        return Expression.Lambda(SelectorExpressions.CreateMemberAccess(parameter, selector), parameter).Compile().DynamicInvoke(sale ?? new Sale());
    }

    [Theory]
    [InlineData("Created|Format(\"yyyy-MM\")", "2026-12")]
    [InlineData("Created|Format(\"MMM yyyy\")", "Dec 2026")]
    [InlineData("Created|Format(\"d\")", "12/05/2026")]
    [InlineData("At|Format(\"yyyy-MM-dd HH:mm zzz\")", "2026-12-05 18:45 +02:00")]
    [InlineData("Day|Format(\"dd/MM/yyyy\")", "05/12/2026")]
    [InlineData("Time|Format(\"HH:mm\")", "18:45")]
    [InlineData("Length|Format(\"c\")", "1.02:05:09")]
    [InlineData("Length|Format(\"hh\\:mm\")", "02:05")]
    [InlineData("Length|Format(\"d'd 'h'h'\")", "1d 2h")]
    [InlineData("MaybeLength|Format(\"c\")", null)]
    [InlineData("Quantity|Format(\"000\")", "007")]
    [InlineData("Quantity|Format(\"D99\")", "000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000007")]
    [InlineData("Tiny|Format(\"X\")", "C8")]
    [InlineData("Price|Format(\"N2\")", "1,234.50")]
    [InlineData("Score|Format(\"0.0\")", "2.7")]
    [InlineData("Single|Format(\"0.00\")", "1.50")]
    [InlineData("(Price * 2)|Format(\"0.00\")", "2469.00")]
    [InlineData("Created|AddMonths(1)|Format(\"yyyy-MM\")", "2027-01")]
    [InlineData("Created|Format(Pattern)", "2026")]
    [InlineData("Created|Format(Concat(Pattern, \"-MM\"))", "2026-12")]
    [InlineData("Day|Format(NoPattern)", "12/05/2026")]
    [InlineData("Shipped|Format(\"yyyy\")", null)]
    [InlineData("MaybePrice|Format(\"N2\")", null)]
    [InlineData("Shipped|Format(\"yyyy\")|Coalesce(\"pending\")", "pending")]
    [InlineData("Created|Format(\"yyyy-MM\") == \"2026-12\"", true)]
    [InlineData("Dates|Select($|Format(\"yyyy-MM-dd\"))|Join(\", \")", "2026-01-02, 2026-03-04")]
    public void Format_GivesTheText_InBothForms_UnderAnyCulture(string text, object? expected)
    {
        foreach (var culture in new[] { "", "de-DE", "ar-SA", "th-TH" })
        {
            TestCulture.Under(culture, () =>
            {
                Assert.Equal(expected, Evaluate(text, generic: true));
                Assert.Equal(expected, Evaluate(text, generic: false));
            });
        }
        Assert.Equal(expected is bool ? typeof(bool) : typeof(string), Parse(text, generic: true).Type);
        Assert.Equal(text, Parse(text, generic: true).ToString());
    }

    [Fact]
    public void ANullableValue_IsFormattedWhenSet()
        => Assert.Equal("2026", Evaluate("Shipped|Format(\"yyyy\")", generic: true, new Sale { Shipped = new DateTime(2026, 1, 1) }));

    [Fact]
    public void AnArgument_IsReadOnTheRowOfItsScope()
    {
        var sale = new Sale { Others = [new() { Pattern = "MM" }, new() { Pattern = "dd" }] };

        Assert.Equal("12+05", Evaluate("Others|Select(Created|Format(Pattern))|Join(\"+\")", generic: true, sale));
        Assert.Equal("12+05", Evaluate("Others|Select(Created|Format(Pattern))|Join(\"+\")", generic: false, sale));
    }

    [Theory]
    [InlineData("Day|Format(\"HH:mm\")", "Format: 'HH:mm' isn't a format for a DateOnly.")]
    [InlineData("Time|Format(\"yyyy\")", "Format: 'yyyy' isn't a format for a TimeOnly.")]
    [InlineData("Length|Format(\"hh:mm\")", "Format: 'hh:mm' isn't a format for a TimeSpan.")]
    [InlineData("Price|Format(\"D5\")", "Format: 'D5' isn't a format for a decimal.")]
    [InlineData("Quantity|Format(\"D100\")", "Format: 'D100' asks for more than 99 digits.")]
    [InlineData("Quantity|Format(\"D999999999\")", "Format: 'D999999999' asks for more than 99 digits.")]
    public void AFormatThatDoesNotFitTheType_IsAnErrorAtTheLiteral(string text, string detail)
    {
        var parsed = Assert.Throws<SelectorParseException>(() => Parse(text, generic: true));
        Assert.Equal(SelectorErrorCode.InvalidLiteral, parsed.Code);
        Assert.Contains(detail, parsed.Detail);
        var built = Assert.Throws<SelectorParseException>(() => Evaluate(text, generic: false));
        Assert.Equal(SelectorErrorCode.InvalidLiteral, built.Code);
        Assert.Contains(detail, built.Detail);
    }

    [Fact]
    public void ANamedFormat_IsUsedAndChecked()
    {
        var names = SelectorNames.Empty.AddValue("month", "yyyy-MM").AddValue("huge", "D999999999");

        Assert.Equal("2026-12", Evaluate(names.Parse<Sale>("Created|Format(:month)")));
        Assert.Contains("99 digits", Assert.ThrowsAny<Exception>(() => Evaluate(names.Parse<Sale>("Quantity|Format(:huge)"))).Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AComputedFormat_CannotAskForTooManyDigitsEither(bool generic)
    {
        var exception = Assert.Throws<System.Reflection.TargetInvocationException>(() => Evaluate("Quantity|Format(Huge)", generic));
        Assert.Contains("99 digits", Assert.IsType<FormatException>(exception.InnerException).Message);
    }

    [Theory]
    [InlineData("Text|Format(\"x\")")]
    [InlineData("Active|Format(\"x\")")]
    [InlineData("Weekday|Format(\"D\")")]
    [InlineData("Dates|Format(\"yyyy\")")]
    [InlineData("Created|Format()")]
    [InlineData("Created|Format(2)")]
    [InlineData("Created|Format(\"yyyy\", \"en-US\")")]
    [InlineData("Format(Created, \"yyyy\")")]
    [InlineData("Format(\"yyyy\")")]
    public void AnythingElse_IsAnError(string text)
    {
        Assert.ThrowsAny<SelectorParseException>(() => Parse(text, generic: true));
        Assert.ThrowsAny<Exception>(() => Evaluate(text, generic: false));
    }

    [Theory]
    [InlineData("Created|ToText()", "Say which format: 'Format(\"yyyy-MM-dd\")'.")]
    [InlineData("Shipped|ToText()", "Say which format: 'Format(\"yyyy-MM-dd\")'.")]
    [InlineData("Time|ToText()", "Say which format: 'Format(\"HH:mm\")'.")]
    [InlineData("Length|ToText()", "Say which format: 'Format(\"c\")'.")]
    [InlineData("Score|ToText()", "Say which format: 'Format(\"0.00\")'.")]
    [InlineData("Dates|Join(\", \")", "Turn each element into text first: 'Select($|Format(\"yyyy-MM-dd\"))'.")]
    public void AnErrorThatNeedsAFormat_ShowsIt(string text, string hint)
    {
        Assert.Contains(hint, Assert.Throws<SelectorParseException>(() => Parse(text, generic: true)).Detail);
        Assert.Contains(hint, Assert.ThrowsAny<Exception>(() => Evaluate(text, generic: false)).Message);
    }

    [Fact]
    public void Format_IsInTheCatalog_AfterNumbersAndDates()
    {
        Assert.Equal(FunctionCategory.Conversion, FunctionCatalog.Find("Format")!.Category);
        foreach (var type in new[] { typeof(DateTime?), typeof(DateOnly), typeof(TimeOnly), typeof(DateTimeOffset), typeof(TimeSpan), typeof(int), typeof(double) })
            Assert.Contains("Format", FunctionCatalog.After(type).Select(f => f.Function.Name));
        foreach (var type in new[] { typeof(string), typeof(bool), typeof(DayOfWeek) })
            Assert.DoesNotContain("Format", FunctionCatalog.After(type).Select(f => f.Function.Name));
    }

    [Fact]
    public void AFunctionOfTheSameName_ShadowsIt_ForTheTypesItTakes()
    {
        var mine = SelectorFunction.Define("Format", (DateTime value, string format) => "mine")
            .Overload((DateTime value, string format, string culture) => "mine in " + culture);
        var policy = SelectorPolicy.All.WithFunctions(mine);

        Assert.Equal("mine", Evaluate(policy.Parse<Sale>("Created|Format(\"yyyy\")")));
        Assert.Equal("mine in es-ES", Evaluate(policy.Parse<Sale>("Created|Format(\"yyyy\", \"es-ES\")")));
        Assert.Equal("007", Evaluate(policy.Parse<Sale>("Quantity|Format(\"000\")")));
    }

    [Fact]
    public void APolicy_CanHideOrRewriteIt()
    {
        var hidden = SelectorPolicy.All.ExceptFunctions(f => f.IsBuiltIn && f.Name == "Format");
        Assert.Throws<SelectorParseException>(() => hidden.Parse<Sale>("Created|Format(\"yyyy\")"));

        var rewritten = SelectorPolicy.All.RewriteBuiltIn("Format", type => type == typeof(DateTime), built =>
        {
            var call = Assert.IsAssignableFrom<MethodCallExpression>(built);
            Assert.Equal(typeof(DateTime).GetMethod(nameof(DateTime.ToString), [typeof(string), typeof(IFormatProvider)]), call.Method);
            return Expression.Constant("rewritten");
        });
        Assert.Equal("rewritten", Evaluate(rewritten.Parse<Sale>("Created|Format(\"yyyy\")")));
        Assert.Equal("007", Evaluate(rewritten.Parse<Sale>("Quantity|Format(\"000\")")));
    }
}
