using Avalonia.Media;

namespace TwClass.Effects;

/// <summary>
/// Tailwind v4 drop-shadow scale (drop-shadow-xs ... drop-shadow-2xl, drop-shadow-none).
/// </summary>
internal static class DropShadowScale
{
    /// <summary>
    /// Returns the CSS shadow of a size, with the blur as in drop-shadow().
    /// </summary>
    public static bool TryGetShadows(string token, out BoxShadows shadows)
    {
        (double OffsetY, double Blur, double Opacity)? layer = token switch
        {
            "xs" => (1, 1, 0.05),
            "sm" => (1, 2, 0.15),
            "md" => (3, 3, 0.12),
            "lg" => (4, 4, 0.15),
            "xl" => (9, 7, 0.1),
            "2xl" => (25, 25, 0.15),
            _ => null,
        };

        shadows = layer is { } size
            ? new BoxShadows(new BoxShadow
            {
                OffsetY = size.OffsetY,
                Blur = size.Blur,
                Color = Color.FromArgb((byte)Math.Round(255 * size.Opacity, MidpointRounding.AwayFromZero), 0, 0, 0),
            })
            : default;
        return layer is not null || token == "none";
    }
}
