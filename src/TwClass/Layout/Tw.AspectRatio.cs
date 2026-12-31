using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using TwClass.Core;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// Parses aspect-square, aspect-video, aspect-3/2, aspect-8.5/11, aspect-[4/3], aspect-[1.5] and aspect-auto, which is 0.
    /// </summary>
    private static bool TryParseAspectRatio(string token, out double ratio)
    {
        ratio = default;

        if (!TryStripPrefix(token, "aspect-", out var value))
        {
            return false;
        }

        switch (value)
        {
            case "auto":
                return true;

            case "square":
                ratio = 1;
                return true;

            case "video":
                ratio = 16.0 / 9;
                return true;
        }

        if (!TryUnwrapArbitrary(value, out var content))
        {
            // Unlike in w-1/2, the numbers can have quarters.
            if (value.Split('/') is not [var across, var down] ||
                !ClassNumber.TryParseQuarters(across, out var wide) ||
                !ClassNumber.TryParseQuarters(down, out var high) ||
                wide == 0 ||
                high == 0)
            {
                return false;
            }

            ratio = wide / high;
            return true;
        }

        var sides = content.Split('/');
        var height = 1.0;

        if (sides.Length > 2 ||
            !TryParseSignedNumber(sides[0].Trim('_'), out var width) ||
            (sides.Length == 2 && !TryParseSignedNumber(sides[1].Trim('_'), out height)) ||
            width <= 0 ||
            height <= 0)
        {
            return false;
        }

        ratio = width / height;
        return double.IsFinite(ratio) && ratio > 0;
    }

    /// <summary>
    /// Whether the application itself gave the element a width or height, instead of a class.
    /// </summary>
    private static bool HasOwnSize(Layoutable element, StyledProperty<double> property) =>
        element.IsSet(property) &&
        !double.IsNaN(element.GetValue(property)) &&
        element.GetValue(ElementStateProperty)?.HasApplied(property.Name) != true;

    /// <summary>
    /// The width or height that the other side follows for aspect-*. NaN before the first layout.
    /// </summary>
    /// <remarks>
    /// For an element that fills its parent this is the place it got and not its own size, which can follow from the side
    /// that is set: an image gets narrower when it becomes less high, and would shrink with every layout.
    /// </remarks>
    private static double SideForAspectRatio(Layoutable element, bool isHorizontal)
    {
        var own = isHorizontal ? element.Width : element.Height;
        var margin = Along(element.Margin, isHorizontal);
        var fillsParent = isHorizontal
            ? element.HorizontalAlignment == HorizontalAlignment.Stretch
            : element.VerticalAlignment == VerticalAlignment.Stretch;

        if (double.IsNaN(own))
        {
            if (element is Image { Source.Size: var picture } && !(fillsParent && LimitsChildren(element.GetVisualParent(), isHorizontal)))
            {
                own = Math.Min(Along(picture, isHorizontal), OfferedTo(element, isHorizontal) - margin);
            }
            else if (fillsParent && LayoutInformation.GetPreviousArrangeBounds(element) is { } place)
            {
                own = Along(place.Size, isHorizontal) - margin;
            }
            else
            {
                own = Along(element.Bounds.Size, isHorizontal);
            }
        }

        var (min, max) = isHorizontal ? (element.MinWidth, element.MaxWidth) : (element.MinHeight, element.MaxHeight);
        own = Math.Max(Math.Min(own, max), min);
        return own > 0 ? own : double.NaN;
    }

    // In these panels the place of a child is as large as the child itself.
    private static bool LimitsChildren(Visual? parent, bool isHorizontal) => parent switch
    {
        WrapPanel or FlexPanel or Canvas => false,
        StackPanel { Orientation: var orientation } => orientation == Orientation.Horizontal != isHorizontal,
        _ => true,
    };
}
