using System.Text.RegularExpressions;
using TwClass.Core;

namespace TwClass.VisualStudio;

/// <summary>
/// The class at the caret: its variants, the part of the name before the caret, and how many characters of the name
/// follow the caret.
/// </summary>
internal sealed class ClassContext
{
    private const string AttributeName = "Tw.Class";
    private const string NameCharacter = @"[A-Za-z0-9_\u0080-\uffff-]";

    private static readonly Regex ValuePattern = new(@"\A\s*=\s*(?:""(?<value>[^""<]*)|'(?<value>[^'<]*))\z", RegexOptions.CultureInvariant);

    /// <summary>
    /// The start of a class with a variable, and of the name: bg-(--br, text-(length:--te, bg-[var(--br and p-[4px_var(--sp.
    /// </summary>
    private static readonly Regex VariableStart = new(
        $@"\A(?<open>[^\[(]*-(?:\((?:[a-z-]+:)?|\[(?:.*[^A-Za-z0-9-])?var\())(?<partial>{NameCharacter}*)\z", RegexOptions.CultureInvariant);

    /// <summary>
    /// The same for a modifier, without its slash.
    /// </summary>
    private static readonly Regex ModifierStart = new($@"\A(?<open>\(|\[var\()(?<partial>{NameCharacter}*)\z", RegexOptions.CultureInvariant);

    private static readonly Regex RestOfName = new($@"\A{NameCharacter}*", RegexOptions.CultureInvariant);

    /// <summary>
    /// The end of a class whose whole value is a variable in brackets.
    /// </summary>
    private static readonly Regex WholeValue = new(@"\[(?:[a-z-]+:)?var\(\z", RegexOptions.CultureInvariant);

    private ClassContext(string[] variants, string partial, int after, VariablePlace? variable = null)
    {
        Variants = variants;
        Partial = partial;
        After = after;
        Variable = variable;
    }

    public string[] Variants { get; }

    public string Partial { get; }

    public int After { get; }

    /// <summary>
    /// When the caret is in the name of a theme variable: the partial is a part of that name, and the class goes on around
    /// it. Otherwise null.
    /// </summary>
    public VariablePlace? Variable { get; }

    /// <summary>
    /// Finds the class at the caret, or null when the caret is not where a class name goes. The VS Code extension has the
    /// same logic in classContext.ts; class-list/context-cases.json tests both.
    /// </summary>
    public static ClassContext? Find(string before, string after)
    {
        var nameStart = before.LastIndexOf(AttributeName, StringComparison.Ordinal);

        // The name follows a namespace prefix (tw:Tw.Class).
        if (nameStart < 1 || before[nameStart - 1] != ':')
        {
            return null;
        }

        var value = ValuePattern.Match(before.Substring(nameStart + AttributeName.Length));

        if (!value.Success)
        {
            return null;
        }

        var classList = value.Groups["value"].Value;

        // A markup extension such as {Binding} is not a class list.
        if (classList.StartsWith("{", StringComparison.Ordinal))
        {
            return null;
        }

        var tokenStart = classList.Length;

        while (tokenStart > 0 && !char.IsWhiteSpace(classList[tokenStart - 1]))
        {
            tokenStart--;
        }

        var token = classList.Substring(tokenStart);

        var parts = SplitVariants(token);
        var variants = parts.Take(parts.Count - 1).ToArray();
        var partial = parts[parts.Count - 1];

        // The important modifier (p-4!) is not part of the name.
        var rest = new string(after.TakeWhile(static character => !char.IsWhiteSpace(character) && "\"'<>!".IndexOf(character) < 0).ToArray());

        if (FindVariable(variants, partial, rest) is { } inVariable)
        {
            return inVariable;
        }

        // Arbitrary values (w-[120px]) are free text, but a class can follow a complete one in a variant (min-[600px]:).
        if (partial.Contains("["))
        {
            return null;
        }

        return new ClassContext(variants, partial, rest.Length);
    }

    /// <summary>
    /// Finds the name of a variable at the caret, between the two parts of a class.
    /// </summary>
    private static ClassContext? FindVariable(string[] variants, string start, string end)
    {
        var modifier = Brackets.IndexOutside(start.AsSpan(), '/') + 1;
        var match = (modifier > 0 ? ModifierStart : VariableStart).Match(start.Substring(modifier));

        if (!match.Success)
        {
            return null;
        }

        var open = match.Groups["open"].Value;
        var after = RestOfName.Match(end).Length;
        var following = end.Substring(after);
        var hasParenthesis = following.StartsWith(")", StringComparison.Ordinal);
        var bracket = open.Contains("[") && !following.Contains("]") ? "]" : string.Empty;

        // A longer value may go on after the variable, so its bracket stays open.
        var closing = hasParenthesis ? string.Empty : ")" + (WholeValue.IsMatch(open) ? bracket : string.Empty);
        var rest = hasParenthesis ? following + bracket : ")" + bracket + following;
        return new ClassContext(variants, match.Groups["partial"].Value, after, new VariablePlace(start.Substring(0, modifier) + open, closing, rest));
    }

    /// <summary>
    /// Splits at the colons, except those inside brackets ([&amp;:hover]:p-4) and parentheses (text-(length:--name)).
    /// </summary>
    public static List<string> SplitVariants(string token)
    {
        var parts = new List<string>();

        for (var colon = Brackets.IndexOutside(token.AsSpan(), ':'); colon >= 0; colon = Brackets.IndexOutside(token.AsSpan(), ':'))
        {
            parts.Add(token.Substring(0, colon));
            token = token.Substring(colon + 1);
        }

        parts.Add(token);
        return parts;
    }
}
