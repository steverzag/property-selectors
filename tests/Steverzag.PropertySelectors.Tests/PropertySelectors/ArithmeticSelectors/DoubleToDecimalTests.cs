using System.Linq.Expressions;

namespace Steverzag.PropertySelectors.Tests.ArithmeticSelectors;

/// <summary>
/// .NET 10 rounds a double to about 15 digits when it converts it to decimal, and .NET 11 keeps its binary value. A
/// known double becomes the decimal its digits say on both (decision 184).
/// </summary>
public class DoubleToDecimalTests
{
    public class Item
    {
        public decimal Price { get; set; }
        public decimal? Cost { get; set; }
    }

    private static object? Run(string text, decimal price, bool generic, SelectorNames? names = null)
    {
        var item = Expression.Parameter(typeof(Item), "x");
        var selector = names is not null ? names.Parse<Item>(text) : generic ? (PropertySelector<Item>)text : (PropertySelector)text;
        return Expression.Lambda(SelectorExpressions.CreateMemberAccess(item, selector), item).Compile()
            .DynamicInvoke(new Item { Price = price, Cost = price });
    }

    public static TheoryData<string, string, object> Literals => new()
    {
        { "Price * 1.1", "10", 11.0m },
        { "Price + 0.1 + 0.2", "10", 10.3m },
        { "Price + 0.30000000000000004", "0", 0.30000000000000004m },
        { "Price + 1234567.891", "0", 1234567.891m },
        { "Price + 1e15", "0", 1000000000000000m },
        { "Price - -2.675", "0", 2.675m },
        { "Price == 1.1", "1.1", true },
        { "Cost == 1.1", "1.1", true },
        { "1.1 >= Price", "1.1", true },
        { "Price|In(1, 1.1)", "1.1", true },
        { "Cost|In(1, 1.1)", "1.1", true },
        { "Price|Switch(1.1, \"a\", \"b\")", "1.1", "a" },
        { "Price|Greatest(1.1)", "0", 1.1m },
        { "If(Price == 0, 1.1, Price)", "0", 1.1m },
        { "(Price / 0)|Coalesce(1.1)", "1", 1.1m },
    };

    [Theory]
    [MemberData(nameof(Literals))]
    public void AWrittenNumber_IsTheDecimalItSays(string text, string price, object expected)
    {
        var value = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(expected, Run(text, value, generic: true));
        Assert.Equal(expected, Run(text, value, generic: false));
    }

    [Theory]
    [InlineData("Price == :rate", 1.1)]
    [InlineData("Cost == :rate", 1.1)]
    [InlineData("Price == :rate", 1.1f)]
    [InlineData("Price|In(:rate)", 1.1)]
    [InlineData("Price|In(:rate, 5)", 1.1f)]
    [InlineData("Price|In(:rates)", 1.1)]
    [InlineData("Cost|In(:rates)", 1.1)]
    [InlineData("Price|Switch(:rate, true, false)", 1.1)]
    public void ASuppliedNumber_IsTheDecimalItSays(string text, object rate)
    {
        var names = SelectorNames.Empty;
        if (rate is double number)
            names = names.AddValue("rate", number).AddValue("rates", new List<double> { 5, number });
        else
            names = names.AddValue("rate", (float)rate);

        Assert.Equal(true, Run(text, 1.1m, generic: true, names));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(1e30)]
    [InlineData(-7.9228162514264338e28)]
    public void ASuppliedNumberThatIsNoDecimal_IsComparedAsDouble(double rate)
    {
        var names = SelectorNames.Empty.AddValue("rate", rate);

        Assert.Equal(false, Run("Price == :rate", 1.1m, generic: true, names));
        Assert.Equal(false, Run("Price|In(:rate)", 1.1m, generic: true, names));
    }
}
