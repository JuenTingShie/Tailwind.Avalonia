using Avalonia.Media;
using TwClass.Effects;

namespace TwClass;

public partial class Tw
{
    private const string EffectName = "Effect";

    /// <summary>
    /// The value of drop-shadow-none.
    /// </summary>
    private static readonly DeferredValue NoDropShadow = new(default(EffectShadow), static () => default(EffectShadow).ToEffect());

    /// <summary>
    /// The one shadow that stands in for the layers of a CSS text-shadow or drop-shadow().
    /// </summary>
    private readonly record struct EffectShadow(double OffsetX, double OffsetY, double BlurRadius, Color Color, double Opacity)
    {
        public DropShadowEffect ToEffect() => new()
        {
            OffsetX = OffsetX,
            OffsetY = OffsetY,
            BlurRadius = BlurRadius,
            Color = Color,
            Opacity = Opacity,
        };
    }

    private static bool TryApplyTextShadowToken(string token, ShadowLayers state) =>
        !token.Contains(':') &&
        TryApplyShadowLayers(token, "text-shadow-", TextShadowScale.TryGetShadows, ShadowKind.Effect, state);

    private static bool TryApplyDropShadowToken(string token, ShadowLayers state) =>
        !token.Contains(':') &&
        TryApplyShadowLayers(token, "drop-shadow-", DropShadowScale.TryGetShadows, ShadowKind.Effect, state);

    /// <summary>
    /// Combines the layers into one shadow, because an element has a single Effect. The offset, the color and the spread of
    /// the blur are averages weighted by opacity, and the opacity is that of all layers on top of each other. Returns null
    /// when there is nothing to draw.
    /// </summary>
    /// <param name="layers">The shadows with their CSS blur.</param>
    /// <param name="deviationPerBlur">
    /// The standard deviation for a blur of 1, which is a half in text-shadow and 1 in drop-shadow().
    /// </param>
    private static EffectShadow? MergeShadows(IReadOnlyList<BoxShadow> layers, double deviationPerBlur)
    {
        var weight = layers.Sum(static layer => (double)layer.Color.A);

        if (weight == 0)
        {
            return null;
        }

        var offsetX = Average(static layer => layer.OffsetX);
        var offsetY = Average(static layer => layer.OffsetY);

        // Layers in different places make the whole wider in one of the two directions, hence half of their distance.
        var variance = Average(layer =>
            Math.Pow(layer.Blur * deviationPerBlur, 2) +
            ((Math.Pow(layer.OffsetX - offsetX, 2) + Math.Pow(layer.OffsetY - offsetY, 2)) / 2));
        var deviation = Math.Sqrt(variance);
        var blurRadius = deviation == 0 ? 0 : Math.Max(BoxShadowScale.MinimumBlur, ToAvaloniaBlurRadius(deviation));

        var opacity = 1 - layers.Aggregate(1d, static (rest, layer) => rest * (1 - (layer.Color.A / 255d)));
        var color = Color.FromRgb(
            (byte)Math.Round(Average(static layer => layer.Color.R)),
            (byte)Math.Round(Average(static layer => layer.Color.G)),
            (byte)Math.Round(Average(static layer => layer.Color.B)));

        return new EffectShadow(offsetX, offsetY, blurRadius, color, opacity);

        double Average(Func<BoxShadow, double> valueOf) => layers.Sum(layer => layer.Color.A * valueOf(layer)) / weight;
    }
}
