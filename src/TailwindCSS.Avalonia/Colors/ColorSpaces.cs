using Avalonia.Media;

namespace TailwindCSS.Avalonia.Colors;

/// <summary>
/// Conversions from sRGB, the opposite of what <see cref="TailwindCssColorParser"/> does.
/// </summary>
internal static class ColorSpaces
{
    public static (double Red, double Green, double Blue) ToSrgb(Color color) =>
        (color.R / 255d, color.G / 255d, color.B / 255d);

    public static (double Lightness, double A, double B) ToOklab(Color color)
    {
        var (red, green, blue) = (ToLinear(color.R / 255d), ToLinear(color.G / 255d), ToLinear(color.B / 255d));

        // From Bjorn Ottosson's reference implementation.
        var l = Math.Cbrt((0.4122214708 * red) + (0.5363325363 * green) + (0.0514459929 * blue));
        var m = Math.Cbrt((0.2119034982 * red) + (0.6806995451 * green) + (0.1073969566 * blue));
        var s = Math.Cbrt((0.0883024619 * red) + (0.2817188376 * green) + (0.6299787005 * blue));

        return (
            (0.2104542553 * l) + (0.7936177850 * m) - (0.0040720468 * s),
            (1.9779984951 * l) - (2.4285922050 * m) + (0.4505937099 * s),
            (0.0259040371 * l) + (0.7827717662 * m) - (0.8086757660 * s));
    }

    public static (double Lightness, double Chroma, double Hue) ToOklch(Color color)
    {
        var (lightness, a, b) = ToOklab(color);
        return (lightness, Math.Sqrt((a * a) + (b * b)), ToDegrees(Math.Atan2(b, a)));
    }

    public static (double Hue, double Saturation, double Lightness) ToHsl(Color color)
    {
        var (red, green, blue) = ToSrgb(color);
        var max = Math.Max(red, Math.Max(green, blue));
        var min = Math.Min(red, Math.Min(green, blue));
        var range = max - min;
        var lightness = (max + min) / 2;

        if (range == 0)
        {
            return (0, 0, lightness);
        }

        var sextant = max == red ? (green - blue) / range
            : max == green ? ((blue - red) / range) + 2
            : ((red - green) / range) + 4;

        return (((sextant * 60) + 360) % 360, range / (1 - Math.Abs((2 * lightness) - 1)), lightness);
    }

    private static double ToDegrees(double radians) => ((radians * 180 / Math.PI) + 360) % 360;

    private static double ToLinear(double value) =>
        value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
}
