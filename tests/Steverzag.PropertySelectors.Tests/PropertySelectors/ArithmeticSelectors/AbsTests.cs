using System.Linq.Expressions;
using Steverzag.PropertySelectors.Metadata;
using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.Tests.ArithmeticSelectors;

/// <summary><c>Abs()</c>: a number without its sign, of the type C#'s <c>Math.Abs</c> gives (decision 172).</summary>
public class AbsTests
{
    public enum Level { Low }

    public class Entry
    {
        public sbyte Signed { get; set; } = -5;
        public short Small { get; set; } = -5;
        public int Quantity { get; set; } = -5;
        public long Views { get; set; } = -5;
        public float Ratio { get; set; } = -2.5f;
        public double Score { get; set; } = -2.5;
        public decimal Balance { get; set; } = -12345678901234567.89m;
        public byte Tiny { get; set; } = 200;
        public ushort Port { get; set; } = 60000;
        public uint Unsigned { get; set; } = 4_000_000_000;
        public ulong Huge { get; set; } = ulong.MaxValue;
        public int? Maybe { get; set; }
        public ulong? MaybeHuge { get; set; }
        public int Lowest { get; set; } = int.MinValue;
        public string Name { get; set; } = "";
        public Level Level { get; set; }
        public List<Entry> Entries { get; set; } = [];
    }

    private static object? Evaluate(string text, bool generic, Entry entry)
    {
        PropertySelector selector = generic ? (PropertySelector<Entry>)text : (PropertySelector)text;
        var parameter = Expression.Parameter(typeof(Entry), "e");
        var body = SelectorExpressions.CreateMemberAccess(parameter, selector);
        if (generic) Assert.Equal(body.Type, selector.Type);
        return Expression.Lambda(Expression.Convert(body, typeof(object)), parameter).Compile().DynamicInvoke(entry);
    }

    public static TheoryData<string, object?, Type> Values => new()
    {
        { "Signed|Abs()", (sbyte)5, typeof(sbyte) },
        { "Small|Abs()", (short)5, typeof(short) },
        { "Quantity|Abs()", 5, typeof(int) },
        { "Views|Abs()", 5L, typeof(long) },
        { "Ratio|Abs()", 2.5f, typeof(float) },
        { "Score|Abs()", 2.5, typeof(double) },
        { "Balance|Abs()", 12345678901234567.89m, typeof(decimal) },
        { "Tiny|Abs()", (short)200, typeof(short) },
        { "Port|Abs()", 60000, typeof(int) },
        { "Unsigned|Abs()", 4_000_000_000L, typeof(long) },
        { "Huge|Abs()", ulong.MaxValue, typeof(ulong) },
        { "Maybe|Abs()", null, typeof(int?) },
        { "MaybeHuge|Abs()", null, typeof(ulong?) },
        { "Abs(Quantity)", 5, typeof(int) },
        { "Abs(Quantity - 10) + 1", 16, typeof(int) },
        { "(-7)|Abs()", 7, typeof(int) },
        { "-7|Abs()", -7, typeof(int) },
        { "Abs(-1.5m)", 1.5m, typeof(decimal) },
        { "Quantity|Abs() > 4", true, typeof(bool) },
        { "Entries|Sum(Quantity|Abs())", 12, typeof(int) },
        { "Entries|OrderByDescending(Quantity|Abs())|First()|Quantity", -9, typeof(int?) },
    };

    [Theory]
    [MemberData(nameof(Values))]
    public void Abs_KeepsTheType_InBothForms(string text, object? expected, Type type)
    {
        var entry = new Entry { Entries = [new() { Quantity = 3 }, new() { Quantity = -9 }] };

        Assert.Equal(type, ((PropertySelector)(PropertySelector<Entry>)text).Type);
        Assert.Equal(expected, Evaluate(text, generic: true, entry));
        Assert.Equal(expected, Evaluate(text, generic: false, entry));
    }

    [Fact]
    public void ANullableValue_ThatIsSet_LosesItsSign()
    {
        Assert.Equal(4, Evaluate("Maybe|Abs()", generic: true, new Entry { Maybe = -4 }));
        Assert.Equal(4ul, Evaluate("MaybeHuge|Abs()", generic: false, new Entry { MaybeHuge = 4 }));
    }

    [Fact]
    public void TheLowestValue_Throws_AsInCSharp()
    {
        var exception = Assert.Throws<System.Reflection.TargetInvocationException>(() => Evaluate("Lowest|Abs()", generic: true, new Entry()));
        Assert.IsType<OverflowException>(exception.InnerException);
    }

    [Theory]
    [InlineData("Name|Abs()", SelectorErrorCode.TypeMismatch)]
    [InlineData("Level|Abs()", SelectorErrorCode.TypeMismatch)]
    [InlineData("Entries|Abs()", SelectorErrorCode.TypeMismatch)]
    [InlineData("Quantity|Abs(1)", SelectorErrorCode.ArgumentCount)]
    [InlineData("Abs()", SelectorErrorCode.ArgumentCount)]
    public void WhatIsntANumber_IsRefused(string text, SelectorErrorCode code)
    {
        Assert.False(SelectorPolicy.All.TryParse<Entry>(text, out _, out var error));
        Assert.Equal(code, error.Code);
        Assert.Equal(code, Assert.Throws<SelectorParseException>(() => Evaluate(text, generic: false, new Entry())).Code);
    }

    [Fact]
    public void Abs_IsInTheCatalog_AsMath()
    {
        Assert.Equal(FunctionCategory.Math, FunctionCatalog.Find("Abs")!.Category);
        Assert.Contains(FunctionCatalog.After(typeof(decimal?)), f => f.Function.Name == "Abs");
        Assert.DoesNotContain(FunctionCatalog.After(typeof(Level)), f => f.Function.Name == "Abs");
    }
}
