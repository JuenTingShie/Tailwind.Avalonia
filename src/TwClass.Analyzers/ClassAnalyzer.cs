using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using TwClass.Theme;

namespace TwClass.Analyzers;

/// <summary>
/// Reports the classes in <c>tw:Tw.Class</c> that cannot use their theme variable, such as bg-(--my-colour). The theme can
/// be in another file of the project, so it looks at all of them at the end.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClassAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "TWCLASS002";

    private const string PropertyName = "Tw.Class";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        "Class that cannot use its theme variable",
        "{0}",
        "TwClass",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: "https://github.com/JuenTingShie/TwClass#theme-variables",
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    private static readonly Regex Names = new(@"\S+", RegexOptions.CultureInvariant);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationAction(Analyze);
    }

    private static void Analyze(CompilationAnalysisContext context)
    {
        var files = context.Options.AdditionalFiles
            .Where(PropertyText.IsAxaml)
            .Select(file => (file.Path, Text: file.GetText(context.CancellationToken)))
            .Where(static file => file.Text is not null)
            .Select(static file => (file.Path, Text: file.Text!, Source: file.Text!.ToString()))
            .ToArray();
        var classes = files.Where(static file => HasVariable(file.Source)).ToArray();

        // Most projects have no such class.
        if (classes.Length == 0)
        {
            return;
        }

        var themes = files
            .Where(static file => file.Source.Contains(ThemeAnalyzer.PropertyName, StringComparison.Ordinal))
            .SelectMany(static file => PropertyText.FindAll(file.Source, file.Text.Lines, ThemeAnalyzer.PropertyName))
            .Select(static theme => ThemeVariables.Parse(theme.Text, static (_, _, _) => { }))
            .ToArray();

        foreach (var (path, text, source) in classes)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            foreach (var list in PropertyText.FindAll(source, text.Lines, PropertyName))
            {
                foreach (Match name in Names.Matches(list.Text))
                {
                    if (FindProblem(name.Value, themes) is { } problem)
                    {
                        var span = list.ToSource(name.Index, name.Length);
                        var location = Location.Create(path, span, text.Lines.GetLinePositionSpan(span));
                        context.ReportDiagnostic(Diagnostic.Create(Rule, location, VariableClass.Describe(name.Value, problem)));
                    }
                }
            }
        }
    }

    private static bool HasVariable(string source) =>
        source.Contains(PropertyName, StringComparison.Ordinal) &&
        (source.Contains("(--", StringComparison.Ordinal) || source.Contains(":--", StringComparison.Ordinal));

    /// <summary>
    /// Says what is wrong with a class, or returns null.
    /// </summary>
    /// <param name="name">The class with its variants.</param>
    /// <param name="themes">The themes in the project. One of them has to work.</param>
    private static string? FindProblem(string name, ThemeVariables[] themes)
    {
        var utility = VariableClass.WithoutVariants(name);

        // The theme may be in C#, so nobody knows here which variables there are. Only Tailwind's own have a known type.
        if (themes.Length == 0)
        {
            return VariableClass.Check(utility, ThemeVariables.Current) is { State: VariableState.Wrong } verdict ? verdict.Problem : null;
        }

        var problems = themes.Select(theme => VariableClass.Check(utility, theme).Problem).ToArray();
        return Array.TrueForAll(problems, static problem => problem is not null) ? problems[problems.Length - 1] : null;
    }
}
