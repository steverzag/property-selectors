using System.Text;

using Microsoft.CodeAnalysis;
using Steverzag.PropertySelectors.Analyzers.Tests.Models;
using static Steverzag.PropertySelectors.Analyzers.Tests.AnalyzerHarness;

namespace Steverzag.PropertySelectors.Analyzers.Tests;

/// <summary>
/// The analyzer against the library itself: an error the analyzer reports must be an exception when the library parses
/// the same text against the same type, and text the library accepts must get no diagnostic at all (no functions are
/// registered in this process, so not even a warning). This is the guard against false positives (decision 162).
/// </summary>
public class AgreementTests
{
    private static readonly string[] Corpus =
    [
        "Id", "Customer.Name", "Customer.Address.City", "Key", "Lines.Quantity", "Lines.Product.Name", "Archived.Quantity",
        "Lines.Count", "Lines|Count", "Lines|Count()", "Customer.Orders.Lines.Quantity", "Priority.Value", "Delivery.City",
        "Delivery.Value.City", "Customer|Name", "Lines|Quantity", "@True", "True", "true", "FALSE", "null", "42", "-5",
        "1e5", "1.5m", "\"text\"", "Total * 2 + Id", "(Total + 1) * 2", "Number == \"A(\"", "Tags|Any($ == \"x\")",
        "If(Total < 10, \"Cheap\", \"Dear\")", "Now()", "Lines|Sum(Quantity * UnitPrice)", "Lines|Where(Returned)|Sum(Quantity)",
        "Lines|Sum(Quantity", "Lines|Sum(Quantity))", "Number == \"open", "Lines||", "Lines|", "|Lines", "Lines| |Sum()",
        "Lines|(Quantity)", "Custmer.Name", "Customer.Nmae", "customer", "Lines.Quantty", "Delivery.Town", "Customer|Nme",
        "Linez|Sum(Quantity)", "Sum", "Count", "@Nope", "Lines|Summ(Quantity)", "Lines|sum(Quantity)", "Total|Discount(5)",
        "Lines|First()|Product", "Lines|First()|Nope", "Nope + 1", "Tags.Length", "Number.Length", "Customer.Address",
        "Lines.Product", "Customer.Orders|Count()", "Lines|OrderBy(Quantity)|First()|Product.Sku", "Paid && Total > 3",
        "Paid || Total > 3", "!Paid", "Total-1", "Total - -1", "Id % 2 == 0", "Id%2", "Lines|Any($.Quantity%2==0)", "Id %", "% 2", "Custmer % 2", "2e-3", "Id|ToText()", "Lines.Quantity|Sum()",
        "$root", "$root.Total", "$root.Nope", "$root|Total", "$root.Lines|Count()", "Lines|Any(Quantity > $root.Total)",
        "Lines|$root", "Lines|Take(2)", "Lines|DistinctBy(Quantity)", "Lines|Select(Quantity * 2)",
        ":name", "$", "$.Id", "Id:", "Customer..Name", ".Id", "Id.", "1Id", "Customer.1Name", "@", "@@Id", "Id Id",
        "Lines|Sum(Quantity)|Round(2)", "(Lines|Count())", "Lines|Count() * (Total", "\"a\"\"b\"", "\"a\"b\"",
    ];

    [Fact]
    public void The_corpus_agrees_with_the_library()
        => AssertAgreement(Corpus);

    [Fact]
    public void Random_text_agrees_with_the_library()
    {
        string[] tokens =
        [
            "Id", "Customer", "Name", "Lines", "Quantity", "Product", "Total", "Priority", "Delivery", "City", "Tags", "Paid",
            "Custmer", "Nme", "Value", "Count", "Sum", "Summ", "First", "Where", "Any", "Round", "If",
            ".", ".", "|", "|", "(", ")", "()", "\"", "\"x\"", ",", " ", "+", "-", "*", "%", "==", "<", "&&", "||", "!",
            "$", ":", "@", "1", "2.5", "e",
        ];

        // A fixed seed, so a failure repeats; change it to explore.
        var random = new Random(162);
        var samples = Enumerable.Range(0, 1500)
            .Select(_ => string.Concat(Enumerable.Range(0, random.Next(1, 9)).Select(_ => tokens[random.Next(tokens.Length)])))
            .Distinct()
            .ToArray();

        AssertAgreement(samples);
    }

    private static void AssertAgreement(string[] texts)
    {
        var source = new StringBuilder();
        for (var i = 0; i < texts.Length; i++)
            source.AppendLine($"PropertySelector<Order> s{i} = {Literal(texts[i])};");

        var byLine = AnalyzeStatements(source.ToString()).ToLookup(r => r.Line);
        const int firstLine = 8;  // where AnalyzeStatements puts the first statement

        var disagreements = new List<string>();
        for (var i = 0; i < texts.Length; i++)
        {
            var reported = byLine[firstLine + i].ToList();
            var thrown = Parse(texts[i]);

            if (thrown is null && reported.Count > 0)
                disagreements.Add($"{texts[i]}: the library accepts it, the analyzer reports {string.Join("; ", reported.Select(r => $"{r.Id} {r.Message}"))}");
            else if (thrown is not null && reported.Any(r => r.Severity == DiagnosticSeverity.Error) && thrown is not SelectorParseException)
                disagreements.Add($"{texts[i]}: the library throws {thrown.GetType().Name}, not a SelectorParseException");
        }

        Assert.True(disagreements.Count == 0, string.Join("\n", disagreements));
    }

    private static Exception? Parse(string text)
    {
        try
        {
            PropertySelector<Order> selector = text;
            GC.KeepAlive(selector);
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
