using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;
using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.Tests.ConversionSelectors;

/// <summary><c>ToDateOnly()</c> and <c>ToTimeOnly()</c>: the date or the time of a <see cref="DateTime"/> or a <see cref="DateTimeOffset"/>.</summary>
public class ToDateOnlyTests
{
    public class Visit
    {
        public DateTime At { get; set; } = new(2026, 3, 15, 18, 45, 30, 250);
        public DateTime? LeftAt { get; set; }
        // 23:45 on Dec 26 at its own offset, Dec 27 in UTC.
        public DateTimeOffset AtOffset { get; set; } = new(2026, 12, 26, 23, 45, 0, TimeSpan.FromHours(-6));
        public DateTimeOffset? LeftAtOffset { get; set; }
        public TimeSpan Length { get; set; }
        public DateOnly Day { get; set; } = new(2026, 3, 15);
        public TimeOnly Time { get; set; }
        public string Text { get; set; } = "2026-03-15";
        public List<Visit> Earlier { get; set; } = [];
    }

    private static PropertySelector Parse(string text, bool generic)
        => generic ? (PropertySelector<Visit>)text : (PropertySelector)text;

    private static object? Evaluate(string text, bool generic, Type type, Visit? visit = null)
    {
        var selector = Parse(text, generic);
        var parameter = Expression.Parameter(typeof(Visit), "v");
        var body = SelectorExpressions.CreateMemberAccess(parameter, selector);

        Assert.Equal(type, body.Type);
        if (generic)
            Assert.Equal(type, selector.Type);
        return Expression.Lambda(body, parameter).Compile().DynamicInvoke(visit ?? new Visit());
    }

    public static TheoryData<string, object?, Type, bool> Values()
    {
        var data = new TheoryData<string, object?, Type, bool>();
        foreach (var generic in new[] { true, false })
        {
            data.Add("At|ToDateOnly()", new DateOnly(2026, 3, 15), typeof(DateOnly), generic);
            data.Add("At|AddHours(6)|ToDateOnly()", new DateOnly(2026, 3, 16), typeof(DateOnly), generic);
            data.Add("At|ToDateOnly()|Year", 2026, typeof(int), generic);
            data.Add("At|ToDateOnly()|AddDays(1)", new DateOnly(2026, 3, 16), typeof(DateOnly), generic);
            data.Add("LeftAt|ToDateOnly()", null, typeof(DateOnly?), generic);
            data.Add("LeftAt|Coalesce(At)|ToDateOnly()", new DateOnly(2026, 3, 15), typeof(DateOnly), generic);
            data.Add("DateTime(\"2026-12-31T23:59:00\")|ToDateOnly()", new DateOnly(2026, 12, 31), typeof(DateOnly), generic);
            data.Add("AtOffset|ToDateOnly()", new DateOnly(2026, 12, 26), typeof(DateOnly), generic);
            data.Add("AtOffset.Date|ToDateOnly()", new DateOnly(2026, 12, 26), typeof(DateOnly), generic);
            data.Add("AtOffset.UtcDateTime|ToDateOnly()", new DateOnly(2026, 12, 27), typeof(DateOnly), generic);
            data.Add("LeftAtOffset|ToDateOnly()", null, typeof(DateOnly?), generic);
            data.Add("At|ToTimeOnly()", new TimeOnly(18, 45, 30, 250), typeof(TimeOnly), generic);
            data.Add("At|ToTimeOnly()|AddHours(6)", new TimeOnly(0, 45, 30, 250), typeof(TimeOnly), generic);
            data.Add("LeftAt|ToTimeOnly()", null, typeof(TimeOnly?), generic);
            data.Add("AtOffset|ToTimeOnly()", new TimeOnly(23, 45), typeof(TimeOnly), generic);
            data.Add("AtOffset.UtcDateTime|ToTimeOnly()", new TimeOnly(5, 45), typeof(TimeOnly), generic);
            data.Add("LeftAtOffset|ToTimeOnly()", null, typeof(TimeOnly?), generic);
            data.Add("AtOffset|ToTimeOnly() > TimeOnly(\"23:00\")", true, typeof(bool), generic);
            data.Add("Now()|ToDateOnly()", DateOnly.FromDateTime(DateTime.Now), typeof(DateOnly), generic);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Values))]
    public void TheDateOrTheTime_IsGiven_InBothForms(string text, object? expected, Type type, bool generic)
    {
        Assert.Equal(expected, Evaluate(text, generic, type));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANullableValue_ConvertsWhenSet(bool generic)
    {
        var visit = new Visit { LeftAt = new DateTime(2026, 4, 1, 7, 5, 0) };

        Assert.Equal(new DateOnly(2026, 4, 1), Evaluate("LeftAt|ToDateOnly()", generic, typeof(DateOnly?), visit));
    }

    [Theory]
    [InlineData("At|ToDateOnly() == Day", true)]
    [InlineData("At|ToDateOnly() > DateOnly(\"2026-03-14\")", true)]
    [InlineData("LeftAt|ToDateOnly() == null", true)]
    public void ToDateOnly_ComparesWithADateOnly(string text, bool expected)
    {
        Assert.Equal(expected, Evaluate(text, generic: true, typeof(bool)));
        Assert.Equal(expected, Evaluate(text, generic: false, typeof(bool)));
    }

    [Fact]
    public void ToDateOnly_WorksOnEachElement()
    {
        var visit = new Visit { Earlier = [new() { At = new DateTime(2026, 1, 5, 9, 0, 0) }, new() { At = new DateTime(2026, 2, 7, 23, 0, 0) }] };

        Assert.Equal(new DateOnly(2026, 2, 7), Evaluate("Earlier|Max(At|ToDateOnly())", generic: true, typeof(DateOnly?), visit));
    }

    [Theory]
    [InlineData("Length|ToDateOnly()")]
    [InlineData("Day|ToTimeOnly()")]
    [InlineData("Time|ToTimeOnly()")]
    [InlineData("Length|ToTimeOnly()")]
    [InlineData("Day|ToDateOnly()")]
    [InlineData("Time|ToDateOnly()")]
    [InlineData("Text|ToDateOnly()")]
    public void AnUnsupportedSource_IsAParseError(string text)
    {
        var exception = Assert.Throws<SelectorParseException>(() => Parse(text, generic: true));

        Assert.Contains("a DateTime or a DateTimeOffset", exception.Detail);
        Assert.ThrowsAny<Exception>(() => Evaluate(text, generic: false, typeof(object)));
    }

    [Theory]
    [InlineData("ToDateOnly(At)")]
    [InlineData("ToDateOnly()")]
    public void ToDateOnly_TakesOnlyAPipedValue(string text)
    {
        Assert.ThrowsAny<ArgumentException>(() => Parse(text, generic: true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ToString_ReparsesToTheSameSelector(bool generic)
    {
        var selector = Parse("LeftAt|Coalesce(At)|ToDateOnly()", generic);

        Assert.Equal("LeftAt|Coalesce(At)|ToDateOnly()", selector.ToString());
        Assert.Equal(selector.ToString(), Parse(selector.ToString(), generic).ToString());
    }

    [Fact]
    public void TheyAreInTheCatalog_AfterADateWithATime()
    {
        Assert.Equal(FunctionCategory.Conversion, FunctionCatalog.Find("ToDateOnly")!.Category);
        Assert.Contains("ToDateOnly", FunctionCatalog.After(typeof(DateTime)).Select(f => f.Function.Name));
        Assert.Contains("ToDateOnly", FunctionCatalog.After(typeof(DateTimeOffset?)).Select(f => f.Function.Name));
        Assert.Contains("ToTimeOnly", FunctionCatalog.After(typeof(DateTimeOffset)).Select(f => f.Function.Name));
        Assert.DoesNotContain("ToDateOnly", FunctionCatalog.After(typeof(DateOnly)).Select(f => f.Function.Name));
        Assert.DoesNotContain("ToTimeOnly", FunctionCatalog.After(typeof(TimeOnly)).Select(f => f.Function.Name));
    }
}
