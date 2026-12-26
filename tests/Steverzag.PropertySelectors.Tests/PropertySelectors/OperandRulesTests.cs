using System.Linq.Expressions;

namespace Steverzag.PropertySelectors.Tests;

/// <summary>
/// The type each operator works in, the error of a refused pair, and the text of nested operators. The first mutation run
/// (decision 182) found that no other test noticed when these changed.
/// </summary>
public class OperandRulesTests
{
    [Flags]
    public enum Access { None = 0, Read = 1, Write = 2 }

    public enum Status { Open = 1, Closed = 2 }

    public class Row
    {
        public sbyte SByte { get; set; } = -1;
        public byte Byte { get; set; } = 1;
        public short Short { get; set; } = 2;
        public int Int { get; set; } = 3;
        public uint UInt { get; set; } = 3;
        public uint? MaybeUInt { get; set; } = 3;
        public int? MaybeInt { get; set; }
        public long Long { get; set; } = 4;
        public long? MaybeLong { get; set; }
        public ulong ULong { get; set; } = 5;
        public decimal Price { get; set; } = 10.5m;
        public decimal? MaybePrice { get; set; }
        public double Score { get; set; } = 10.5;
        public double? MaybeScore { get; set; }
        public decimal[] Prices { get; set; } = [1m, 10.5m];
        public double?[] MaybeScores { get; set; } = [null, 10.5];
        public int?[] MaybeInts { get; set; } = [null, 3];
        public bool Paid { get; set; } = true;
        public bool Flagged { get; set; }
        public Access Access { get; set; } = Access.Read | Access.Write;
        public Status Status { get; set; } = Status.Closed;
        public Status? MaybeStatus { get; set; }
        public DateTimeOffset? MaybeAt { get; set; }
    }

    private static readonly SelectorNames Names = SelectorNames.Empty
        .AddValue("doubles", new[] { 10.5, 1e30 }).AddValue("double", 10.5).AddValue("large", 1e30);

    private static readonly ParameterExpression Root = Expression.Parameter(typeof(Row), "r");

    private static Expression[] Bodies(string text) =>
    [
        SelectorExpressions.CreateMemberAccess(Root, Names.Parse<Row>(text)),
        SelectorExpressions.CreateMemberAccess(Root, ((PropertySelector)text).ToGeneric<Row>(Names)),
    ];

    private static object? Run(Expression body, Row? row = null) => Expression.Lambda(body, Root).Compile().DynamicInvoke(row ?? new Row());

    [Theory]
    [InlineData("Byte < Short", typeof(short))]
    [InlineData("Short < Int", typeof(int))]
    [InlineData("SByte < Byte", typeof(int))]
    [InlineData("Int == UInt", typeof(long))]
    [InlineData("UInt == Int", typeof(long))]
    [InlineData("Int == MaybeUInt", typeof(long?))]
    [InlineData("UInt < Long", typeof(long))]
    [InlineData("Long < ULong", typeof(decimal))]
    [InlineData("Int < Price", typeof(decimal))]
    [InlineData("Int < Score", typeof(double))]
    [InlineData("Price < MaybeScore", typeof(double?))]
    public void AComparison_WorksInTheTypeThatHoldsBothSides(string text, Type type)
        => Assert.All(Bodies(text), body =>
        {
            var comparison = Assert.IsAssignableFrom<BinaryExpression>(body);
            Assert.Equal(type, comparison.Left.Type);
            Assert.Equal(type, comparison.Right.Type);
        });

    [Theory]
    [InlineData("Price|In(:doubles)", typeof(decimal), true)]
    [InlineData("MaybePrice|In(:doubles)", typeof(decimal?), false)]
    [InlineData(":double|In(Prices)", typeof(decimal), true)]
    [InlineData(":large|In(Prices)", typeof(double), false)]
    [InlineData("Score|In(Prices)", typeof(double), true)]
    [InlineData("Price|In(MaybeScores)", typeof(double?), true)]
    [InlineData("Int|In(MaybeInts)", typeof(int?), true)]
    [InlineData("MaybeInt|In(MaybeInts)", typeof(int?), true)]
    public void In_ComparesInTheTypeOfEquality(string text, Type type, bool expected)
        => Assert.All(Bodies(text), body =>
        {
            var contains = Calls.In(body).Single(call => call.Method.Name == "Contains");
            Assert.Equal(type, contains.Method.GetGenericArguments().Single());
            Assert.Equal(expected, Run(body));
        });

    private sealed class Calls : ExpressionVisitor
    {
        private readonly List<MethodCallExpression> _calls = [];

        internal static List<MethodCallExpression> In(Expression body)
        {
            var visitor = new Calls();
            visitor.Visit(body);
            return visitor._calls;
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            _calls.Add(node);
            return base.VisitMethodCall(node);
        }
    }

    [Theory]
    [InlineData("ULong + Int", "Cast the ulong one: 'ULong|ToLong()'.")]
    [InlineData("Int + ULong", "Cast the ulong one: 'ULong|ToLong()'.")]
    [InlineData("Price * Score", "Cast the decimal one: 'Price|ToDouble()'.")]
    [InlineData("Score * Price", "Cast the decimal one: 'Price|ToDouble()'.")]
    [InlineData("MaybeScore * MaybePrice", "Cast the decimal one: 'MaybePrice|ToDouble()'.")]
    [InlineData("MaybeInt + ULong", "'+' can't combine int and ulong without losing values: 'MaybeInt' is int? and 'ULong' is ulong.")]
    [InlineData("Greatest(Int, ULong)", "Greatest: the first value is an int and the second value is an ulong, and the two don't combine without losing values. Cast the ulong one with 'ToLong()'.")]
    [InlineData("Least(Price, Score)", "Least: the first value is a decimal and the second value is a double, and the two don't combine without losing values. Cast the decimal one with 'ToDouble()'.")]
    public void ARefusedPair_NamesTheSideToCast(string text, string detail)
    {
        Assert.Contains(detail, Assert.Throws<SelectorParseException>(() => (PropertySelector<Row>)text).Detail);
        Assert.Contains(detail, Assert.Throws<SelectorParseException>(() => SelectorExpressions.CreateMemberAccess(Root, (PropertySelector)text)).Detail);
    }

    [Theory]
    [InlineData("Price + null > 3")]
    [InlineData("null + Price > 3")]
    public void InsideACondition_NullIsRefusedOnEitherSideOfArithmetic(string text)
    {
        foreach (var parse in new Action[] { () => _ = (PropertySelector<Row>)text, () => _ = (PropertySelector)text })
        {
            var exception = Assert.Throws<SelectorParseException>(parse);
            Assert.Equal(SelectorErrorCode.TypeMismatch, exception.Code);
            Assert.Contains("'null' can only be", exception.Detail);
        }
    }

    [Theory]
    [InlineData("-(5000000000)", -5000000000L)]
    [InlineData("-(2.5m)", "-2.5")]
    [InlineData("-(2.5)", -2.5)]
    [InlineData("-(3)", -3)]
    [InlineData("-(-Int)", 3)]
    public void ANegatedValueInParentheses_IsItsNegative(string text, object expected)
    {
        if (expected is string number)
            expected = decimal.Parse(number, System.Globalization.CultureInfo.InvariantCulture);
        Assert.All(Bodies(text), body => Assert.Equal(expected, Run(body)));
    }

    [Theory]
    [InlineData("-Short", typeof(int))]
    [InlineData("-Int", typeof(int))]
    [InlineData("-UInt", typeof(long))]
    [InlineData("-MaybeUInt", typeof(long?))]
    [InlineData("-Long", typeof(long))]
    [InlineData("-MaybeLong", typeof(long?))]
    [InlineData("-Price", typeof(decimal))]
    [InlineData("-MaybePrice", typeof(decimal?))]
    [InlineData("-Score", typeof(double))]
    public void Negation_KeepsTheTypeCSharpGives(string text, Type type)
    {
        Assert.Equal(type, ((PropertySelector<Row>)text).Type);
        Assert.All(Bodies(text), body => Assert.Equal(type, body.Type));
        Assert.Equal(-10.5m, Run(Bodies("-Price")[0]));
        Assert.Equal(-5000000000L, Run(Bodies("-MaybeLong")[1], new Row { MaybeLong = 5000000000L }));
    }

    [Theory]
    [InlineData("-(-Int)")]
    [InlineData("!(!Paid)")]
    [InlineData("!(Paid && Flagged)")]
    [InlineData("(Paid && Flagged)|If(\"both\", \"no\")")]
    [InlineData("(Int > 2)|If(\"more\", \"less\")")]
    [InlineData("(Int + 1)|Greatest(2)")]
    public void NestedOperators_ParseBackToTheSameValue(string text)
    {
        foreach (var selector in new[] { (PropertySelector<Row>)text, (PropertySelector)text })
        {
            var written = selector.ToString();
            Assert.Equal(Run(Bodies(text)[0]), Run(Bodies(written)[0]));
            Assert.Equal(written, ((PropertySelector<Row>)written).ToString());
        }
    }

    [Theory]
    [InlineData("Access == \"Read, Write\"", true)]
    [InlineData("Access == \"Read\"", false)]
    public void FlagsText_IsReadAsACombination(string text, bool expected)
        => Assert.All(Bodies(text), body => Assert.Equal(expected, Run(body)));

    [Theory]
    [InlineData("Access == \"Read, Bogus\"")]
    [InlineData("Access == \"read\"")]
    [InlineData("Status == \"Open, Closed\"")]
    public void EnumText_WithANameThatIsNotDeclared_IsAnInvalidLiteral(string text)
    {
        Assert.Equal(SelectorErrorCode.InvalidLiteral, Assert.Throws<SelectorParseException>(() => (PropertySelector<Row>)text).Code);
        Assert.Equal(SelectorErrorCode.InvalidLiteral, Assert.Throws<SelectorParseException>(() => SelectorExpressions.CreateMemberAccess(Root, (PropertySelector)text)).Code);
    }

    [Theory]
    [InlineData("MaybeStatus < \"Closed\"")]
    [InlineData("MaybeStatus >= \"Open\"")]
    [InlineData("Status < MaybeStatus")]
    public void AnOrderedComparisonWithANullEnum_IsFalse(string text)
        => Assert.All(Bodies(text), body => Assert.Equal(false, Run(body)));

    [Theory]
    [InlineData("null == MaybeInt", true)]
    [InlineData("null != MaybeInt", false)]
    [InlineData("MaybeInt == null", true)]
    public void Null_ComparesFromEitherSide(string text, bool expected)
        => Assert.All(Bodies(text), body => Assert.Equal(expected, Run(body)));

    [Theory]
    [InlineData("null == null")]
    [InlineData("null < MaybeInt")]
    [InlineData("Int == null")]
    [InlineData("null == Int")]
    public void ANullComparisonThatMeansNothing_IsRefused(string text)
    {
        Assert.Throws<SelectorParseException>(() => (PropertySelector<Row>)text);
        Assert.Throws<SelectorParseException>(() => SelectorExpressions.CreateMemberAccess(Root, (PropertySelector)text));
    }

    [Fact]
    public void ANullableDateTimeOffset_IsAlsoToldToTakeItsDate()
        => Assert.Contains(".Date|ToDateOnly()", Assert.Throws<SelectorParseException>(() => (PropertySelector<Row>)"MaybeAt|ToDateOnly()").Detail);

    [Theory]
    [InlineData("2e")]
    [InlineData("2e+")]
    [InlineData("Int + 2e-")]
    public void AnExponentWithoutDigits_IsASyntaxError(string text)
    {
        Assert.Throws<SelectorParseException>(() => (PropertySelector<Row>)text);
        Assert.Throws<SelectorParseException>(() => (PropertySelector)text);
    }
}
