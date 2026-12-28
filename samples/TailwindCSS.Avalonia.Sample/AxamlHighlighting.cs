using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using TailwindCSS.Avalonia.Colors;

namespace TailwindCSS.Avalonia.Sample;

internal enum AxamlTokenKind
{
    Text,
    Punctuation,
    Element,
    Attribute,
    Value,
    MarkupExtension,
    UtilityClass,
}

/// <summary>
/// Splits a docs snippet into colored parts. It only has to know the AXAML that the docs pages show.
/// </summary>
internal static partial class AxamlHighlighting
{
    private static readonly Dictionary<AxamlTokenKind, IBrush> LightBrushes = new()
    {
        [AxamlTokenKind.Punctuation] = Brush("slate-500"),
        [AxamlTokenKind.Element] = Brush("blue-800"),
        [AxamlTokenKind.Attribute] = Brush("slate-700"),
        [AxamlTokenKind.Value] = Brush("orange-800"),
        [AxamlTokenKind.MarkupExtension] = Brush("violet-700"),
        [AxamlTokenKind.UtilityClass] = Brush("sky-700"),
    };

    private static readonly Dictionary<AxamlTokenKind, IBrush> DarkBrushes = new()
    {
        [AxamlTokenKind.Punctuation] = Brush("slate-400"),
        [AxamlTokenKind.Element] = Brush("blue-400"),
        [AxamlTokenKind.Attribute] = Brush("sky-200"),
        [AxamlTokenKind.Value] = Brush("orange-300"),
        [AxamlTokenKind.MarkupExtension] = Brush("violet-300"),
        [AxamlTokenKind.UtilityClass] = Brush("sky-400"),
    };

    /// <summary>
    /// The brush for a kind of token, or null to keep the text color of the code block.
    /// </summary>
    public static IBrush? GetBrush(AxamlTokenKind kind, bool dark) => (dark ? DarkBrushes : LightBrushes).GetValueOrDefault(kind);

    /// <summary>
    /// The parts of a snippet in order. Together they are the whole snippet.
    /// </summary>
    public static IEnumerable<(string Text, AxamlTokenKind Kind)> Tokenize(string code)
    {
        var position = 0;

        foreach (Match match in TokenPattern().Matches(code))
        {
            if (match.Index > position)
            {
                yield return (code[position..match.Index], AxamlTokenKind.Text);
            }

            position = match.Index + match.Length;

            if (match.Groups["element"] is { Success: true } element)
            {
                yield return (match.Groups["open"].Value, AxamlTokenKind.Punctuation);
                yield return (element.Value, AxamlTokenKind.Element);
            }
            else if (match.Groups["attribute"] is { Success: true } attribute)
            {
                var value = match.Groups["value"].Value;
                yield return (attribute.Value, AxamlTokenKind.Attribute);
                yield return ("=\"", AxamlTokenKind.Punctuation);

                if (value.Length > 0)
                {
                    yield return (value, KindOfValue(attribute.Value, value));
                }

                yield return ("\"", AxamlTokenKind.Punctuation);
            }
            else
            {
                yield return (match.Value, AxamlTokenKind.Punctuation);
            }
        }

        if (position < code.Length)
        {
            yield return (code[position..], AxamlTokenKind.Text);
        }
    }

    private static AxamlTokenKind KindOfValue(string attribute, string value) =>
        attribute == "tw:Tw.Class" ? AxamlTokenKind.UtilityClass
        : value.StartsWith('{') && !value.StartsWith("{}", StringComparison.Ordinal) ? AxamlTokenKind.MarkupExtension
        : AxamlTokenKind.Value;

    private static ImmutableSolidColorBrush Brush(string color) =>
        TailwindColorPalette.TryGetColor(color, out var value)
            ? new ImmutableSolidColorBrush(value)
            : throw new ArgumentException($"'{color}' is not a palette color.", nameof(color));

    // A comment, the start of a tag, an attribute with its value, or the end of a tag.
    [GeneratedRegex("""<!--[\s\S]*?-->|(?<open></?)(?<element>[\w:.]+)|(?<attribute>[\w:.]+)="(?<value>[^"]*)"|/?>""")]
    private static partial Regex TokenPattern();
}
