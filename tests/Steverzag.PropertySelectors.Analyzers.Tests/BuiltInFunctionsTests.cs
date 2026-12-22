using Steverzag.PropertySelectors.Metadata;

namespace Steverzag.PropertySelectors.Analyzers.Tests;

public class BuiltInFunctionsTests
{
    [Fact]
    public void The_analyzer_knows_every_built_in_function_and_no_other()
    {
        var library = FunctionCatalog.All.Where(f => f.IsBuiltIn).Select(f => f.Name).Order(StringComparer.Ordinal);
        Assert.Equal(library, BuiltInFunctions.Names.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("Summ", "Sum")]
    [InlineData("average", "Average")]
    [InlineData("Roud", "Round")]
    [InlineData("OrderByDesc", null)]     // five edits
    [InlineData("Zz", null)]
    public void Closest_suggests_one_name_within_two_edits(string name, string? expected)
        => Assert.Equal(expected, BuiltInFunctions.Closest(name));
}
