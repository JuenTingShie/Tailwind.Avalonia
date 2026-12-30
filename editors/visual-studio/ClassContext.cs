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

    private static readonly Regex ValuePattern = new(@"\A\s*=\s*(?:""(?<value>[^""<]*)|'(?<value>[^'<]*))\z", RegexOptions.CultureInvariant);

    private ClassContext(string[] variants, string partial, int after)
    {
        Variants = variants;
        Partial = partial;
        After = after;
    }

    public string[] Variants { get; }

    public string Partial { get; }

    public int After { get; }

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

        // Arbitrary values (w-[120px]) are free text, but a class can follow a complete one in a variant (min-[600px]:).
        if (partial.Contains("["))
        {
            return null;
        }

        // The important modifier (p-4!) is not part of the name.
        var end = after.TakeWhile(static character => !char.IsWhiteSpace(character) && "\"'<>!".IndexOf(character) < 0).Count();

        return new ClassContext(variants, partial, end);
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
