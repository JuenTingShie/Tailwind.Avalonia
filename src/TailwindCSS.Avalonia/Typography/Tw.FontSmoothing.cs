using Avalonia;
using Avalonia.Media;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The text rendering mode that the element had before antialiased or subpixel-antialiased replaced it, and the one
    /// of the class. TextOptions is not an Avalonia property, so there is no local value to clear.
    /// </summary>
    private static readonly AttachedProperty<(TextRenderingMode Own, TextRenderingMode Applied)?> ReplacedTextRenderingModeProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, (TextRenderingMode Own, TextRenderingMode Applied)?>("ReplacedTextRenderingMode");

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

        var replaced = element.GetValue(ReplacedTextRenderingModeProperty);

        if (mode is null && replaced is null)
        {
            return;
        }

        // Another mode than the one of the class is from the application, which set it in the meantime.
        var current = TextOptions.GetTextRenderingMode(visual);
        var own = replaced is { } before && before.Applied == current ? before.Own : current;
        var next = mode ?? own;
        element.SetValue(ReplacedTextRenderingModeProperty, mode is null ? null : (own, next));

        // Setting it draws the element again, even when it is the same.
        if (next != current)
        {
            TextOptions.SetTextRenderingMode(visual, next);
        }
    }
}
