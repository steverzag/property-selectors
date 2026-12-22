using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Steverzag.PropertySelectors.Analyzers.Tests.Models;

namespace Steverzag.PropertySelectors.Analyzers.Tests;

/// <summary>A reported diagnostic, with the source text it points at.</summary>
public sealed record Reported(string Id, DiagnosticSeverity Severity, string Message, string Marked, int Line);

/// <summary>Compiles C# against the library and the test models, then runs <see cref="SelectorAnalyzer"/> on it.</summary>
public static class AnalyzerHarness
{
    private static readonly ImmutableArray<MetadataReference> References = BuildReferences();

    private static ImmutableArray<MetadataReference> BuildReferences()
    {
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        return
        [
            .. platform.Select(path => MetadataReference.CreateFromFile(path)),
            MetadataReference.CreateFromFile(typeof(PropertySelector).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Order).Assembly.Location),
        ];
    }

    /// <summary>Statements to compile inside a method; usings for the library and the models are added.</summary>
    public static IReadOnlyList<Reported> AnalyzeStatements(string statements, IReadOnlyDictionary<string, string>? editorConfig = null)
        => Analyze($$"""
            using System.Collections.Generic;
            using Steverzag.PropertySelectors;
            using Steverzag.PropertySelectors.Analyzers.Tests.Models;

            public static class Sample
            {
                public static void Run<TAny>()
                {
            {{statements}}
                }
            }
            """, editorConfig);

    /// <summary>Analyzes <paramref name="source"/>, with <paramref name="editorConfig"/> as the .editorconfig values that apply to it.</summary>
    public static IReadOnlyList<Reported> Analyze(string source, IReadOnlyDictionary<string, string>? editorConfig = null)
    {
		var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest));
        var compilation = CSharpCompilation.Create(
            "Sample",
            [tree],
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var compileErrors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.True(compileErrors.Count == 0, "The sample doesn't compile:\n" + string.Join("\n", compileErrors));

        var diagnostics = compilation
            .WithAnalyzers([new SelectorAnalyzer()], new AnalyzerOptions([], new ConfigProvider(editorConfig ?? new Dictionary<string, string>())))
            .GetAnalyzerDiagnosticsAsync()
            .GetAwaiter().GetResult();

        return diagnostics
            .OrderBy(d => d.Location.SourceSpan.Start)
            .Select(d => new Reported(
                d.Id,
                d.Severity,
                d.GetMessage(System.Globalization.CultureInfo.InvariantCulture),
                source.Substring(d.Location.SourceSpan.Start, d.Location.SourceSpan.Length),
                d.Location.GetLineSpan().StartLinePosition.Line))
            .ToList();
    }

    /// <summary>A C# regular string literal for <paramref name="text"/>.</summary>
    public static string Literal(string text)
        => SymbolDisplay.FormatLiteral(text, quote: true);
}

/// <summary>The same .editorconfig values for every file.</summary>
internal sealed class ConfigProvider(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptionsProvider
{
    private readonly Options _options = new(values);

    public override AnalyzerConfigOptions GlobalOptions => _options;

    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => _options;

    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => _options;

    private sealed class Options(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value)
            => values.TryGetValue(key, out value);
    }
}
