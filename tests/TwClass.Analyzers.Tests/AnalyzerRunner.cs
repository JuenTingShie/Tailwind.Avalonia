using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace TwClass.Analyzers.Tests;

/// <summary>
/// Runs an analyzer as a build does, with AXAML files.
/// </summary>
internal static class AnalyzerRunner
{
    /// <summary>
    /// The diagnostics by file and place.
    /// </summary>
    public static async Task<ImmutableArray<Diagnostic>> Analyze(DiagnosticAnalyzer analyzer, params (string Path, string Source)[] files)
    {
        var diagnostics = await CSharpCompilation.Create("App")
            .WithAnalyzers([analyzer], new AnalyzerOptions([.. files.Select(static file => new File(file.Path, file.Source))]))
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        // A mistake in the analyzer itself would be AD0001.
        var id = Assert.Single(analyzer.SupportedDiagnostics).Id;
        Assert.All(diagnostics, diagnostic => Assert.Equal(id, diagnostic.Id));
        return
        [
            .. diagnostics.OrderBy(static diagnostic => diagnostic.Location.GetLineSpan().Path, StringComparer.Ordinal)
                .ThenBy(static diagnostic => diagnostic.Location.GetLineSpan().StartLinePosition),
        ];
    }

    /// <summary>
    /// The text that a diagnostic marks.
    /// </summary>
    public static string MarkedText(Diagnostic diagnostic, string source)
    {
        var text = SourceText.From(source);
        return text.ToString(text.Lines.GetTextSpan(diagnostic.Location.GetLineSpan().Span));
    }

    private sealed class File(string path, string source) : AdditionalText
    {
        public override string Path => path;

        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(source);
    }
}
