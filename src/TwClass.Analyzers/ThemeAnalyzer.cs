using System.Collections.Immutable;
using System.Xml;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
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

    private const string PropertyName = "Tw.Theme";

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
        var path = context.AdditionalFile.Path;

        if (!path.EndsWith(".axaml", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // Most files have no theme and need no reading as XML.
        if (context.AdditionalFile.GetText(context.CancellationToken) is not { } text ||
            text.ToString() is not { } source || !source.Contains(PropertyName, StringComparison.Ordinal))
        {
            return;
        }

        foreach (var theme in FindThemes(source, text))
        {
            ThemeVariables.Parse(theme.Text, (message, start, length) =>
            {
                var span = theme.ToSource(start, length);
                var location = Location.Create(path, span, text.Lines.GetLinePositionSpan(span));
                context.ReportDiagnostic(Diagnostic.Create(Rule, location, message));
            });
        }
    }

    private static List<ThemeText> FindThemes(string source, SourceText text)
    {
        var themes = new List<ThemeText>();
        using var reader = XmlReader.Create(new StringReader(source), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
        ThemeText? open = null;

        try
        {
            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.Element:
                        if (IsTheme(reader))
                        {
                            open = reader.IsEmptyElement ? null : new ThemeText(source);
                        }

                        while (reader.MoveToNextAttribute())
                        {
                            // {x:Static ...} and the like have their text somewhere else.
                            if (IsTheme(reader) && !reader.Value.StartsWith('{'))
                            {
                                var theme = new ThemeText(source);
                                theme.Append(reader.Value, source.IndexOfAny(['"', '\''], PositionOf(reader, text)) + 1);
                                themes.Add(theme);
                            }
                        }

                        break;

                    case XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace:
                        open?.Append(reader.Value, PositionOf(reader, text));
                        break;

                    case XmlNodeType.EndElement when open is not null && IsTheme(reader):
                        themes.Add(open);
                        open = null;
                        break;
                }
            }
        }
        catch (XmlException)
        {
            // Avalonia reports this one.
        }

        return themes;
    }

    private static bool IsTheme(XmlReader reader) =>
        reader.LocalName == PropertyName &&
        (reader.NamespaceURI == "using:TwClass" || reader.NamespaceURI.Split(';')[0] == "clr-namespace:TwClass");

    private static int PositionOf(XmlReader reader, SourceText text)
    {
        var line = (IXmlLineInfo)reader;
        return text.Lines.GetPosition(new LinePosition(line.LineNumber - 1, line.LinePosition - 1));
    }
}
