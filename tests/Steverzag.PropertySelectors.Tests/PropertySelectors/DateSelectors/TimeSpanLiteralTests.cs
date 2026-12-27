using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;

namespace Steverzag.PropertySelectors.Tests.DateSelectors;

/// <summary><c>TimeSpan("01:30:00")</c>, read in .NET's constant format (decision 185).</summary>
public class TimeSpanLiteralTests
{
    public class Track
    {
        public System.TimeSpan Length { get; set; } = System.TimeSpan.FromMinutes(5);

        public DateOnly Day { get; set; }

        /// <summary>A property may have the literal's name: only the parentheses make it a function.</summary>
        public int TimeSpan { get; set; } = 3;
    }

    private static object Read(PropertySelector<Track> selector)
        => SelectorExpressions.CreateLambda<Track, TimeSpan>(selector).Compile()(new Track());

    [Theory]
    [InlineData("01:30:00", 0, 1, 30, 0)]
    [InlineData("1:30", 0, 1, 30, 0)]
    [InlineData("1.02:00:00", 1, 2, 0, 0)]
    [InlineData("-00:30:00", 0, 0, -30, 0)]
    public void ItReadsTheConstantFormat(string text, int days, int hours, int minutes, int seconds)
        => Assert.Equal(new TimeSpan(days, hours, minutes, seconds), Read($"TimeSpan(\"{text}\")"));

    [Theory]
    // TimeSpan.Parse reads the first as 24 days, and the second as 90 days.
    [InlineData("24:00:00")]
    [InlineData("90")]
    [InlineData("24:00")]
    [InlineData("00:60:00")]
    [InlineData("1:02:03:04")]
    [InlineData("1h30m")]
    [InlineData("")]
    public void AnyOtherText_IsAnError_ThatSaysWhatToWrite(string text)
    {
        foreach (var parse in new Action[] { () => _ = (PropertySelector<Track>)$"Length > TimeSpan(\"{text}\")", () => _ = (PropertySelector)$"Length > TimeSpan(\"{text}\")" })
        {
            var error = Assert.Throws<SelectorParseException>(parse);
            Assert.Equal(SelectorErrorCode.InvalidLiteral, error.Code);
            Assert.Contains("1.02:00:00 (26 hours)", error.Detail);
        }
    }

    [Fact]
    public void ItKeepsItsText_AndTakesNoPipe()
    {
        Assert.Equal("Length > TimeSpan(\"1:30\")", ((PropertySelector<Track>)"Length > TimeSpan(\"1:30\")").ToString());
        Assert.Throws<SelectorParseException>(() => (PropertySelector<Track>)"Length|TimeSpan(\"1:30\")");
        Assert.Equal(FunctionCategory.Date, FunctionCatalog.Find("TimeSpan")!.Category);
    }

    /// <summary>In a constant, EF Core drops the days and the sign for a SQL Server <c>time</c> column. A parameter is refused there.</summary>
    [Theory]
    [InlineData("Length > TimeSpan(\"1.02:00:00\")", true)]
    [InlineData("Length|In(TimeSpan(\"1.02:00:00\"), TimeSpan(\"-01:00:00\"))", true)]
    [InlineData("Day > DateOnly(\"2026-12-26\")", false)]
    public void ItIsAQueryParameter_UnlikeADate(string text, bool parameter)
    {
        foreach (var selector in new PropertySelector[] { (PropertySelector<Track>)text, (PropertySelector)text })
        {
            var constants = new ConstantFinder();
            constants.Visit(SelectorExpressions.CreateMemberAccess(Expression.Parameter(typeof(Track), "t"), selector));

            Assert.Equal(parameter, !constants.Found.Any(type => type == typeof(System.TimeSpan) || type == typeof(DateOnly)));
        }
    }

    private sealed class ConstantFinder : ExpressionVisitor
    {
        public List<Type> Found { get; } = [];

        protected override Expression VisitConstant(ConstantExpression node)
        {
            Found.Add(node.Type);
            return node;
        }
    }

    [Fact]
    public void APropertyOfThatName_StillWorks()
        => Assert.Equal(3, SelectorExpressions.CreateLambda<Track, int>((PropertySelector<Track>)"TimeSpan").Compile()(new Track()));
}
