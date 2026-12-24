using Avalonia;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// How many dots make up one wave. Fewer and the line looks like a string of beads.
    /// </summary>
    private const int DotsPerWave = 32;

    /// <summary>
    /// The length of one wave, in line thicknesses.
    /// </summary>
    private const double WaveLength = 8;

    /// <summary>
    /// How far a wave goes up and down from its middle, in line thicknesses.
    /// </summary>
    private const double WaveAmplitude = 1.5;

    /// <summary>
    /// The place of the middle of each wavy line, as the distance in pixels from the place that Avalonia gives a line
    /// through the text. That is the only kind of line that is not interrupted by letters, where the waves would start
    /// again at another point.
    /// </summary>
    private static double[] PlaceWaves(
        AvaloniaObject element,
        List<TextDecorationLocation> locations,
        double thickness,
        double? underlineOffset,
        double fontSize)
    {
        var typeface = new Typeface(
            element.GetValue(TextElement.FontFamilyProperty),
            element.GetValue(TextElement.FontStyleProperty),
            element.GetValue(TextElement.FontWeightProperty),
            element.GetValue(TextElement.FontStretchProperty));

        // Without an application there are no fonts either.
        if (Application.Current is null || !FontManager.Current.TryGetGlyphTypeface(typeface, out var glyphs))
        {
            return [];
        }

        var metrics = glyphs.Metrics;
        var scale = fontSize / metrics.DesignEmHeight;
        var lineThrough = metrics.StrikethroughPosition * scale;

        // The edge of the waves is where a straight line has its own.
        return
        [
            .. locations.Select(location => location switch
            {
                TextDecorationLocation.Strikethrough => 0,
                TextDecorationLocation.Overline => (metrics.Ascent * scale) - (WaveAmplitude * thickness) - lineThrough,
                _ => (underlineOffset ?? (metrics.UnderlinePosition * scale)) + (WaveAmplitude * thickness) - lineThrough,
            }),
        ];
    }

    /// <summary>
    /// Avalonia has no wavy line, so the waves are drawn as round dots that lie close together. Each decoration has the
    /// dots of one height, which are two in every wave: one on the way up and one on the way down.
    /// </summary>
    private static TextDecorationCollection BuildWaves(double[] places, double thickness, IBrush? brush)
    {
        const int Quarter = DotsPerWave / 4;
        const double Step = WaveLength / DotsPerWave;
        var decorations = new TextDecorationCollection();

        foreach (var place in places)
        {
            for (var dot = -Quarter; dot <= Quarter; dot++)
            {
                // The other dot of this height is as far behind the crest as this one is ahead of it.
                var distance = 2 * (Quarter - dot) * Step;
                var decoration = new TextDecoration
                {
                    Location = TextDecorationLocation.Strikethrough,
                    StrokeThicknessUnit = TextDecorationUnit.Pixel,
                    StrokeThickness = thickness,
                    StrokeOffsetUnit = TextDecorationUnit.Pixel,
                    StrokeOffset = place - (WaveAmplitude * thickness * Math.Sin(2 * Math.PI * dot / DotsPerWave)),
                    StrokeLineCap = PenLineCap.Round,
                    StrokeDashArray = distance is 0 or WaveLength ? [0, WaveLength] : [0, distance, 0, WaveLength - distance],
                    StrokeDashOffset = WaveLength - (dot * Step),
                };

                if (brush is not null)
                {
                    decoration.Stroke = brush;
                }

                decorations.Add(decoration);
            }
        }

        return decorations;
    }
}
