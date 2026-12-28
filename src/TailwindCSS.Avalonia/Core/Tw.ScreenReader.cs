using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    private const string SrOnly = "sr-only";

    private const string NotSrOnly = "not-sr-only";

    /// <summary>
    /// Hides an element but leaves it in the automation tree, which IsVisible would take it out of. Avalonia cannot take
    /// an element out of the layout like position: absolute, but the negative margin makes up for the 1px size. These
    /// values replace those of other classes, which would make it take up space again.
    /// </summary>
    private static void AddSrOnlyValues(Control control, Dictionary<string, object> values)
    {
        values["Width"] = 1d;
        values["Height"] = 1d;

        // Themes give some controls a smallest size, such as CheckBox.
        values["MinWidth"] = 0d;
        values["MinHeight"] = 0d;
        values["Margin"] = new Thickness(-1);
        values["ClipToBounds"] = true;
        values["Clip"] = new DeferredValue(SrOnly, static () => new RectangleGeometry());

        // The adorner layer would draw the focus outline without the clip.
        values["FocusAdorner"] = NoFocusAdorner;

        SetIfSupported(control, values, "Padding", default(Thickness));
        SetIfSupported(control, values, "BorderThickness", default(Thickness));
        SetIfSupported(control, values, "TextWrapping", TextWrapping.NoWrap);
    }

    private static void SetIfSupported(Control control, Dictionary<string, object> values, string propertyName, object value)
    {
        if (FindKeywordProperty(control.GetType(), propertyName) is not null)
        {
            values[propertyName] = value;
        }
        else
        {
            values.Remove(propertyName);
        }
    }
}
