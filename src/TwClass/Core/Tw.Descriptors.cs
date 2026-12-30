using Avalonia.Media;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// A spacing in pixels, or in <paramref name="Part"/> as a fraction of the width of the parent. An auto margin takes
    /// the space that is left over.
    /// </summary>
    private readonly record struct SpacingUtility(
        SpacingTarget Target,
        SpacingEdge Edge,
        double Pixels,
        double Part = 0,
        bool IsAuto = false);
    private readonly record struct BrushUtility(BrushTarget Target, ColorUtility Color);
    private readonly record struct SizingUtility(SizingTarget Target, double Pixels, bool Fill = false, RelativeLength? Relative = null, bool Fit = false);

    /// <summary>
    /// A font size. A relative one is a multiple of the font size of the parent.
    /// </summary>
    private readonly record struct FontSizeUtility(
        TextMetricUtility Size, TextMetricUtility? LineHeight = null, TextMetricUtility? DefaultLineHeight = null);

    private readonly record struct TextAlignUtility(TextAlignment Alignment);
    /// <summary>
    /// A text metric that is either absolute pixels or a multiple of the font size.
    /// </summary>
    private readonly record struct TextMetricUtility(double Value, bool IsRelative)
    {
        /// <summary>
        /// Stands for the metric of the parent.
        /// </summary>
        public static TextMetricUtility Inherit { get; } = new(double.NaN, true);

        public double Resolve(double fontSize) => IsRelative ? Value * fontSize : Value;
    }

    private readonly record struct UtilityDescriptor(string Prefix, SpacingTarget Target, SpacingEdge Edge);
    private readonly record struct BrushUtilityDescriptor(string Prefix, BrushTarget Target);
    private readonly record struct SizingUtilityDescriptor(string Prefix, SizingTarget Target);

    /// <summary>
    /// A radius in pixels, or in <paramref name="Part"/> as a fraction of the shorter side of the element.
    /// </summary>
    private readonly record struct CornerRadiusUtility(CornerRadiusEdge Edge, double Pixels, double Part = 0);
    private readonly record struct CornerRadiusUtilityDescriptor(string Prefix, CornerRadiusEdge Edge);
    private readonly record struct BorderWidthUtilityDescriptor(string Prefix, SpacingEdge Edge);

    private enum SpacingTarget
    {
        Margin,
        Padding,
        BorderWidth,
    }

    private enum BrushTarget
    {
        Background,
        Foreground,
        CaretBrush,
        SelectionBrush,
        DecorationBrush,
        Fill,
        Stroke,
        PlaceholderForeground,
        Accent,
        ScrollBarThumb,
        ScrollBarTrack,
    }

    private enum SizingTarget
    {
        Width,
        MinWidth,
        MaxWidth,
        Height,
        MinHeight,
        MaxHeight,
        Size,
    }

    private enum SpacingEdge
    {
        All,
        X,
        Y,
        Top,
        Right,
        Bottom,
        Left,
        Start,
        End,
        BlockStart,
        BlockEnd,
    }

    private enum CornerRadiusEdge
    {
        All,
        Top,
        Right,
        Bottom,
        Left,
        TopLeft,
        TopRight,
        BottomRight,
        BottomLeft,
        Start,
        End,
        StartStart,
        StartEnd,
        EndEnd,
        EndStart,
    }

    private static class UtilityDescriptors
    {
        public static readonly UtilityDescriptor[] All =
        [
            new("mbs-", SpacingTarget.Margin, SpacingEdge.BlockStart),
            new("mbe-", SpacingTarget.Margin, SpacingEdge.BlockEnd),
            new("pbs-", SpacingTarget.Padding, SpacingEdge.BlockStart),
            new("pbe-", SpacingTarget.Padding, SpacingEdge.BlockEnd),
            new("mx-", SpacingTarget.Margin, SpacingEdge.X),
            new("my-", SpacingTarget.Margin, SpacingEdge.Y),
            new("ms-", SpacingTarget.Margin, SpacingEdge.Start),
            new("me-", SpacingTarget.Margin, SpacingEdge.End),
            new("mt-", SpacingTarget.Margin, SpacingEdge.Top),
            new("mr-", SpacingTarget.Margin, SpacingEdge.Right),
            new("mb-", SpacingTarget.Margin, SpacingEdge.Bottom),
            new("ml-", SpacingTarget.Margin, SpacingEdge.Left),
            new("px-", SpacingTarget.Padding, SpacingEdge.X),
            new("py-", SpacingTarget.Padding, SpacingEdge.Y),
            new("ps-", SpacingTarget.Padding, SpacingEdge.Start),
            new("pe-", SpacingTarget.Padding, SpacingEdge.End),
            new("pt-", SpacingTarget.Padding, SpacingEdge.Top),
            new("pr-", SpacingTarget.Padding, SpacingEdge.Right),
            new("pb-", SpacingTarget.Padding, SpacingEdge.Bottom),
            new("pl-", SpacingTarget.Padding, SpacingEdge.Left),
            new("m-", SpacingTarget.Margin, SpacingEdge.All),
            new("p-", SpacingTarget.Padding, SpacingEdge.All),
        ];
    }

    private static class BrushUtilityDescriptors
    {
        public static readonly BrushUtilityDescriptor[] All =
        [
            new("bg-", BrushTarget.Background),
            new("text-", BrushTarget.Foreground),
            new("caret-", BrushTarget.CaretBrush),
            new("decoration-", BrushTarget.DecorationBrush),
            new("fill-", BrushTarget.Fill),
            new("stroke-", BrushTarget.Stroke),
            new("accent-", BrushTarget.Accent),
            new("scrollbar-thumb-", BrushTarget.ScrollBarThumb),
            new("scrollbar-track-", BrushTarget.ScrollBarTrack),
        ];
    }

    private static class SizingUtilityDescriptors
    {
        public static readonly SizingUtilityDescriptor[] All =
        [
            new("min-inline-", SizingTarget.MinWidth),
            new("max-inline-", SizingTarget.MaxWidth),
            new("min-block-", SizingTarget.MinHeight),
            new("max-block-", SizingTarget.MaxHeight),
            new("inline-", SizingTarget.Width),
            new("block-", SizingTarget.Height),
            new("min-w-", SizingTarget.MinWidth),
            new("max-w-", SizingTarget.MaxWidth),
            new("min-h-", SizingTarget.MinHeight),
            new("max-h-", SizingTarget.MaxHeight),
            new("size-", SizingTarget.Size),
            new("w-", SizingTarget.Width),
            new("h-", SizingTarget.Height),
        ];
    }

    private static class CornerRadiusUtilityDescriptors
    {
        public static readonly CornerRadiusUtilityDescriptor[] All =
        [
            new("rounded-ss-", CornerRadiusEdge.StartStart),
            new("rounded-se-", CornerRadiusEdge.StartEnd),
            new("rounded-ee-", CornerRadiusEdge.EndEnd),
            new("rounded-es-", CornerRadiusEdge.EndStart),
            new("rounded-s-", CornerRadiusEdge.Start),
            new("rounded-e-", CornerRadiusEdge.End),
            new("rounded-tl-", CornerRadiusEdge.TopLeft),
            new("rounded-tr-", CornerRadiusEdge.TopRight),
            new("rounded-br-", CornerRadiusEdge.BottomRight),
            new("rounded-bl-", CornerRadiusEdge.BottomLeft),
            new("rounded-t-", CornerRadiusEdge.Top),
            new("rounded-r-", CornerRadiusEdge.Right),
            new("rounded-b-", CornerRadiusEdge.Bottom),
            new("rounded-l-", CornerRadiusEdge.Left),
            new("rounded-", CornerRadiusEdge.All),
        ];
    }

    private static class BorderWidthUtilityDescriptors
    {
        public static readonly BorderWidthUtilityDescriptor[] All =
        [
            new("border-bs", SpacingEdge.BlockStart),
            new("border-be", SpacingEdge.BlockEnd),
            new("border-x", SpacingEdge.X),
            new("border-y", SpacingEdge.Y),
            new("border-s", SpacingEdge.Start),
            new("border-e", SpacingEdge.End),
            new("border-t", SpacingEdge.Top),
            new("border-r", SpacingEdge.Right),
            new("border-b", SpacingEdge.Bottom),
            new("border-l", SpacingEdge.Left),
            new("border", SpacingEdge.All),
        ];
    }
}
