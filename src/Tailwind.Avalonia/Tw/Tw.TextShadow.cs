using Avalonia.Media;
using Tailwind.Avalonia.Effects;

namespace Tailwind.Avalonia;

public partial class Tw
{
    private const string EffectName = "Effect";

    /// <summary>
    /// The one shadow that stands in for the layers of a CSS text-shadow.
    /// </summary>
    private readonly record struct TextShadow(double OffsetY, double BlurRadius, Color Color, double Opacity)
    {
        public DropShadowEffect ToEffect() => new()
        {
            OffsetX = 0,
            OffsetY = OffsetY,
            BlurRadius = BlurRadius,
            Color = Color,
            Opacity = Opacity,
        };
    }

    private static bool TryApplyTextShadowToken(string token, ShadowLayers state) =>
        !token.Contains(':') && TryApplyShadowLayers(token, "text-shadow-", TextShadowScale.TryGetShadows, state);

    /// <summary>
    /// Combines the layers into one shadow, because an element has a single Effect. The offset and the spread of the blur
    /// are averages weighted by opacity, and the opacity is that of all layers on top of each other. Returns null when
    /// there is nothing to draw.
    /// </summary>
    private static TextShadow? MergeTextShadow(IReadOnlyList<BoxShadow> layers)
    {
        var weight = layers.Sum(static layer => (double)layer.Color.A);

        if (weight == 0)
        {
            return null;
        }

        var offsetY = layers.Sum(static layer => layer.Color.A * layer.OffsetY) / weight;

        // The standard deviation is half the blur in CSS. Layers at different heights make the whole wider in one of the
        // two directions, hence half of their distance.
        var variance = layers.Sum(layer =>
            layer.Color.A * (Math.Pow(layer.Blur / 2, 2) + (Math.Pow(layer.OffsetY - offsetY, 2) / 2))) / weight;
        var deviation = Math.Sqrt(variance);
        var blurRadius = deviation == 0 ? 0 : Math.Max(BoxShadowScale.MinimumBlur, ToAvaloniaBlurRadius(deviation));

        var opacity = 1 - layers.Aggregate(1d, static (rest, layer) => rest * (1 - (layer.Color.A / 255d)));

        // Every layer has the same color.
        return new TextShadow(offsetY, blurRadius, ApplyOpacity(layers[0].Color, 1), opacity);
    }
}
