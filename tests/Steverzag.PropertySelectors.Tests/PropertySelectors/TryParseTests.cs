using System.Linq.Expressions;
using System.Text.Json;
using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.Tests;

/// <summary><c>SelectorPolicy.TryParse</c>, <see cref="SelectorError"/> and <see cref="SelectorErrorCode"/> (decision 170).</summary>
public class TryParseTests
{
    public enum Status { Open, Paid }

    public class Line
    {
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }

    public class Order
    {
        public int Id { get; set; }
        public ulong Big { get; set; }
        public string Name { get; set; } = "";
        public bool? Flagged { get; set; }
        public Guid Code { get; set; }
        public Status Status { get; set; }
        public DateTime Created { get; set; }
        public List<Line> Lines { get; set; } = [];
        public Order? Parent { get; set; }
    }

    [Theory]
    [InlineData("Lines|Sum(Quantity * Price)", typeof(decimal))]
    [InlineData("Name", typeof(string))]
    [InlineData("Status == \"Paid\"", typeof(bool))]
    public void AValidSelector_IsParsed(string text, Type type)
    {
        Assert.True(SelectorPolicy.All.TryParse<Order>(text, out var selector, out var error));

        Assert.Null(error);
        Assert.Equal(type, selector.Type);
        Assert.Equal(SelectorPolicy.All.Parse<Order>(text).ToString(), selector.ToString());
    }

    [Theory]
    [InlineData("Lines|Sum(Quantity * Missing)")]
    [InlineData("Id +")]
    [InlineData("Name|Nope()")]
    [InlineData("Name|Sqrt()")]
    public void AnInvalidSelector_GivesWhatTheExceptionSays(string text)
    {
        var exception = Assert.Throws<SelectorParseException>(() => SelectorPolicy.All.Parse<Order>(text));

        Assert.False(SelectorPolicy.All.TryParse<Order>(text, out var selector, out var error));

        Assert.Null(selector);
        Assert.Equal(exception.Code, error.Code);
        Assert.Equal(exception.Detail, error.Detail);
        Assert.Equal(exception.Selector, error.Selector);
        Assert.Equal(exception.Position, error.Position);
        Assert.Equal(exception.Token, error.Token);
        Assert.Equal(exception.Message, error.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void NoText_IsAnError(string? text)
    {
        Assert.False(SelectorPolicy.All.TryParse<Order>(text, out var selector, out var error));

        Assert.Null(selector);
        Assert.Equal(SelectorErrorCode.Syntax, error.Code);
        Assert.Equal("The selector is empty.", error.Detail);
    }

    public static TheoryData<string, SelectorErrorCode> Codes => new()
    {
        { " ", SelectorErrorCode.Syntax },
        { "Id +", SelectorErrorCode.Syntax },
        { "Id Id", SelectorErrorCode.Syntax },
        { "Id * 2 3", SelectorErrorCode.Syntax },
        { "(Id", SelectorErrorCode.Syntax },
        { "Id)", SelectorErrorCode.Syntax },
        { "Name| |Trim()", SelectorErrorCode.Syntax },
        { "\"open", SelectorErrorCode.Syntax },
        { "Greatest(Id,,1)", SelectorErrorCode.Syntax },
        { "Id = 1", SelectorErrorCode.Syntax },
        { "1 < Id < 3", SelectorErrorCode.Syntax },
        { "$", SelectorErrorCode.Syntax },
        { "Id|$root", SelectorErrorCode.Syntax },
        { "Id|1", SelectorErrorCode.Syntax },
        { "Lines.First()", SelectorErrorCode.Syntax },
        { "Id#", SelectorErrorCode.Syntax },
        { "Name|Now()", SelectorErrorCode.Syntax },
        { "Missing", SelectorErrorCode.UnknownProperty },
        { "Lines|Any(Quantity > 1 && Missing > 2)", SelectorErrorCode.UnknownProperty },
        { "Lines|Sum(Round(Missing))", SelectorErrorCode.UnknownProperty },
        { "Name|Nope()", SelectorErrorCode.UnknownFunction },
        { "Id + Greatest(1, Nope(2))", SelectorErrorCode.UnknownFunction },
        { ":total", SelectorErrorCode.UnknownName },
        { "1.", SelectorErrorCode.InvalidLiteral },
        { "DateTime(\"soon\")", SelectorErrorCode.InvalidLiteral },
        { "DateTimeOffset(\"2026-01-01\")", SelectorErrorCode.InvalidLiteral },
        { "Status == \"Nope\"", SelectorErrorCode.InvalidLiteral },
        { "Code == \"abc\"", SelectorErrorCode.InvalidLiteral },
        { "Status|In(\"Nope\")", SelectorErrorCode.InvalidLiteral },
        { "Status|Switch(\"Nope\", 1, 2)", SelectorErrorCode.InvalidLiteral },
        { "99999999999999999999999", SelectorErrorCode.InvalidLiteral },
        { "1e999", SelectorErrorCode.InvalidLiteral },
        { "1e3L", SelectorErrorCode.InvalidLiteral },
        { "Lines|Take(-1)", SelectorErrorCode.InvalidLiteral },
        { "1.5|Round(99)", SelectorErrorCode.InvalidLiteral },
        { "Name|Substring(1, 2, 3)", SelectorErrorCode.ArgumentCount },
        { "Lines|First(1)", SelectorErrorCode.ArgumentCount },
        { "Greatest()", SelectorErrorCode.ArgumentCount },
        { "Coalesce(Flagged, true)", SelectorErrorCode.TypeMismatch },
        { "Name|Sqrt()", SelectorErrorCode.TypeMismatch },
        { "Name + 1", SelectorErrorCode.TypeMismatch },
        { "Id == Name", SelectorErrorCode.TypeMismatch },
        { "Code > \"abc\"", SelectorErrorCode.TypeMismatch },
        { "Id > null", SelectorErrorCode.TypeMismatch },
        { "Id && true", SelectorErrorCode.TypeMismatch },
        { "Lines|Where(Quantity)", SelectorErrorCode.TypeMismatch },
        { "Id|Coalesce(0)", SelectorErrorCode.TypeMismatch },
        { "If(Id > 1, 1, Name)", SelectorErrorCode.TypeMismatch },
        { "Name|Count()", SelectorErrorCode.TypeMismatch },
        { "Id|In(Name)", SelectorErrorCode.TypeMismatch },
        { new string('a', SelectorLimits.MaxLength + 1), SelectorErrorCode.TooLong },
        { string.Concat(Enumerable.Repeat("Sqrt(", 40)) + "Id" + new string(')', 40), SelectorErrorCode.TooDeep },
    };

    [Theory]
    [MemberData(nameof(Codes))]
    public void EachError_HasItsCode_InBothForms(string text, SelectorErrorCode code)
    {
        Assert.False(SelectorPolicy.All.TryParse<Order>(text, out _, out var error));
        Assert.Equal(code, error.Code);

        var nonGeneric = Assert.Throws<SelectorParseException>(() =>
            SelectorExpressions.CreateMemberAccess(Expression.Parameter(typeof(Order), "o"), (PropertySelector)text));
        Assert.Equal(code, nonGeneric.Code);
    }

    [Fact]
    public void ANumberThatDoesntFitTheOtherSide_IsAnInvalidLiteral()
    {
        Assert.False(SelectorPolicy.All.TryParse<Order>("Big == -1", out _, out var error));
        Assert.Equal(SelectorErrorCode.InvalidLiteral, error.Code);
    }

    [Fact]
    public void AHiddenMember_CantBeToldFromAMissingOne()
    {
        var policy = SelectorPolicy.All.Hide<Line>(l => l.Price);

        Assert.False(policy.TryParse<Order>("Lines|Sum(Price)", out _, out var hidden));
        Assert.False(policy.TryParse<Order>("Lines|Sum(Other)", out _, out var missing));

        Assert.Equal(SelectorErrorCode.UnknownProperty, hidden.Code);
        Assert.Equal(missing.Code, hidden.Code);
        Assert.Equal(missing.Detail.Replace("Other", "Price"), hidden.Detail);
        Assert.DoesNotContain("allowed", JsonSerializer.Serialize(hidden));
    }

    [Fact]
    public void WhatExistsButIsntAllowed_SaysSo()
    {
        var policy = SelectorPolicy.All.ExceptFunctions(f => f.Name is "Sum" or "*");
        Assert.False(policy.TryParse<Order>("Lines|Sum(Quantity)", out _, out var function));
        Assert.Equal(SelectorErrorCode.FunctionNotAvailable, function.Code);
        Assert.False(policy.TryParse<Order>("Id * 2", out _, out var @operator));
        Assert.Equal(SelectorErrorCode.FunctionNotAvailable, @operator.Code);

        var members = SelectorPolicy.All.WithMembers(SelectorMembers.Empty.AddUnavailable<Order, Line>("Visits", "Visits live elsewhere."));
        Assert.False(members.TryParse<Order>("Visits", out _, out var member));
        Assert.Equal(SelectorErrorCode.PropertyNotAvailable, member.Code);
        Assert.Equal("Visits live elsewhere.", member.Detail);
    }

    [Fact]
    public void Names_AreResolved()
    {
        var names = SelectorNames.Empty.AddValue("total", 5);

        Assert.True(SelectorPolicy.All.TryParse<Order>("Id / :total", names, out var selector, out _));
        Assert.Equal("Id / :total", selector.ToString());
        Assert.False(SelectorPolicy.All.TryParse<Order>("Id / :other", names, out _, out var error));
        Assert.Equal(SelectorErrorCode.UnknownName, error.Code);
        Assert.Equal(5, error.Position);
    }

    [Fact]
    public void TheAppsMistakes_StillThrow()
    {
        Assert.Throws<ArgumentNullException>(() => SelectorPolicy.All.TryParse<Order>("Id", null!, out _, out _));
        Assert.Throws<ArgumentNullException>(() => SelectorPolicy.All.TryParse<Order>("Id", SelectorNames.Empty, out _, out _, (FunctionSet[])null!));
        Assert.Throws<InvalidTimeZoneException>(() =>
            SelectorPolicy.All.Except((Func<MemberContext, bool>)(_ => throw new InvalidTimeZoneException())).TryParse<Order>("Id", out _, out _));
    }

    [Fact]
    public void AnError_IsWrittenAsJson_WithTheNameOfItsCode()
    {
        Assert.False(SelectorPolicy.All.TryParse<Order>("Missing", out _, out var error));

        Assert.Equal(
            """{"Code":"UnknownProperty","Detail":"Property \u0027Missing\u0027 was not found on type \u0027Order\u0027.","Selector":"Missing","Position":0,"Token":"Missing"}""",
            JsonSerializer.Serialize(error));
    }

    [Fact]
    public void AnExceptionAnAppMakes_CanCarryACode()
    {
        Assert.Equal(SelectorErrorCode.Other, new SelectorParseException("Wrong.", "Id").Code);
        Assert.Equal(SelectorErrorCode.TypeMismatch, new SelectorParseException("Wrong.", "Id") { Code = SelectorErrorCode.TypeMismatch }.Code);
    }
}
