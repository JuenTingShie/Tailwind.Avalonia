using System.Buffers.Binary;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The place of the height of small letters in the table OS/2 of a font, which that of capital letters follows. Both only
    /// exist from version 2 of the table.
    /// </summary>
    private const int HeightOfSmallLetters = 86;

    private const int HeightOfCapitals = 88;

    /// <summary>
    /// The size of a unit that follows the font: ch is as wide as the 0, ex as high as the small letters and cap as the capital
    /// ones, ic is as wide as a Chinese character, and lh as high as a line without a line height. What a font does not have
    /// gets the value that CSS gives it.
    /// </summary>
    private static double SizeOfFontUnit(string unit, double fontSize, Typeface typeface, FontVariationSettings? variations)
    {
        // Without an application there are no fonts either.
        if (Application.Current is null || !FontManager.Current.TryGetGlyphTypeface(typeface, out var glyphs))
        {
            return fontSize * (unit is "ch" or "ex" ? 0.5 : 1);
        }

        if (variations is not null)
        {
            glyphs = glyphs.WithVariations(variations);
        }

        var metrics = glyphs.Metrics;
        var half = metrics.DesignEmHeight / 2.0;

        return fontSize / metrics.DesignEmHeight * (unit switch
        {
            "ch" => WidthOf('0') ?? half,
            "ic" => WidthOf('\u6C34') ?? metrics.DesignEmHeight,
            "ex" => HeightOf(HeightOfSmallLetters, 'x') ?? half,
            "cap" => HeightOf(HeightOfCapitals, 'H') ?? -metrics.Ascent,
            _ => metrics.LineSpacing,
        });

        double? WidthOf(int character) =>
            glyphs.CharacterToGlyphMap.TryGetGlyph(character, out var glyph) && glyphs.TryGetHorizontalGlyphAdvance(glyph, out var width) ? width : null;

        double? HeightOf(int place, int character)
        {
            if (glyphs.PlatformTypeface.TryGetTable(OpenTypeTag.Parse("OS/2"), out var table) &&
                table.Length >= place + 2 &&
                BinaryPrimitives.ReadUInt16BigEndian(table.Span) >= 2 &&
                BinaryPrimitives.ReadInt16BigEndian(table.Span[place..]) is > 0 and var height)
            {
                return height;
            }

            return glyphs.CharacterToGlyphMap.TryGetGlyph(character, out var glyph) && glyphs.TryGetGlyphMetrics(glyph, out var letter) && letter.YBearing > 0 ? letter.YBearing : null;
        }
    }
}
