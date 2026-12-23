using Avalonia;
using Avalonia.Media;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The text rendering mode that the element had before antialiased or subpixel-antialiased replaced it. TextOptions
    /// is not an Avalonia property, so there is no local value to clear.
    /// </summary>
    private static readonly AttachedProperty<TextRenderingMode?> OwnTextRenderingModeProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, TextRenderingMode?>("OwnTextRenderingMode");

    private static bool TryParseFontSmoothingUtility(string token, out TextRenderingMode mode)
    {
        mode = token switch
        {
            "antialiased" => TextRenderingMode.Antialias,
            "subpixel-antialiased" => TextRenderingMode.SubpixelAntialias,
            _ => TextRenderingMode.Unspecified,
        };

        return mode != TextRenderingMode.Unspecified;
    }

    private static void SyncFontSmoothing(AvaloniaObject element, TextRenderingMode? mode)
    {
        if (element is not Visual visual)
        {
            return;
        }

        var own = element.GetValue(OwnTextRenderingModeProperty);

        if (mode is null && own is null)
        {
            return;
        }

        var current = TextOptions.GetTextRenderingMode(visual);
        var next = mode ?? own!.Value;
        element.SetValue(OwnTextRenderingModeProperty, mode is null ? null : own ?? current);

        // Setting it draws the element again, even when it is the same.
        if (next != current)
        {
            TextOptions.SetTextRenderingMode(visual, next);
        }
    }
}
