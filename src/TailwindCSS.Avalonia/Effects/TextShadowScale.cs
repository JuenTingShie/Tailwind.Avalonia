using Avalonia.Media;

namespace TailwindCSS.Avalonia.Effects;

/// <summary>
/// Tailwind v4 text-shadow scale (text-shadow-2xs ... text-shadow-lg, text-shadow-none).
/// </summary>
internal static class TextShadowScale
{
    /// <summary>
    /// Returns the CSS layers of a size. The blur is the CSS one, not the one of an Avalonia <see cref="BoxShadow"/>.
    /// </summary>
    public static bool TryGetShadows(string token, out BoxShadows shadows)
    {
        switch (token)
        {
            case "2xs":
                shadows = new BoxShadows(Layer(1, 0, 0.15));
                return true;

            case "xs":
                shadows = new BoxShadows(Layer(1, 1, 0.2));
                return true;

            case "sm":
                shadows = new BoxShadows(Layer(1, 0, 0.075), [Layer(1, 1, 0.075), Layer(2, 2, 0.075)]);
                return true;

            case "md":
                shadows = new BoxShadows(Layer(1, 1, 0.1), [Layer(1, 2, 0.1), Layer(2, 4, 0.1)]);
                return true;

            case "lg":
                shadows = new BoxShadows(Layer(1, 2, 0.1), [Layer(3, 2, 0.1), Layer(4, 8, 0.1)]);
                return true;

            case "none":
                shadows = default;
                return true;

            default:
                shadows = default;
                return false;
        }
    }

    private static BoxShadow Layer(double offsetY, double blur, double opacity) => new()
    {
        OffsetY = offsetY,
        Blur = blur,
        Color = Color.FromArgb((byte)Math.Round(255 * opacity, MidpointRounding.AwayFromZero), 0, 0, 0),
    };
}
