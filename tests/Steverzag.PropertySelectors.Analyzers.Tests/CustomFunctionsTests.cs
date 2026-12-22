using static Steverzag.PropertySelectors.Analyzers.Tests.AnalyzerHarness;

namespace Steverzag.PropertySelectors.Analyzers.Tests;

public class CustomFunctionsTests
{
    private static readonly Dictionary<string, string> Listed = new() { ["propertyselectors.functions"] = "Discount, Taxes;Margin" };

    [Fact]
    public void A_function_declared_in_this_project_is_known()
    {
        var reported = Analyze("""
            using Steverzag.PropertySelectors;
            using Steverzag.PropertySelectors.Registration;
            using Steverzag.PropertySelectors.Analyzers.Tests.Models;

            [SelectorToken("Discount")]
            public class DiscountFunction { }

            public static class Outer
            {
                [SelectorToken("Nested")]
                public class NestedFunction { }
            }

            public static class Sample
            {
                public static PropertySelector<Order> A() => "Total|Discount(5)";
                public static PropertySelector<Order> B() => "Total|Nested()";
            }
            """);

        Assert.Empty(reported);
    }

    [Fact]
    public void A_function_declared_in_a_referenced_library_is_known()
        => Assert.Empty(AnalyzeStatements("""PropertySelector<Order> s = "Total|Clamp(0, 10)";"""));

    [Fact]
    public void Functions_listed_in_editorconfig_are_known()
        => Assert.Empty(AnalyzeStatements("""
            PropertySelector<Order> a = "Total|Discount(5)";
            PropertySelector<Order> b = "Taxes(Total) + Margin(Total)";
            """, Listed));

    [Fact]
    public void Names_are_case_sensitive_and_suggested()
    {
        var single = Assert.Single(AnalyzeStatements("""PropertySelector<Order> s = "Total|discount(5)";""", Listed));
        Assert.Equal("PSEL003", single.Id);
        Assert.Equal("'discount' isn't a known function; did you mean 'Discount'", single.Message);
    }

    [Fact]
    public void A_typo_of_a_declared_function_is_suggested()
    {
        var single = Assert.Single(AnalyzeStatements("""PropertySelector<Order> s = "Total|Clmap(0, 10)";"""));
        Assert.Equal("'Clmap' isn't a known function; did you mean 'Clamp'", single.Message);
    }

    [Fact]
    public void Other_functions_are_still_suggested()
    {
        var single = Assert.Single(AnalyzeStatements("""PropertySelector<Order> s = "Total|Rebate(5)";""", Listed));
        Assert.Equal("PSEL004", single.Id);
        Assert.Equal("'Rebate' isn't a known function", single.Message);
    }

    [Fact]
    public void A_custom_function_close_to_a_built_in_warns_until_it_is_listed()
    {
        const string Statement = """PropertySelector<Order> s = "Total|Rounds(2)";""";
        Assert.Equal("PSEL003", Assert.Single(AnalyzeStatements(Statement)).Id);
        Assert.Empty(AnalyzeStatements(Statement, new Dictionary<string, string> { ["propertyselectors.functions"] = "Rounds" }));
    }
}
