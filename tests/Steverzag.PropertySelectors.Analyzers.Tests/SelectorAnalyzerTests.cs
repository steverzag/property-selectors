using Microsoft.CodeAnalysis;
using static Steverzag.PropertySelectors.Analyzers.Tests.AnalyzerHarness;

namespace Steverzag.PropertySelectors.Analyzers.Tests;

public class SelectorAnalyzerTests
{
    private static IReadOnlyList<Reported> Generic(string text)
        => AnalyzeStatements($"PropertySelector<Order> s = {Literal(text)};");

    [Theory]
    [InlineData("Id")]
    [InlineData("Customer.Name")]
    [InlineData("Customer.Address.City")]
    [InlineData("Key")]                                  // declared on the base class
    [InlineData("Lines|Sum(Quantity * UnitPrice)")]
    [InlineData("Lines|Where(Returned)|Sum(Quantity)")]
    [InlineData("Lines.Quantity")]                       // a name not on the collection is read on its element
    [InlineData("Lines.Product.Name")]
    [InlineData("Archived.Quantity")]                    // an array's element
    [InlineData("Lines|Count")]                          // List<T>.Count: a pipe part starts on the collection itself
    [InlineData("Customer.Orders.Lines.Quantity")]
    [InlineData("Priority.Value")]
    [InlineData("Delivery.City")]                        // looked through Nullable<Address>
    [InlineData("Customer|Name")]                        // a member after a pipe
    [InlineData("Lines|Quantity")]
    [InlineData("@True")]
    [InlineData("True")]                                 // the literal, not the property
    [InlineData("42")]
    [InlineData("\"text\"")]
    [InlineData("Total * 2 + Id")]
    [InlineData("(Total + 1) * 2")]
    [InlineData("Number == \"A(\"")]                     // a parenthesis inside a string
    [InlineData("Tags|Any($ == \"x\")")]
    [InlineData("If(Total < 10, \"Cheap\", \"Dear\")")]
    [InlineData("Now()")]
    [InlineData("")]
    public void Valid_text_reports_nothing(string text)
        => Assert.Empty(Generic(text));

    [Theory]
    [InlineData("Lines|Sum(Quantity", "(", "Unbalanced parentheses: 1 unclosed '('.")]
    [InlineData("Lines|Sum(Quantity))", ")", "Unbalanced parentheses: unexpected ')'.")]
    [InlineData("Number == \"open", "\"Number == \\\"open\"", "Unterminated string literal: a '\"' is never closed.")]  // escapes: the whole literal
    [InlineData("Lines||", null, null)]                  // '||' is a condition: the arithmetic parser reports it, not this one
    [InlineData("Lines|", "", "Empty part: '|' must sit between two parts.")]
    [InlineData("Lines| |Sum()", " ", "Empty part: '|' must sit between two parts.")]
    [InlineData("Lines|(Quantity)", "(", "A group can only start a selector, not follow '|'.")]
    public void Syntax_errors_are_PSEL001_at_their_position(string text, string? marked, string? message)
    {
        var reported = Generic(text).Where(r => r.Id == "PSEL001").ToList();
        if (message is null)
        {
            Assert.Empty(reported);
            return;
        }

        var single = Assert.Single(reported);
        Assert.Equal(DiagnosticSeverity.Error, single.Severity);
        Assert.Equal("Selector text isn't valid: " + message, single.Message);
        Assert.Equal(marked, single.Marked);
    }

    [Theory]
    [InlineData("Custmer.Name", "Custmer", "Property 'Custmer' was not found on type 'Order'.")]
    [InlineData("Customer.Nmae", "Nmae", "Property 'Nmae' was not found on type 'Customer'.")]
    [InlineData("customer", "customer", "Property 'customer' was not found on type 'Order'. Property names are case-sensitive: 'Customer'.")]
    [InlineData("Lines.Quantty", "Quantty", "Property 'Quantty' was not found on type 'Line'.")]
    [InlineData("Delivery.Town", "Town", "Property 'Town' was not found on type 'Address'.")]
    [InlineData("Customer|Nme", "Nme", "Property 'Nme' was not found on type 'Customer'.")]
    [InlineData("Linez|Sum(Quantity)", "Linez", "Property 'Linez' was not found on type 'Order'.")]
    [InlineData("Sum", "Sum", "Property 'Sum' was not found on type 'Order'. To call the function, write 'Sum()'.")]
    [InlineData("Lines.Count", "Count", "Property 'Count' was not found on type 'Line'. To call the function, write 'Count()'.")]
    [InlineData("Shared", "Shared", "Property 'Shared' was not found on type 'Order'.")]  // static
    [InlineData("Hidden", "Hidden", "Property 'Hidden' was not found on type 'Order'.")]  // internal
    [InlineData("Field", "Field", "Property 'Field' was not found on type 'Order'.")]     // a field
    [InlineData("@Nope", "Nope", "Property 'Nope' was not found on type 'Order'.")]
    public void Unknown_properties_are_PSEL002_on_the_name(string text, string marked, string message)
    {
        var single = Assert.Single(Generic(text));
        Assert.Equal("PSEL002", single.Id);
        Assert.Equal(DiagnosticSeverity.Error, single.Severity);
        Assert.Equal(message, single.Message);
        Assert.Equal(marked, single.Marked);
    }

    [Theory]
    [InlineData("Lines|Summ(Quantity)", "Summ", "'Summ' isn't a known function; did you mean 'Sum'")]
    [InlineData("Lines|sum(Quantity)", "sum", "'sum' isn't a known function; did you mean 'Sum'")]
    [InlineData("Lines|Sum(Quantity|Roud(2))", "Roud", "'Roud' isn't a known function; did you mean 'Round'")]
    public void Unknown_functions_close_to_a_known_one_are_PSEL003_warnings(string text, string marked, string message)
    {
        var single = Assert.Single(Generic(text));
        Assert.Equal("PSEL003", single.Id);
        Assert.Equal(DiagnosticSeverity.Warning, single.Severity);
        Assert.Equal(message, single.Message);
        Assert.Equal(marked, single.Marked);
    }

    [Theory]
    [InlineData("Total|Discount(5)", "Discount")]
    [InlineData("Lines|Count() + Shipping(Total)", "Shipping")]
    public void Other_unknown_functions_are_PSEL004_suggestions(string text, string marked)
    {
        var single = Assert.Single(Generic(text));
        Assert.Equal("PSEL004", single.Id);
        Assert.Equal(DiagnosticSeverity.Info, single.Severity);
        Assert.Equal($"'{marked}' isn't a known function", single.Message);
        Assert.Equal(marked, single.Marked);
    }

    [Fact]
    public void Properties_after_a_function_are_not_checked()
        => Assert.Empty(Generic("Lines|First()|Nope"));

    [Fact]
    public void Arithmetic_text_is_not_checked_for_properties()
        => Assert.Empty(Generic("Nope + 1"));

    [Fact]
    public void Interfaces_include_inherited_interfaces()
    {
        Assert.Empty(AnalyzeStatements("""PropertySelector<IShape> s = "Name";"""));
        Assert.Equal("PSEL002", Assert.Single(AnalyzeStatements("""PropertySelector<IShape> s = "Size";""")).Id);
    }

    [Fact]
    public void A_type_parameter_is_not_checked_for_properties()
        => Assert.Empty(AnalyzeStatements("""PropertySelector<TAny> s = "Anything.At.All";"""));

    [Fact]
    public void The_non_generic_form_checks_syntax_and_functions_only()
    {
        Assert.Empty(AnalyzeStatements("""PropertySelector s = "Nope.Nothing";"""));
        Assert.Equal(["PSEL001"], AnalyzeStatements("""PropertySelector s = "Sum(";""").Select(r => r.Id));
        Assert.Equal(["PSEL003"], AnalyzeStatements("""PropertySelector s = "Lines|Summ()";""").Select(r => r.Id));
    }

    [Fact]
    public void Policy_parse_checks_syntax_only()
    {
        // A policy can add members (WithMembers) and functions (WithFunctions), so neither is known here.
        Assert.Empty(AnalyzeStatements("""var s = SelectorPolicy.All.Parse<Order>("Visits|Custom()");"""));
        Assert.Single(AnalyzeStatements("""var s = SelectorPolicy.All.Parse<Order, int>("Lines|Sum(");"""));
        var single = Assert.Single(AnalyzeStatements("""var s = SelectorPolicy.All.Parse<Order>("Lines|Sum(");"""));
        Assert.Equal("PSEL001", single.Id);
        Assert.Equal("(", single.Marked);
    }

    [Fact]
    public void Constants_are_checked_and_reported_on_the_expression()
    {
        var reported = Analyze("""
            using Steverzag.PropertySelectors;
            using Steverzag.PropertySelectors.Analyzers.Tests.Models;

            public static class Sample
            {
                private const string Path = "Custmer.Name";
                public static PropertySelector<Order> Selector() => Path;
            }
            """);

        var single = Assert.Single(reported);
        Assert.Equal("PSEL002", single.Id);
        Assert.Equal("Path", single.Marked);
    }

    [Fact]
    public void Arguments_and_returns_are_checked()
    {
        var reported = Analyze("""
            using Steverzag.PropertySelectors;
            using Steverzag.PropertySelectors.Analyzers.Tests.Models;

            public static class Sample
            {
                public static void Use(PropertySelector<Order> selector) { }
                public static void Run() => Use("Custmer");
            }
            """);

        Assert.Equal("Custmer", Assert.Single(reported).Marked);
    }

    [Fact]
    public void Text_with_escape_sequences_is_reported_on_the_whole_literal()
    {
        var single = Assert.Single(AnalyzeStatements("""PropertySelector<Order> s = "Number == \"open";"""));
        Assert.Equal("""
            "Number == \"open"
            """, single.Marked);
    }

    [Fact]
    public void Verbatim_strings_are_reported_on_the_whole_literal()
    {
        var single = Assert.Single(AnalyzeStatements("""PropertySelector<Order> s = @"Custmer";"""));
        Assert.Equal("""@"Custmer" """.TrimEnd(), single.Marked);
    }

    [Fact]
    public void Text_that_is_not_constant_is_not_checked()
        => Assert.Empty(AnalyzeStatements("""var text = "Custmer"; PropertySelector<Order> s = text;"""));

    [Fact]
    public void Code_without_the_library_types_is_left_alone()
        => Assert.Empty(Analyze("""public static class Sample { public static string Run() => "Lines|Sum("; }"""));
}
