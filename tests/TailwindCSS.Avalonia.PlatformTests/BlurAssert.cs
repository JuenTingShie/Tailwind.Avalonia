using Avalonia.Media;

namespace TailwindCSS.Avalonia.PlatformTests;

internal static class BlurAssert
{
    /// <summary>
    /// Checks that an effect blurs as much as the CSS radius does, using the formula Avalonia's Skia renderer turns
    /// a radius into a standard deviation with. In CSS the radius is the standard deviation.
    /// </summary>
    public static void HasCssRadius(double cssRadius, IEffect? effect)
    {
        var radius = Assert.IsType<BlurEffect>(effect).Radius;
        Assert.Equal(cssRadius, radius > 0 ? (0.288675 * radius) + 0.5 : 0, precision: 6);
    }
}
