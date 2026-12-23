using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Tailwind.Avalonia;

public partial class Tw
{
    private static double RenderScalingOf(AvaloniaObject element) =>
        TopLevel.GetTopLevel(element as Visual)?.RenderScaling ?? 1;

    /// <summary>
    /// Converts shadow offsets to device pixels. Avalonia's Skia renderer scales the blur and spread of a BoxShadow with
    /// the pixel density of the screen, but not its offset (https://github.com/AvaloniaUI/Avalonia/issues/9363), so on a
    /// phone with three device pixels per unit a shadow would move only a third as far as in CSS.
    /// </summary>
    private static BoxShadows ScaleShadowOffsets(BoxShadows shadows, double scaling)
    {
        if (shadows.Count == 0 || scaling == 1)
        {
            return shadows;
        }

        var layers = new BoxShadow[shadows.Count];

        for (var i = 0; i < layers.Length; i++)
        {
            layers[i] = shadows[i];
            layers[i].OffsetX *= scaling;
            layers[i].OffsetY *= scaling;
        }

        return new BoxShadows(layers[0], layers[1..]);
    }
}
