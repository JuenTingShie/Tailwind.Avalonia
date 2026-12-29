using System.Text.RegularExpressions;

namespace TwClass.VisualStudio;

/// <summary>
/// The text of a theme in an AXAML file, and where it starts there.
/// </summary>
internal sealed class ThemeText
{
    private static readonly Regex ThemePattern = new(
        @"<[\w.-]+:Tw\.Theme\s*>(?<text>[^<]*)|\s[\w.-]+:Tw\.Theme\s*=\s*(?:""(?<text>[^""<]*)|'(?<text>[^'<]*))",
        RegexOptions.CultureInvariant);

    private static readonly Regex HiddenPattern = new(
        @"<!--.*?(?:-->|\z)|<!\[CDATA\[|\]\]>|&#(?:9|10|13|32|x0*(?:9|a|d|20));",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Singleline);

    private ThemeText(string text, int start)
    {
        Text = text;
        Start = start;
    }

    public string Text { get; }

    public int Start { get; }

    /// <summary>
    /// Finds each tw:Tw.Theme in an AXAML file, also while it is not finished. The VS Code extension has the same logic in
    /// themeText.ts; class-list/theme-context-cases.json tests both.
    /// </summary>
    public static IReadOnlyList<ThemeText> FindAll(string axaml)
    {
        // Most files have no theme.
        if (axaml.IndexOf(":Tw.Theme", StringComparison.Ordinal) < 0)
        {
            return [];
        }

        // Spaces in the place of comments, CDATA marks and line breaks such as &#10; keep all other text where it is.
        return ThemePattern.Matches(HiddenPattern.Replace(axaml, static hidden => new string(' ', hidden.Length)))
            .Cast<Match>()
            .Select(static match => match.Groups["text"])
            // The text of {x:Static ...} is somewhere else.
            .Where(static group => !group.Value.TrimStart().StartsWith("{", StringComparison.Ordinal))
            .Select(static group => new ThemeText(group.Value, group.Index))
            .ToArray();
    }
}
