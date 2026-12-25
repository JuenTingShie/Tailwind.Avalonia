using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.TextFormatting;

namespace Tailwind.Avalonia;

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
    }

    private static bool HasTextFlow(TextBlock text) =>
        text.GetValue(CollapsesSpacesProperty) || text.GetValue(WordBreakProperty) != WordBreak.Normal;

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
        var wordBreak = text.GetValue(WordBreakProperty);

        foreach (var run in layout.TextLines.SelectMany(static line => line.TextRuns).OfType<ShapedTextRun>())
        {
            var glyphs = run.ShapedBuffer;

            if (text.GetValue(CollapsesSpacesProperty))
            {
                HideWordJoiners(glyphs);

                // The run has measured the glyphs before. This makes it measure them again.
                run.GlyphRun.GlyphInfos = glyphs;
            }

            if (wordBreak != WordBreak.Normal)
            {
                TextBlockMembers.TextOf(glyphs) = ChangeLineBreaks(glyphs, wordBreak).AsMemory();
            }
        }
    }

    // Avalonia adds the letter spacing to them too.
    private static void HideWordJoiners(ShapedBuffer glyphs)
    {
        var characters = glyphs.Text.Span;
        var start = FirstClusterOf(glyphs);

        for (var i = 0; i < glyphs.Length; i++)
        {
            var glyph = glyphs[i];

            if (characters[glyph.GlyphCluster - start] == WordJoiner)
            {
                glyphs[i] = new GlyphInfo(glyph.GlyphIndex, glyph.GlyphCluster, 0, glyph.GlyphOffset);
            }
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
