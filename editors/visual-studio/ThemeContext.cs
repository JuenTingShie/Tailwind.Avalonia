using System.Text.RegularExpressions;

namespace TwClass.VisualStudio;

/// <summary>
/// What stands at the caret in the text of a theme: the name of a variable or its value.
/// </summary>
internal sealed class ThemeContext
{
    private static readonly Regex CommentPattern = new(@"/\*.*?\*/", RegexOptions.CultureInvariant | RegexOptions.Singleline);
    private static readonly Regex RestOfName = new(@"\A[\w*-]*", RegexOptions.CultureInvariant);
    private static readonly Regex RestOfValue = new(@"\A[^\s;""'<]*", RegexOptions.CultureInvariant);

    public ThemeContext(string? name, string partial, int after)
    {
        Name = name;
        Partial = partial;
        After = after;
    }

    /// <summary>
    /// The name of the variable, or null when the caret is in the name itself.
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// What stands before the caret and is replaced by a suggestion.
    /// </summary>
    public string Partial { get; }

    /// <summary>
    /// How many characters after the caret belong to it too.
    /// </summary>
    public int After { get; }

    /// <summary>
    /// Finds the name or value at the caret, or null when the caret is not where one goes.
    /// </summary>
    public static ThemeContext? Find(string before, string after)
    {
        if (ThemeText.FindAll(before).LastOrDefault() is not { } theme || theme.Start + theme.Text.Length != before.Length)
        {
            return null;
        }

        var text = CommentPattern.Replace(theme.Text, string.Empty);

        if (text.Contains("/*"))
        {
            return null;
        }

        // The steps of an animation have no variables.
        if (text.Count(static character => character == '{') > text.Count(static character => character == '}'))
        {
            return null;
        }

        var declaration = text.Substring(text.LastIndexOfAny([';', '}']) + 1).TrimStart();
        var colon = declaration.IndexOf(':');
        var partial = colon < 0 ? declaration : declaration.Substring(colon + 1).TrimStart();

        // A list only helps with the first word: the numbers in rgb(1 2 3) are free text.
        if (partial.Any(char.IsWhiteSpace))
        {
            return null;
        }

        var rest = (colon < 0 ? RestOfName : RestOfValue).Match(after).Length;
        return new ThemeContext(colon < 0 ? null : declaration.Substring(0, colon).Trim(), partial, rest);
    }
}
