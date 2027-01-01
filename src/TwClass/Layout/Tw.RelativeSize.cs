using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// Makes up for floating point errors before a size is rounded down, such as 0.07 * 100 = 7.000000000000001.
    /// </summary>
    private const double SizeTolerance = 1e-6;

    /// <summary>
    /// What a relative size is a part of.
    /// </summary>
    private enum RelativeTo
    {
        /// <summary>
        /// The space inside the parent, in the direction of the property that is set.
        /// </summary>
        Parent,
        ViewportWidth,
        ViewportHeight,

        /// <summary>
        /// The width inside the nearest container, or of the window when there is none.
        /// </summary>
        ContainerWidth,

        /// <summary>
        /// The height inside the nearest @container-size, or of the window when there is none.
        /// </summary>
        ContainerHeight,

        /// <summary>
        /// The size of the canvas, or the panel or grid for absolute, around the element, in the direction of the property that is set.
        /// </summary>
        Canvas,

        /// <summary>
        /// What the ScrollViewer around the element shows of its content, for the offsets of sticky.
        /// </summary>
        ScrollPort,

        /// <summary>
        /// The size of the element itself, in the direction of the property that is set.
        /// </summary>
        Element,

        /// <summary>
        /// The width or height of the element itself, whichever is smaller.
        /// </summary>
        ShorterSide,

        /// <summary>
        /// The width of the element when its height is set and the other way around, for aspect-*.
        /// </summary>
        OtherSide,

        /// <summary>
        /// The space the element itself may take up, for the tracks of a grid.
        /// </summary>
        OwnSpace,

        /// <summary>
        /// The space of the FlexPanel around the element in its own direction, for basis-*.
        /// </summary>
        FlexSpace,

        /// <summary>
        /// The width the container class allows in a window as wide as this one.
        /// </summary>
        Breakpoint,

        /// <summary>
        /// The height of one line of text in the element.
        /// </summary>
        LineHeight,

        /// <summary>
        /// Not a length but the number of tracks in the grid around the element, to count lines from the end.
        /// </summary>
        TrackCount,

        /// <summary>
        /// Not a length but the direction of the FlexPanel around the element: 1 for a column and 0 for a row.
        /// </summary>
        FlexDirection,
    }

    /// <summary>
    /// The horizontal half of a transform in the list of relative sizes. It is not a property of its own.
    /// </summary>
    private const string TranslateXName = "TranslateX";

    /// <summary>
    /// The vertical half of a transform in the list of relative sizes. It is not a property of its own.
    /// </summary>
    private const string TranslateYName = "TranslateY";

    /// <summary>
    /// A size that is only known from the layout: w-1/2, w-[50%], w-screen, left-1/2, translate-x-full. A calculation
    /// takes the place of the factor.
    /// </summary>
    private readonly record struct RelativeLength(double Factor, RelativeTo Basis, LayoutCalculation? Calculation = null)
    {
        public double Of(double whole) => Calculation?.Of(whole) ?? (whole * Factor);

        public RelativeLength Negate() => this with { Factor = -Factor, Calculation = Calculation?.Negate() };
    }

    /// <summary>
    /// A relative size with the pixels it stood for when it was last looked up.
    /// </summary>
    private readonly record struct RelativeSize(RelativeLength Length, double Pixels);

    /// <summary>
    /// Parses a fraction, a viewport size or a percentage or viewport unit in brackets.
    /// </summary>
    private static bool TryParseRelativeLength(string value, SizingTarget target, out RelativeLength length)
    {
        length = default;

        if (TryParseFraction(value, out var fraction))
        {
            length = new RelativeLength(fraction, RelativeTo.Parent);
            return true;
        }

        if (TryParseCalculation(value, RelativeTo.Parent, out length))
        {
            return true;
        }

        if (TryUnwrapArbitrary(value, out var content))
        {
            var unitStart = content.AsSpan().LastIndexOfAnyInRange('0', '9') + 1;

            if (unitStart == 0 ||
                BasisOfUnit(content[unitStart..]) is not { } unitBasis ||
                !TryParseFactor(content[..unitStart], out var percent))
            {
                return false;
            }

            length = new RelativeLength(percent / 100, unitBasis);
            return true;
        }

        if (value == "lh" && target is SizingTarget.Height or SizingTarget.MinHeight or SizingTarget.MaxHeight)
        {
            length = new RelativeLength(1, RelativeTo.LineHeight);
            return true;
        }

        // Tailwind has no size-screen, because "screen" is another length for a width than for a height.
        var basis = (value, target) switch
        {
            ("screen", SizingTarget.Size) or ("vw" or "vh" or "cqw" or "cqi" or "cqh" or "cqb", _) => null,
            ("screen", _) => IsHorizontal(target) ? RelativeTo.ViewportWidth : RelativeTo.ViewportHeight,
            _ => BasisOfUnit(value),
        };

        length = new RelativeLength(1, basis ?? default);
        return basis is not null;
    }

    /// <summary>
    /// Parses the relative values of offsets and translations: a fraction, "full" or a percentage in brackets.
    /// </summary>
    private static bool TryParsePart(string value, out double part)
    {
        if (value == "full")
        {
            part = 1;
            return true;
        }

        return TryParseFraction(value, out part) || TryParsePercentage(value, out part);
    }

    /// <summary>
    /// Parses a percentage in brackets, which can be negative: [12.5%] is 0.125.
    /// </summary>
    private static bool TryParsePercentage(string value, out double part)
    {
        part = default;

        if (!TryUnwrapArbitrary(value, out var content) ||
            !content.EndsWith('%') ||
            !TryParseSignedNumber(content[..^1], out var percent))
        {
            return false;
        }

        part = percent / 100;
        return true;
    }

    // The large, small and dynamic viewports differ by the toolbars of a mobile browser. A window has no such thing.
    private static RelativeTo? BasisOfUnit(string unit) => unit switch
    {
        "%" => RelativeTo.Parent,
        "vw" or "dvw" or "lvw" or "svw" => RelativeTo.ViewportWidth,
        "vh" or "dvh" or "lvh" or "svh" => RelativeTo.ViewportHeight,
        "cqw" or "cqi" => RelativeTo.ContainerWidth,
        "cqh" or "cqb" => RelativeTo.ContainerHeight,
        _ => null,
    };

    private static bool IsHorizontal(SizingTarget target) =>
        target is SizingTarget.Width or SizingTarget.MinWidth or SizingTarget.MaxWidth;

    /// <summary>
    /// Looks up how many pixels a relative size is right now. While that is unknown, the result is the value that stands
    /// for "not set", as CSS does for a percentage of a size that depends on the content.
    /// </summary>
    private static double MeasureRelativeSize(AvaloniaObject element, string propertyName, RelativeLength length)
    {
        // As in CSS, the top and bottom of a margin or padding are a part of the width too.
        var isHorizontal = propertyName is
            not ("Height" or "MinHeight" or "MaxHeight" or "Canvas.Top" or "Canvas.Bottom" or TranslateYName
                or GridRow or GridRowSpan or GridRowDefinitions or GridAutoRows);
        var basis = element is not Layoutable layoutable
            ? double.NaN
            : length.Basis switch
            {
                RelativeTo.ViewportWidth => ViewportOf(layoutable)?.Width ?? double.NaN,
                RelativeTo.ViewportHeight => ViewportOf(layoutable)?.Height ?? double.NaN,
                RelativeTo.ContainerWidth => SpaceInContainerOrViewport(layoutable, isHorizontal: true),
                RelativeTo.ContainerHeight => SpaceInContainerOrViewport(layoutable, isHorizontal: false),
                RelativeTo.Canvas => layoutable.GetVisualParent() is { } parent && (parent is Canvas || CanPlaceAbsolutely(parent)) ? Along(parent.Bounds.Size, isHorizontal) : double.NaN,
                RelativeTo.ScrollPort => ScrollPortOf(layoutable) is { } port ? Along(port.Area.Size, isHorizontal) : double.NaN,
                RelativeTo.Element => Along(layoutable.Bounds.Size, isHorizontal),
                RelativeTo.ShorterSide => Math.Min(layoutable.Bounds.Width, layoutable.Bounds.Height),
                RelativeTo.OtherSide => SideForAspectRatio(layoutable, !isHorizontal),
                RelativeTo.OwnSpace => SpaceOf(layoutable, isHorizontal),
                RelativeTo.Breakpoint => ViewportOf(layoutable) is { } viewport ? ContainerWidthIn(viewport.Width) : double.NaN,
                RelativeTo.LineHeight => LineHeightOf(layoutable),
                RelativeTo.TrackCount => TrackCountAround(layoutable, isHorizontal),
                RelativeTo.FlexSpace => layoutable.GetVisualParent() is FlexPanel panel ? SpaceOf(panel, !IsInFlexColumn(layoutable)) : double.NaN,
                RelativeTo.FlexDirection => IsInFlexColumn(layoutable) ? 1 : 0,
                _ => SpaceInParent(layoutable, isHorizontal),
            };

        if (!double.IsFinite(basis))
        {
            return propertyName switch
            {
                "MinWidth" or "MinHeight" or "Margin" or "Padding" or TextIndentName or CornerRadiusName or TranslateXName or TranslateYName => 0,
                "MaxWidth" or "MaxHeight" => double.PositiveInfinity,
                _ => double.NaN,
            };
        }

        // A transform is not part of the layout, so nothing rounds it. A line would be cut off if it lost a part of a
        // pixel. Tracks are rounded one by one.
        var pixels = length.Of(basis);

        // CSS takes 0 for the result of a calculation that is too small for a size.
        if (length.Calculation is not null && propertyName is "Width" or "Height" or "MinWidth" or "MinHeight" or "MaxWidth" or "MaxHeight")
        {
            pixels = Math.Max(pixels, 0);
        }

        return !IsSizeOfUnits(propertyName) && length.Basis is RelativeTo.Parent or RelativeTo.ViewportWidth or RelativeTo.ViewportHeight or RelativeTo.Canvas or RelativeTo.ScrollPort or
            RelativeTo.ContainerWidth or RelativeTo.ContainerHeight
            ? RoundDown((Layoutable)element, pixels)
            : pixels;
    }

    // Avalonia rounds a size up to whole device pixels, so three times w-1/3 would not fit in a row. A negative margin or
    // offset gets smaller too.
    private static double RoundDown(Layoutable element, double pixels)
    {
        if (!element.UseLayoutRounding)
        {
            return pixels;
        }

        var scale = LayoutHelper.GetLayoutScale(element);
        return Math.CopySign(Math.Floor((Math.Abs(pixels) * scale) + SizeTolerance) / scale, pixels);
    }

    // A popup is a top level of its own that is as large as its content; the window it belongs to is the viewport.
    private static Size? ViewportOf(Visual element)
    {
        var topLevel = TopLevel.GetTopLevel(element);

        while (topLevel is PopupRoot popup)
        {
            topLevel = popup.ParentTopLevel;
        }

        return topLevel?.ClientSize;
    }

    private static double SpaceInContainerOrViewport(Layoutable element, bool isHorizontal) =>
        FindContainer(element, name: string.Empty, isHorizontal) is { } container
            ? SpaceInContainer(container, isHorizontal) ?? double.NaN
            : ViewportOf(element) is { } viewport ? Along(viewport, isHorizontal) : double.NaN;

    /// <summary>
    /// The space the parent offers its child, not counting its padding and border. NaN when it is not known.
    /// </summary>
    /// <remarks>
    /// This comes from the measure constraints instead of the size of the parent. Constraints are handed down from the
    /// window, whereas the size of a parent can follow from this very child, which would then shrink with every layout.
    /// </remarks>
    private static double SpaceInParent(Layoutable element, bool isHorizontal)
    {
        // A FlexPanel measures its children again with their length after growing and shrinking, which can follow from the
        // percentage.
        if (element.GetVisualParent() is FlexPanel panel &&
            isHorizontal == (panel.Direction is FlexDirection.Row or FlexDirection.RowReverse) &&
            SpaceOf(panel, isHorizontal) is var space &&
            double.IsFinite(space))
        {
            return space;
        }

        var offered = OfferedTo(element, isHorizontal);

        // A stack, a canvas and a scroll viewer do not limit their children, but have a size themselves. So does a grid,
        // but there an unlimited child is in a track that is sized by its content.
        if (!double.IsPositiveInfinity(offered) || element.GetVisualParent() is not Layoutable parent || parent is Grid)
        {
            return offered;
        }

        var inner = parent is ContentPresenter presenter
            ? Along(presenter.Padding, isHorizontal) + Along(presenter.BorderThickness, isHorizontal)
            : 0;
        return Math.Max(SpaceOf(parent, isHorizontal) - inner, 0);
    }

    /// <summary>
    /// The size an element has or could grow to, without its margin. NaN or infinite when it is not known.
    /// </summary>
    private static double SpaceOf(Layoutable element, bool isHorizontal)
    {
        var own = isHorizontal ? element.Width : element.Height;

        if (double.IsNaN(own))
        {
            own = OfferedTo(element, isHorizontal) - Along(element.Margin, isHorizontal);
        }

        var (min, max) = isHorizontal ? (element.MinWidth, element.MaxWidth) : (element.MinHeight, element.MaxHeight);
        return Math.Max(Math.Max(Math.Min(own, max), min), 0);
    }

    private static double OfferedTo(Layoutable element, bool isHorizontal) =>
        LayoutInformation.GetPreviousMeasureConstraint(element) is { } constraint
            ? isHorizontal ? constraint.Width : constraint.Height
            : double.NaN;

    // The container class makes an element as wide as the largest breakpoint that fits in the window.
    private static double ContainerWidthIn(double viewportWidth) =>
        ThemeVariables.Current.Breakpoints.Values.Where(width => width <= viewportWidth).DefaultIfEmpty(double.PositiveInfinity).Max();

    /// <summary>
    /// The height of a line of text: the line height that applies to the element, or else the one its font asks for.
    /// </summary>
    private static double LineHeightOf(Layoutable element, double? fontSize = null)
    {
        var lineHeight = element.GetValue(TextBlock.LineHeightProperty);

        if (!double.IsNaN(lineHeight))
        {
            return lineHeight;
        }

        var typeface = new Typeface(
            element.GetValue(TextElement.FontFamilyProperty),
            element.GetValue(TextElement.FontStyleProperty),
            element.GetValue(TextElement.FontWeightProperty),
            element.GetValue(TextElement.FontStretchProperty));

        if (!FontManager.Current.TryGetGlyphTypeface(typeface, out var glyphs))
        {
            return double.NaN;
        }

        var metrics = glyphs.Metrics;
        return (fontSize ?? element.GetValue(TextElement.FontSizeProperty)) * metrics.LineSpacing / metrics.DesignEmHeight;
    }

    private static double Along(Size size, bool isHorizontal) => isHorizontal ? size.Width : size.Height;

    private static double Along(Thickness thickness, bool isHorizontal) =>
        isHorizontal ? thickness.Left + thickness.Right : thickness.Top + thickness.Bottom;
}
