using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.TextFormatting;
using TwClass.Spacing;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The name by which whitespace-pre-line refers to <see cref="CollapsesSpacesProperty"/>.
    /// </summary>
    private const string CollapsesSpacesName = "CollapsesSpaces";

    /// <summary>
    /// The name by which break-all and its relatives refer to <see cref="WordBreakProperty"/>.
    /// </summary>
    private const string WordBreakName = "WordBreak";

    /// <summary>
    /// The name by which indent-* refers to <see cref="TextIndentProperty"/>.
    /// </summary>
    private const string TextIndentName = "TextIndent";

    /// <summary>
    /// The name by which tab-* refers to <see cref="TabWidthProperty"/>.
    /// </summary>
    private const string TabWidthName = "TabWidth";

    /// <summary>
    /// Takes the place of a space that is not shown, so that every other character keeps its index. It has no width and
    /// allows no line break next to it.
    /// </summary>
    private const char WordJoiner = '\u2060';

    private static readonly AttachedProperty<bool> CollapsesSpacesProperty =
        AvaloniaProperty.RegisterAttached<Tw, TextBlock, bool>(CollapsesSpacesName);

    // Text inside the element follows as well, as in CSS.
    private static readonly AttachedProperty<WordBreak> WordBreakProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, WordBreak>(WordBreakName, inherits: true);

    /// <summary>
    /// How far the first line starts from the others, in pixels.
    /// </summary>
    private static readonly AttachedProperty<double> TextIndentProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, double>(TextIndentName, inherits: true);

    private static readonly AttachedProperty<bool> StopsTextIndentProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, bool>("StopsTextIndent");

    private static readonly AttachedProperty<TabWidth?> TabWidthProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, TabWidth?>(TabWidthName, inherits: true);

    /// <summary>
    /// The width of a tab, in spaces or in pixels.
    /// </summary>
    private sealed record TabWidth(double Value, bool IsSpaces);

    /// <summary>
    /// Where a line may end, next to spaces and hyphens.
    /// </summary>
    private enum WordBreak
    {
        Normal,

        /// <summary>
        /// After every letter.
        /// </summary>
        All,

        /// <summary>
        /// After no letter, also not in Chinese, Japanese and Korean.
        /// </summary>
        Keep,
    }

    private static void RegisterTextFlowHandlers()
    {
        CollapsesSpacesProperty.Changed.AddClassHandler<TextBlock>((text, _) => PrepareText(text));
        WordBreakProperty.Changed.AddClassHandler<TextBlock>((text, _) => PrepareText(text));
        TabWidthProperty.Changed.AddClassHandler<TextBlock>((text, _) => PrepareText(text));
        TextIndentProperty.Changed.AddClassHandler<TextBlock>((text, _) => PrepareText(text));

        // Browsers do not hand text-indent on to them either.
        TextIndentProperty.Changed.AddClassHandler<Control>((control, _) => StopAtFormControl(control, TextIndentProperty, 0, StopsTextIndentProperty));
    }

    private static bool HasTextFlow(TextBlock text) => text.GetValue(CollapsesSpacesProperty) || ChangesGlyphs(text);

    private static bool ChangesGlyphs(TextBlock text) =>
        text.GetValue(WordBreakProperty) != WordBreak.Normal || text.GetValue(TextIndentProperty) != 0 || text.GetValue(TabWidthProperty) is not null;

    /// <summary>
    /// Parses indent-8, -indent-[20px], indent-[10%], tab-4 and tab-[12px].
    /// </summary>
    private static bool TryParseTextFlowUtility(string token, out KeywordAssignment assignment)
    {
        assignment = default;

        if (TryStripPrefix(token, "tab-", out var tab))
        {
            // tab-4 and tab-[4] are a number of spaces, tab-[12px] is a length.
            var isSpaces = TryParseFlexFactor(tab, out var width);

            if (!isSpaces && !(TryParseArbitraryDouble(tab, out width) && width >= 0))
            {
                return false;
            }

            assignment = new KeywordAssignment(TabWidthName, new TabWidth(width, isSpaces));
            return true;
        }

        var isNegative = token.StartsWith('-');

        if (!TryStripPrefix(isNegative ? token[1..] : token, "indent-", out var indent))
        {
            return false;
        }

        var sign = isNegative ? -1 : 1;

        if (TryParseCalculation(indent, RelativeTo.Parent, out var calculation))
        {
            assignment = new KeywordAssignment(TextIndentName, isNegative ? calculation.Negate() : calculation);
            return true;
        }

        if (TryParsePercentage(indent, out var part))
        {
            assignment = new KeywordAssignment(TextIndentName, new RelativeLength(sign * part, RelativeTo.Parent));
            return part >= 0 || !isNegative;
        }

        var isLength = TryParseScaleOrArbitraryPixels(indent, SpacingScale.TryGetPixels, null, out var pixels);
        assignment = new KeywordAssignment(TextIndentName, sign * pixels);
        return isLength && (pixels >= 0 || !isNegative);
    }

    /// <summary>
    /// Leaves one of several spaces and tabs in a row, and none at the start or end of a line. The length stays the same.
    /// </summary>
    private static string CollapseSpaces(string text)
    {
        var result = new StringBuilder(text.Length);
        var isLineStart = true;

        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] is not (' ' or '\t'))
            {
                result.Append(text[i]);
                isLineStart = text[i] is '\n' or '\r';
                continue;
            }

            // The last space of a row stays, because a line can end after it but not between it and a joiner.
            var isShown = !isLineStart && i + 1 < text.Length && text[i + 1] is not (' ' or '\t' or '\n' or '\r');
            result.Append(isShown ? ' ' : WordJoiner);
        }

        return result.ToString();
    }

    /// <summary>
    /// Collapses the spaces of runs as if they were one text.
    /// </summary>
    private static void CollapseSpacesOf(TextRun[] runs)
    {
        // A control between the runs counts as a character.
        var collapsed = CollapseSpaces(string.Concat(runs.Select(static run => run is TextCharacters ? run.Text.ToString() : "\uFFFC")));
        var start = 0;

        for (var i = 0; i < runs.Length; i++)
        {
            if (runs[i] is TextCharacters run)
            {
                runs[i] = new TextCharacters(collapsed.AsMemory(start, run.Length), run.Properties!);
            }

            start += runs[i] is TextCharacters ? runs[i].Length : 1;
        }
    }

    /// <summary>
    /// Changes the glyphs that a layout has left in the cache of the TextBlock.
    /// </summary>
    private static void ChangeGlyphs(TextBlock text, TextLayout layout)
    {
        if (!HasTextFlow(text))
        {
            return;
        }

        var wordBreak = text.GetValue(WordBreakProperty);
        var isFirst = true;

        foreach (var run in layout.TextLines.SelectMany(static line => line.TextRuns))
        {
            if (run is ShapedTextRun { ShapedBuffer: { Length: > 0 } glyphs } shaped)
            {
                SetWidths(text, glyphs, run.Properties!);

                if (isFirst)
                {
                    Indent(glyphs, text.GetValue(TextIndentProperty));
                }

                if (wordBreak != WordBreak.Normal)
                {
                    TextBlockMembers.TextOf(glyphs) = ChangeLineBreaks(glyphs, wordBreak).AsMemory();
                }

                // The run has measured the glyphs before. This makes it measure them again.
                shaped.GlyphRun.GlyphInfos = glyphs;
            }

            isFirst = false;
        }
    }

    /// <summary>
    /// Sets the width of tabs, and hides the characters that stand for a collapsed space. Avalonia adds the letter spacing
    /// to those too.
    /// </summary>
    private static void SetWidths(TextBlock text, ShapedBuffer glyphs, TextRunProperties properties)
    {
        var characters = glyphs.Text.Span;
        var start = FirstClusterOf(glyphs);
        var tab = text.GetValue(TabWidthProperty);

        for (var i = 0; i < glyphs.Length; i++)
        {
            var glyph = glyphs[i];
            double? width = characters[glyph.GlyphCluster - start] switch
            {
                WordJoiner when text.GetValue(CollapsesSpacesProperty) => 0,
                '\t' when tab is { IsSpaces: false } => tab.Value,
                '\t' when tab is not null => tab.Value * (WidthOfSpace(properties) + text.LetterSpacing),
                _ => null,
            };

            if (width is { } advance)
            {
                glyphs[i] = new GlyphInfo(glyph.GlyphIndex, glyph.GlyphCluster, advance, glyph.GlyphOffset);
            }
        }
    }

    private static double WidthOfSpace(TextRunProperties properties)
    {
        var font = properties.Typeface.GlyphTypeface;
        font.TryGetHorizontalGlyphAdvance(font.CharacterToGlyphMap[' '], out var width);
        return width * properties.FontRenderingEmSize / font.Metrics.DesignEmHeight;
    }

    /// <summary>
    /// Makes the glyph at the start of the text wider by the indent.
    /// </summary>
    // shortcut: a line under the text also goes under the indent, and a text that starts with a control is not indented.
    // Upgrade when TextBlock has an indent of its own, which TextParagraphProperties already has.
    private static void Indent(ShapedBuffer glyphs, double indent)
    {
        if (glyphs.IsLeftToRight)
        {
            var first = glyphs[0];
            glyphs[0] = new GlyphInfo(first.GlyphIndex, first.GlyphCluster, first.GlyphAdvance + indent, first.GlyphOffset + new Vector(indent, 0));
        }
        else
        {
            // The text starts with the last glyph, and the space comes to the right of it.
            var last = glyphs[glyphs.Length - 1];
            glyphs[glyphs.Length - 1] = new GlyphInfo(last.GlyphIndex, last.GlyphCluster, last.GlyphAdvance + indent, last.GlyphOffset);
        }
    }

    /// <summary>
    /// Writes a text of the same length in which Avalonia finds the line breaks that word-break asks for. The glyphs are
    /// there already, so nobody sees these characters.
    /// </summary>
    /// <remarks>
    /// CSS defines break-all as treating letters and digits like ideographs, and keep-all as treating ideographs like
    /// other letters. So that is what stands here in their place. The rest of a letter that takes several characters, or of
    /// a ligature, becomes an accent, before which no line ends.
    /// </remarks>
    private static string ChangeLineBreaks(ShapedBuffer glyphs, WordBreak wordBreak)
    {
        const char ideograph = '\u4E00';
        const char letter = 'a';
        const char accent = '\u0301';

        var characters = glyphs.Text.Span;
        var result = characters.ToArray();
        var start = FirstClusterOf(glyphs);
        var clusters = ((IEnumerable<GlyphInfo>)glyphs).Select(glyph => glyph.GlyphCluster - start).ToHashSet();
        var index = 0;

        foreach (var rune in characters.EnumerateRunes())
        {
            if (Rune.IsLetter(rune) || (wordBreak == WordBreak.All && Rune.IsDigit(rune)))
            {
                for (var i = index; i < index + rune.Utf16SequenceLength; i++)
                {
                    result[i] = !clusters.Contains(i) ? accent : wordBreak == WordBreak.All ? ideograph : letter;
                }
            }

            index += rune.Utf16SequenceLength;
        }

        return new string(result);
    }

    // Glyphs count their characters from the start of the text that was shaped together.
    private static int FirstClusterOf(ShapedBuffer glyphs) => glyphs.Length == 0
        ? 0
        : Math.Min(glyphs[0].GlyphCluster, glyphs[glyphs.Length - 1].GlyphCluster);
}
