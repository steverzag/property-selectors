using System.Linq.Expressions;

namespace Steverzag.PropertySelectors.Tests.ArithmeticSelectors;

public class NumericPromotionTests
{
    public class Item
    {
        public byte Tiny { get; set; } = 200;
        public short Short { get; set; } = 3;
        public int Quantity { get; set; } = 7;
        public int Zero { get; set; }
        public uint Unsigned { get; set; } = 4;
        public ulong Huge { get; set; } = 5;
        public decimal Price { get; set; } = 10m;
        public decimal? MaybePrice { get; set; }
        public double Ratio { get; set; } = 0.5;
        public float Single { get; set; } = 2f;
        public bool Active { get; set; } = true;
        public List<int> Numbers { get; set; } = [3, 4];
    }

    private static readonly Item Sample = new();

    private static PropertySelector Parse(string text, bool generic)
        => generic ? (PropertySelector<Item>)text : (PropertySelector)text;

    private static Expression Build(string text, bool generic)
        => SelectorExpressions.CreateMemberAccess(Expression.Parameter(typeof(Item), "x"), Parse(text, generic));

    private static object? Evaluate(string text, bool generic, Item? item = null)
    {
        var parameter = Expression.Parameter(typeof(Item), "x");
        var body = SelectorExpressions.CreateMemberAccess(parameter, Parse(text, generic));
        return Expression.Lambda(body, parameter).Compile().DynamicInvoke(item ?? Sample);
    }

    private static SelectorParseException Rejected(string text, bool generic)
        => Assert.Throws<SelectorParseException>(() => Build(text, generic));

    // ── C#'s promotion (103.1–3) ─────────────────────────────────────────

    [Theory]
    [InlineData("Tiny + Tiny", typeof(int), 400)]
    [InlineData("Short * Tiny", typeof(int), 600)]
    [InlineData("Unsigned + Quantity", typeof(long), 11L)]
    [InlineData("Quantity + Unsigned", typeof(long), 11L)]
    [InlineData("Unsigned + Unsigned", typeof(uint), 8u)]
    [InlineData("Huge + Unsigned", typeof(ulong), 9ul)]
    [InlineData("Quantity * Ratio", typeof(double), 3.5)]
    [InlineData("Single * Quantity", typeof(float), 14f)]
    [InlineData("-Tiny", typeof(int), -200)]
    [InlineData("-Unsigned", typeof(long), -4L)]
    public void Operands_PromoteAsInCSharp(string text, Type type, object expected)
    {
        Assert.Equal(type, ((PropertySelector<Item>)text).Type);
        foreach (var generic in new[] { true, false })
        {
            Assert.Equal(type, Build(text, generic).Type);
            Assert.Equal(expected, Evaluate(text, generic));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADecimal_AndADouble_AreRefused_WithACast(bool generic)
    {
        var exception = Rejected("Price * Ratio", generic);

        Assert.Equal("'*' can't combine decimal and double without losing values: 'Price' is decimal and 'Ratio' is double. Cast the decimal one: 'Price|ToDouble()'.", exception.Detail);
        Assert.Equal(6, exception.Position);
        Assert.Equal(5d, Evaluate("Price|ToDouble() * Ratio", generic));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AULong_AndASignedValue_AreRefused_WithACast(bool generic)
    {
        Assert.Equal("'+' can't combine ulong and int without losing values: 'Huge' is ulong and 'Quantity' is int. Cast the ulong one: 'Huge|ToLong()'.",
            Rejected("Huge + Quantity", generic).Detail);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NegatingAULong_IsRefused(bool generic)
        => Assert.Equal("'-' can't negate a ulong: 'Huge' is ulong. Cast it: 'Huge|ToLong()'.", Rejected("-Huge", generic).Detail);

    // ── An enum isn't a number (171) ────────────────────────────────────

    public enum Level { Low = 1, High = 5 }

    public enum WideLevel : long { Huge = 9_000_000_000 }

    public class Ranked
    {
        public Level Level { get; set; }
        public Level? MaybeLevel { get; set; }
        public WideLevel Wide { get; set; }
        public decimal Price { get; set; }
        public List<Ranked> Kids { get; set; } = [];
    }

    [Theory]
    [InlineData("Level + 1", "'+' needs numeric operands: 'Level' is Level. For its number, write 'Level|ToInt()'.")]
    [InlineData("2 * Level", "'*' needs numeric operands: 'Level' is Level. For its number, write 'Level|ToInt()'.")]
    [InlineData("Level - Level", "'-' needs numeric operands: 'Level' is Level. For its number, write 'Level|ToInt()'.")]
    [InlineData("Level * Price", "'*' needs numeric operands: 'Level' is Level. For its number, write 'Level|ToInt()'.")]
    [InlineData("MaybeLevel / 2", "'/' needs numeric operands: 'MaybeLevel' is Level?. For its number, write 'MaybeLevel|ToInt()'.")]
    [InlineData("-Level", "'-' needs a numeric operand: 'Level' is Level. For its number, write 'Level|ToInt()'.")]
    [InlineData("Wide + 1", "'+' needs numeric operands: 'Wide' is WideLevel. For its number, write 'Wide|ToLong()'.")]
    [InlineData("Kids|Sum(Level * 2)", "'*' needs numeric operands: 'Level' is Level. For its number, write 'Level|ToInt()'.")]
    public void AnEnum_IsRefusedInArithmetic_WithACast(string text, string detail)
    {
        var generic = Assert.Throws<SelectorParseException>(() => (PropertySelector<Ranked>)text);
        var nonGeneric = Assert.Throws<SelectorParseException>(() =>
            SelectorExpressions.CreateMemberAccess(System.Linq.Expressions.Expression.Parameter(typeof(Ranked), "r"), (PropertySelector)text));

        Assert.Equal((SelectorErrorCode.TypeMismatch, detail), (generic.Code, generic.Detail));
        Assert.Equal((SelectorErrorCode.TypeMismatch, detail), (nonGeneric.Code, nonGeneric.Detail));
    }

    // ── The remainder (173) ─────────────────────────────────────────────

    [Theory]
    [InlineData("Quantity % 4", typeof(int), "3")]
    [InlineData("Quantity % -4", typeof(int), "3")]
    [InlineData("-Quantity % 4", typeof(int), "-3")]
    [InlineData("Quantity%4", typeof(int), "3")]
    [InlineData("Tiny % 7", typeof(int), "4")]
    [InlineData("Unsigned % 3", typeof(uint), "1")]
    [InlineData("Unsigned % Quantity", typeof(long?), "4")]
    [InlineData("Huge % 3", typeof(ulong), "2")]
    [InlineData("Price % 2.5", typeof(decimal), "0.0")]
    [InlineData("Price % Quantity", typeof(decimal?), "3")]
    [InlineData("(Ratio + 7) % 2", typeof(double), "1.5")]
    [InlineData("MaybePrice % 3", typeof(decimal?), "")]
    [InlineData("1 + Quantity % 4 * 2", typeof(int), "7")]
    [InlineData("Quantity * 2 % 4", typeof(int), "2")]
    [InlineData("Quantity * (2 % 4)", typeof(int), "14")]
    [InlineData("20 / Quantity % 4", typeof(int?), "2")]
    [InlineData("Quantity % 2 == 1", typeof(bool), "True")]
    [InlineData("Quantity % Zero", typeof(int?), "")]
    [InlineData("Price % Zero", typeof(decimal?), "")]
    [InlineData("Ratio % Zero", typeof(double?), "")]
    [InlineData("Quantity % 0", typeof(int?), "")]
    [InlineData("(Quantity % Zero)|Coalesce(9)", typeof(int), "9")]
    public void TheRemainder_FollowsCSharp_AndAZeroDivisorGivesNull(string text, Type type, string expected)
    {
        Assert.Equal(type, ((PropertySelector<Item>)text).Type);
        foreach (var generic in new[] { true, false })
        {
            Assert.Equal(type, Build(text, generic).Type);
            Assert.Equal(expected, Convert.ToString(Evaluate(text, generic), System.Globalization.CultureInfo.InvariantCulture));

            var written = Parse(text, generic).ToString();
            Assert.Equal(expected, Convert.ToString(Evaluate(written, generic), System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    [Theory]
    [InlineData("Active % 2", "'%' needs numeric operands: 'Active' is bool.")]
    [InlineData("Price % Ratio", "'%' can't combine decimal and double without losing values: 'Price' is decimal and 'Ratio' is double. Cast the decimal one: 'Price|ToDouble()'.")]
    public void TheRemainder_RefusesWhatTheOtherOperatorsDo(string text, string detail)
    {
        foreach (var generic in new[] { true, false })
            Assert.Equal(detail, Rejected(text, generic).Detail);
    }

    [Theory]
    [InlineData("Numbers|Any($ % 2 == 0)", true)]
    [InlineData("Numbers|All($%2==0)", false)]
    [InlineData("Numbers|Sum($root.Quantity%$)", 4)]
    public void TheRemainder_WorksOnAnElement(string text, object expected)
    {
        foreach (var generic in new[] { true, false })
            Assert.Equal(expected, Evaluate(text, generic));
    }

    [Fact]
    public void APolicy_NamesTheRemainderByItsSymbol()
    {
        var policy = SelectorPolicy.All.ExceptFunctions(f => f.Name == "%");

        Assert.False(policy.TryParse<Item>("Quantity % 2", out _, out var error));
        Assert.Equal((SelectorErrorCode.FunctionNotAvailable, 9), (error.Code, error.Position));
        Assert.True(policy.TryParse<Item>("Quantity / 2", out _, out _));
    }

    [Theory]
    [InlineData("Quantity %")]
    [InlineData("% 2")]
    [InlineData("Quantity % % 2")]
    public void TheRemainder_NeedsBothOperands(string text)
    {
        foreach (var generic in new[] { true, false })
            Assert.Equal(SelectorErrorCode.Syntax, Rejected(text, generic).Code);
    }

    // ── A literal takes the other operand's type (103.4) ────────────────

    [Theory]
    [InlineData("Price * 1.1", typeof(decimal), "11.0")]
    [InlineData("1.1 * Price", typeof(decimal), "11.0")]
    [InlineData("Price + 0.1 + 0.2", typeof(decimal), "10.3")]
    [InlineData("(Price + 1) * 1.5", typeof(decimal), "16.5")]
    [InlineData("Ratio * 2", typeof(double), "1")]
    [InlineData("Quantity * 2.5", typeof(double), "17.5")]
    [InlineData("Unsigned + 1", typeof(uint), "5")]
    [InlineData("Unsigned * -1", typeof(long), "-4")]
    [InlineData("Huge + 1", typeof(ulong), "6")]
    public void ALiteral_TakesTheOtherOperandsType(string text, Type type, string expected)
    {
        Assert.Equal(type, ((PropertySelector<Item>)text).Type);
        foreach (var generic in new[] { true, false })
        {
            Assert.Equal(type, Build(text, generic).Type);
            Assert.Equal(expected, Convert.ToString(Evaluate(text, generic), System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    public void ALiteral_ThatDoesntFit_IsRefusedAtTheLiteral()
    {
        var exception = Assert.Throws<SelectorParseException>(() => (PropertySelector<Item>)"Price * 1e30");

        Assert.Equal("The literal '1e30' doesn't fit in a decimal, the type of the value it's combined with.", exception.Detail);
        Assert.Equal(8, exception.Position);
    }

    [Theory]
    [InlineData("Huge == -1", "-1", "ulong", 8)]
    [InlineData("-1 < Huge", "-1", "ulong", 0)]
    [InlineData("Huge + -1", "-1", "ulong", 7)]
    [InlineData("-1 * Huge", "-1", "ulong", 0)]
    [InlineData("Huge >= -5000000000L", "-5000000000L", "ulong", 8)]
    [InlineData("Price > 1E+30", "1E+30", "decimal", 8)]
    public void ALiteral_ThatDoesntFit_IsRefusedInBothForms(string text, string literal, string type, int position)
    {
        foreach (var generic in new[] { true, false })
        {
            var exception = Rejected(text, generic);

            Assert.Equal(SelectorErrorCode.InvalidLiteral, exception.Code);
            Assert.Contains($"The literal '{literal}' doesn't fit in ", exception.Detail);
            Assert.Contains($" {type}, the type of the value it's combined with.", exception.Detail);
            Assert.Equal((position, literal), (exception.Position, exception.Token));
        }
    }

    [Theory]
    [InlineData("Huge|Switch(-1, 1, 2)", "match 1 ('-1') doesn't fit. The literal '-1' doesn't fit in ")]
    [InlineData("Switch(Huge, 1, 1, -1, 2, 3)", "match 2 ('-1') doesn't fit. The literal '-1' doesn't fit in ")]
    [InlineData("(-1)|Switch(Huge, 1, 2)", "match 1 ('Huge') doesn't fit. The literal '-1' doesn't fit in ")]
    [InlineData("Price|Switch(1E+30, 1, 2)", "match 1 ('1E+30') doesn't fit. The literal '1E+30' doesn't fit in ")]
    public void AMatchOfSwitch_ThatDoesntFit_IsRefusedInBothForms(string text, string detail)
    {
        foreach (var generic in new[] { true, false })
        {
            var exception = Rejected(text, generic);

            Assert.Equal(SelectorErrorCode.InvalidLiteral, exception.Code);
            Assert.StartsWith("Switch: " + detail, exception.Detail);
        }
    }

    [Theory]
    [InlineData("Huge|Switch(1, 1, 2)", typeof(int))]
    [InlineData("Huge|Switch(Quantity, 1, 2)", typeof(int))]
    [InlineData("Unsigned|Switch(-1, 1, 2)", typeof(int))]
    [InlineData("Huge|Switch(5, -1, -2)", typeof(int))]
    [InlineData("Quantity|Switch(2.5, 1, 2)", typeof(int))]
    public void AMatchOfSwitch_ThatFits_IsStillTaken(string text, Type type)
    {
        foreach (var generic in new[] { true, false })
            Assert.Equal(type, Build(text, generic).Type);
    }

    [Theory]
    [InlineData("Huge == Quantity")]
    [InlineData("Huge > 1")]
    [InlineData("Unsigned > -1")]
    public void AComparison_ThatHasAnAnswer_IsStillTaken(string text)
    {
        foreach (var generic in new[] { true, false })
            Assert.Equal(typeof(bool), Build(text, generic).Type);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InACondition_ALiteral_TakesTheOtherOperandsType(bool generic)
        => Assert.Equal(true, Evaluate("Price * 1.1 > 10.5", generic));

    [Fact]
    public void TheTextKeepsTheLiteralAsWritten()
        => Assert.Equal("Price * 1.1", ((PropertySelector<Item>)"Price * 1.1").ToString());

    [Theory]
    [InlineData("MaybePrice|Coalesce(1.5)", typeof(decimal), "1.5")]
    [InlineData("If(Active, Price, 0.5)", typeof(decimal), "10")]
    [InlineData("Switch(Quantity, 7, 0.5, Price)", typeof(decimal), "0.5")]
    [InlineData("Greatest(Price, 20.5)", typeof(decimal), "20.5")]
    [InlineData("Price|Least(0.5)", typeof(decimal), "0.5")]
    public void InFunctions_ALiteral_TakesTheOtherValuesType(string text, Type type, string expected)
    {
        Assert.Equal(type, ((PropertySelector<Item>)text).Type);
        foreach (var generic in new[] { true, false })
        {
            Assert.Equal(type, Build(text, generic).Type);
            Assert.Equal(expected, Convert.ToString(Evaluate(text, generic), System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    [Theory]
    [InlineData("MaybePrice|Coalesce(Ratio)", "Coalesce: the piped value is a decimal and argument 1 is a double, and the two don't combine without losing values. Cast the decimal one with 'ToDouble()'.")]
    [InlineData("If(Active, Price, Ratio)", "If: the value for condition 1 ('Price') is a decimal and the else value ('Ratio') is a double, and the two don't combine without losing values. Cast the decimal one with 'ToDouble()'.")]
    [InlineData("Greatest(Price, Ratio)", "Greatest: the first value is a decimal and the second value is a double, and the two don't combine without losing values. Cast the decimal one with 'ToDouble()'.")]
    public void InFunctions_TwoValuesThatDontCombine_AreRefused(string text, string detail)
        => Assert.Equal(detail, Assert.Throws<SelectorParseException>(() => (PropertySelector<Item>)text).Detail);

    [Fact]
    public void InFunctions_ValuesOfOneType_KeepIt()
    {
        Assert.Equal(typeof(byte), ((PropertySelector<Item>)"If(Active, Tiny, Tiny)").Type);
        Assert.Equal(typeof(short), ((PropertySelector<Item>)"Greatest(Short, Short)").Type);
    }

    // ── Integer division, and division by zero (103.5, 120) ─────────────

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IntegerDivision_StaysWhole(bool generic)
    {
        Assert.Equal(typeof(int), Build("Quantity / 2", generic).Type);
        Assert.Equal(3, Evaluate("Quantity / 2", generic));
    }

    [Theory]
    [InlineData("Price / Quantity", typeof(decimal?))]
    [InlineData("Quantity / Zero", typeof(int?))]
    [InlineData("Ratio / Quantity", typeof(double?))]
    [InlineData("Price / 0", typeof(decimal?))]
    public void ADivisionByAValue_IsNullable(string text, Type type)
    {
        Assert.Equal(type, ((PropertySelector<Item>)text).Type);
        Assert.Equal(type, Build(text, generic: true).Type);
        Assert.Equal(type, Build(text, generic: false).Type);
    }

    [Theory]
    [InlineData("Price / Zero")]
    [InlineData("Quantity / Zero")]
    [InlineData("Ratio / Zero")]
    [InlineData("Price / 0")]
    [InlineData("Price / (Quantity - 7)")]
    public void ADivisionByZero_GivesNull(string text)
    {
        Assert.Null(Evaluate(text, generic: true));
        Assert.Null(Evaluate(text, generic: false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADivisionByAValueThatIsntZero_Divides(bool generic)
        => Assert.Equal(2.5m, Evaluate("Price / Unsigned", generic));
}
