using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using TwClass.Theme;

namespace TwClass.Analyzers;

/// <summary>
/// Reports the mistakes in <c>tw:Tw.Theme</c> during the build, which the library only logs while the app runs. Avalonia
/// hands its AXAML files to analyzers as additional files.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ThemeAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "TWCLASS001";

    internal const string PropertyName = "Tw.Theme";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Mistake in a theme variable",
        "Tw.Theme: {0}",
        "TwClass",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/JuenTingShie/TwClass#theme-variables");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterAdditionalFileAction(AnalyzeFile);
    }

    private static void AnalyzeFile(AdditionalFileAnalysisContext context)
    {
        // Most files have no theme and need no reading as XML.
        if (!PropertyText.IsAxaml(context.AdditionalFile) ||
            context.AdditionalFile.GetText(context.CancellationToken) is not { } text ||
            text.ToString() is not { } source || !source.Contains(PropertyName, StringComparison.Ordinal))
        {
            return;
        }

        foreach (var theme in PropertyText.FindAll(source, text.Lines, PropertyName))
        {
            ThemeVariables.Parse(theme.Text, (message, start, length) =>
            {
                var span = theme.ToSource(start, length);
                var location = Location.Create(context.AdditionalFile.Path, span, text.Lines.GetLinePositionSpan(span));
                context.ReportDiagnostic(Diagnostic.Create(Rule, location, message));
            });
        }
    }
}
