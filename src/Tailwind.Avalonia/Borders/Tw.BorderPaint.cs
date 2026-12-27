using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.Media;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Draws the sides of a border, so that they can be fitted again when the size of the element changes.
    /// </summary>
    private static readonly AttachedProperty<BorderPainter?> BorderPainterProperty =
        AvaloniaProperty.RegisterAttached<Tw, DrawingBrush, BorderPainter?>("BorderPainter");

    /// <summary>
    /// A value for each side, in the coordinates of the element.
    /// </summary>
    private readonly record struct FourSides<T>(T Left, T Top, T Right, T Bottom)
    {
        public bool IsUniform =>
            EqualityComparer<T>.Default.Equals(Left, Top) &&
            EqualityComparer<T>.Default.Equals(Left, Right) &&
            EqualityComparer<T>.Default.Equals(Left, Bottom);

        /// <summary>
        /// Replaces the sides that an edge stands for. The edge has to be one from <see cref="ToOwnSide"/>.
        /// </summary>
        public FourSides<T> With(SpacingEdge edge, T value) => new(
            edge is SpacingEdge.All or SpacingEdge.X or SpacingEdge.Left ? value : Left,
            edge is SpacingEdge.All or SpacingEdge.Y or SpacingEdge.Top or SpacingEdge.BlockStart ? value : Top,
            edge is SpacingEdge.All or SpacingEdge.X or SpacingEdge.Right ? value : Right,
            edge is SpacingEdge.All or SpacingEdge.Y or SpacingEdge.Bottom or SpacingEdge.BlockEnd ? value : Bottom);

        public FourSides<TResult> Select<TResult>(Func<T, TResult> convert) =>
            new(convert(Left), convert(Top), convert(Right), convert(Bottom));
    }

    /// <summary>
    /// What border-* asks for besides the width. A side without a color class is null.
    /// </summary>
    private sealed class BorderState
    {
        public FourSides<ColorUtility?> Colors { get; set; }

        public string? Style { get; set; }
    }

    /// <summary>
    /// Whether a style is more than the solid line that Avalonia draws. With none and hidden there is no border at all.
    /// </summary>
    private static bool IsDrawnStyle(string? style) => style is "dashed" or "dotted" or "double";

    private static bool TryParseLineStyle(string value, [NotNullWhen(true)] out string? style)
    {
        style = value is "solid" or "dashed" or "dotted" or "double" or "none" ? value : null;
        return style is not null;
    }

    private static bool TryApplyBorderToken(string token, AvaloniaObject element, BorderState state)
    {
        if (!TryStripPrefix(token, "border-", out var value) || token.Contains(':'))
        {
            return false;
        }

        // A hidden border only differs from none in a table with collapsed borders.
        if (TryParseLineStyle(value == "hidden" ? "none" : value, out var style))
        {
            state.Style = style;
            return true;
        }

        foreach (var (prefix, edge) in BorderWidthUtilityDescriptors.All)
        {
            if (TryStripPrefix(token, prefix + "-", out var name) && TryParseColorUtility(name, out var color))
            {
                state.Colors = state.Colors.With(ToOwnSide(edge, element, isOutside: false), color);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The brush that the application or the theme gave the border, also while a drawn border replaces it.
    /// </summary>
    private static IBrush? OwnBorderBrushOf(AvaloniaObject element) =>
        FindKeywordProperty(element.GetType(), BorderBrushName) is { } property && element.GetValue(property) is IBrush brush
            ? PainterOf(brush) is { } painter ? painter.OwnBrush : brush
            : null;

    private static BorderPainter? PainterOf(object? brush) => (brush as DrawingBrush)?.GetValue(BorderPainterProperty);

    private static DrawingBrush BuildBorderBrush(AvaloniaObject element, FourSides<IBrush?> brushes, string? style, IBrush? ownBrush)
    {
        var property = FindKeywordProperty(element.GetType(), BorderBrushName)!;
        var isOwnBrushLocal = PainterOf(element.GetValue(property))?.IsOwnBrushLocal ??
            element.GetDiagnostic(property).Priority is BindingPriority.LocalValue or BindingPriority.Animation;
        var painter = new BorderPainter(element, brushes, style, ownBrush, isOwnBrushLocal);
        var brush = new DrawingBrush { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top };
        brush.SetValue(BorderPainterProperty, painter);
        painter.Paint(brush);
        return brush;
    }

    /// <summary>
    /// The pen for a line style. Dash lengths are multiples of the line width, as browsers choose them. Dots are round.
    /// </summary>
    /// <param name="brush">What the line is drawn with.</param>
    /// <param name="width">The width of the line.</param>
    /// <param name="style">The style; everything but dashed and dotted is a solid line.</param>
    /// <param name="length">The length of the line, which then gets a whole number of dashes.</param>
    /// <param name="isClosed">Whether a gap follows the last dash.</param>
    private static Pen CreateLinePen(IBrush? brush, double width, string? style, double? length = null, bool isClosed = true)
    {
        double[]? dashes = style switch
        {
            "dashed" => width >= 3 ? [2, 1] : [3, 2],
            "dotted" => [0, 2],
            _ => null,
        };

        if (dashes is null)
        {
            return new Pen(brush, width);
        }

        if (length / width is { } units and > 0)
        {
            var period = dashes.Sum();

            if (!isClosed && style == "dashed")
            {
                units += dashes[1];
            }

            var fit = units / Math.Max(1, Math.Round(units / period)) / period;
            dashes = [.. dashes.Select(dash => dash * fit)];
        }

        return new Pen(brush, width, new DashStyle(dashes, 0), style == "dotted" ? PenLineCap.Round : PenLineCap.Flat);
    }

    /// <summary>
    /// Draws a border as a picture of the whole element, of which Avalonia shows the part where the border is.
    /// </summary>
    private sealed class BorderPainter(AvaloniaObject element, FourSides<IBrush?> brushes, string? style, IBrush? ownBrush, bool isOwnBrushLocal)
    {
        private (Size Size, Thickness Width, CornerRadius Corners)? _painted;

        public FourSides<IBrush?> Brushes { get; } = brushes;

        /// <summary>
        /// The brush that the element has without its classes.
        /// </summary>
        public IBrush? OwnBrush { get; set; } = ownBrush;

        /// <summary>
        /// Whether the application set that brush on the element itself. The drawn one then took its place, and this is the
        /// only record of it.
        /// </summary>
        public bool IsOwnBrushLocal { get; } = isOwnBrushLocal;

        public void Paint(DrawingBrush brush)
        {
            var size = SizeOf(element);
            var width = ValueOf<Thickness>("BorderThickness");
            var corners = ValueOf<CornerRadius>(CornerRadiusName);

            if (_painted == (size, width, corners))
            {
                return;
            }

            _painted = (size, width, corners);
            brush.SourceRect = new RelativeRect(AreaOf(size, width, corners), RelativeUnit.Absolute);
            brush.Drawing = Draw(size, width, corners);
        }

        /// <summary>
        /// The box around the visible sides, which is where Avalonia puts a brush. A single side is a strip, which reaches
        /// around the corners when they are round.
        /// </summary>
        private static Rect AreaOf(Size size, Thickness width, CornerRadius corners)
        {
            var box = new Rect(size);

            return width switch
            {
                { Left: 0, Right: 0, Bottom: 0 } => box.WithHeight(
                    Depth(width.Top, size.Height, (corners.TopLeft, corners.BottomLeft), (corners.TopRight, corners.BottomRight))),
                { Left: 0, Right: 0, Top: 0 } => LastPart(box, height:
                    Depth(width.Bottom, size.Height, (corners.BottomLeft, corners.TopLeft), (corners.BottomRight, corners.TopRight))),
                { Top: 0, Bottom: 0, Right: 0 } => box.WithWidth(
                    Depth(width.Left, size.Width, (corners.TopLeft, corners.TopRight), (corners.BottomLeft, corners.BottomRight))),
                { Top: 0, Bottom: 0, Left: 0 } => LastPart(box, width:
                    Depth(width.Right, size.Width, (corners.TopRight, corners.TopLeft), (corners.BottomRight, corners.BottomLeft))),
                _ => box,
            };

            static Rect LastPart(Rect box, double? width = null, double? height = null) => new(
                box.Width - (width ?? box.Width),
                box.Height - (height ?? box.Height),
                width ?? box.Width,
                height ?? box.Height);

            // Each pair has the radius at the side itself and the one across. Where both do not fit, Avalonia shrinks them
            // differently inside and outside, which leaves something of the border everywhere.
            static double Depth(double line, double length, params ReadOnlySpan<(double Near, double Across)> pairs)
            {
                var depth = line;

                foreach (var (near, across) in pairs)
                {
                    var reach = near > 0 ? near + (line / 2) : 0;

                    if (reach + across > length)
                    {
                        return length;
                    }

                    depth = Math.Max(depth, reach);
                }

                return Math.Min(depth, length);
            }
        }

        private T ValueOf<T>(string propertyName)
            where T : struct =>
            FindKeywordProperty(element.GetType(), propertyName) is { } property && element.GetValue(property) is T value ? value : default;

        private DrawingGroup Draw(Size size, Thickness width, CornerRadius corners)
        {
            var drawings = new DrawingGroup();
            var sides = new[]
            {
                (Brush: Brushes.Top, Width: width.Top, Region: 0),
                (Brush: Brushes.Right, Width: width.Right, Region: 1),
                (Brush: Brushes.Bottom, Width: width.Bottom, Region: 2),
                (Brush: Brushes.Left, Width: width.Left, Region: 3),
            };

            if (size.Width <= 0 || size.Height <= 0 || width == default)
            {
                return drawings;
            }

            var regions = RegionsOf(size, width);
            var isDrawnStyle = IsDrawnStyle(style);

            // Sides that look the same are drawn at once, so that no seam shows between them.
            foreach (var group in sides
                .Where(static side => side.Width > 0 && side.Brush is not null)
                .GroupBy(side => (Signature: SignatureOf(side.Brush), Width: isDrawnStyle ? side.Width : 0)))
            {
                var brush = group.First().Brush;
                var isWhole = group.Count() == regions.Length;
                Geometry region = isWhole ? new RectangleGeometry(new Rect(size)) : Combine(group.Select(side => regions[side.Region]));

                if (!isDrawnStyle)
                {
                    drawings.Children.Add(new GeometryDrawing { Brush = brush, Geometry = region });
                    continue;
                }

                var lines = new DrawingGroup { ClipGeometry = isWhole ? null : region };
                drawings.Children.Add(lines);

                if (isWhole || corners != default)
                {
                    AddOutlines(lines, brush, group.Key.Width, size, width, corners);
                    continue;
                }

                foreach (var side in group)
                {
                    AddStraightLines(lines, brush, side.Width, size, side.Region);
                }
            }

            return drawings;
        }

        /// <summary>
        /// The lines of one side, from corner to corner. The caller cuts off what belongs to the sides next to it.
        /// </summary>
        private void AddStraightLines(DrawingGroup lines, IBrush? brush, double lineWidth, Size size, int region)
        {
            if (style == "double")
            {
                var part = lineWidth / 3;
                lines.Children.Add(Line(new Pen(brush, part), part / 2, 0));
                lines.Children.Add(Line(new Pen(brush, part), lineWidth - (part / 2), 0));
                return;
            }

            // The line begins and ends with a whole dot, or with a dash.
            var length = region is 0 or 2 ? size.Width : size.Height;
            var isDotted = style == "dotted";
            var pen = CreateLinePen(brush, lineWidth, style, isDotted ? length - lineWidth : length, isClosed: false);
            lines.Children.Add(Line(pen, lineWidth / 2, isDotted ? lineWidth / 2 : 0));

            GeometryDrawing Line(IPen pen, double distance, double indent)
            {
                var rect = new Rect(size).Deflate(region is 0 or 2 ? new Thickness(indent, distance) : new Thickness(distance, indent));
                var (start, end) = region switch
                {
                    0 => (rect.TopLeft, rect.TopRight),
                    1 => (rect.TopRight, rect.BottomRight),
                    2 => (rect.BottomLeft, rect.BottomRight),
                    _ => (rect.TopLeft, rect.BottomLeft),
                };

                return new GeometryDrawing { Pen = pen, Geometry = new LineGeometry(start, end) };
            }
        }

        /// <summary>
        /// The lines around the whole element. The caller cuts off what belongs to other sides.
        /// </summary>
        private void AddOutlines(DrawingGroup lines, IBrush? brush, double lineWidth, Size size, Thickness width, CornerRadius corners)
        {
            if (style == "double")
            {
                var part = lineWidth / 3;
                lines.Children.Add(Line(new Pen(brush, part), 1.0 / 6));
                lines.Children.Add(Line(new Pen(brush, part), 5.0 / 6));
                return;
            }

            var middle = new Rect(size).Deflate(width * 0.5);
            var radius = RadiusFor(middle, 0);
            var length = (2 * (middle.Width + middle.Height)) - ((8 - (2 * Math.PI)) * radius);
            lines.Children.Add(Line(CreateLinePen(brush, lineWidth, style, length), 0.5));

            // A line at a part of the border width, from the outer edge. Avalonia applies the radius to the middle.
            GeometryDrawing Line(IPen pen, double part)
            {
                var rect = new Rect(size).Deflate(width * part);
                var corner = RadiusFor(rect, (0.5 - part) * lineWidth);
                return new GeometryDrawing { Pen = pen, Geometry = new RectangleGeometry(rect, corner, corner) };
            }

            double RadiusFor(Rect rect, double difference)
            {
                var own = corners.TopLeft;
                return own > 0 ? Math.Clamp(own + difference, 0, Math.Min(rect.Width, rect.Height) / 2) : 0;
            }
        }

        /// <summary>
        /// Splits the element into the areas of the top, right, bottom and left side. As in a browser, two sides meet on a
        /// line from the outer to the inner corner.
        /// </summary>
        private static Point[][] RegionsOf(Size size, Thickness width)
        {
            var reach = Math.Min(size.Width / (width.Left + width.Right), size.Height / (width.Top + width.Bottom));
            var inner = new Rect(size).Deflate(width * reach);
            var (topLeft, topRight) = (new Point(0, 0), new Point(size.Width, 0));
            var (bottomLeft, bottomRight) = (new Point(0, size.Height), new Point(size.Width, size.Height));

            return
            [
                [topLeft, topRight, inner.TopRight, inner.TopLeft],
                [topRight, bottomRight, inner.BottomRight, inner.TopRight],
                [bottomRight, bottomLeft, inner.BottomLeft, inner.BottomRight],
                [bottomLeft, topLeft, inner.TopLeft, inner.BottomLeft],
            ];
        }

        private static StreamGeometry Combine(IEnumerable<Point[]> regions)
        {
            var geometry = new StreamGeometry();
            using var context = geometry.Open();
            context.SetFillRule(FillRule.NonZero);

            foreach (var region in regions)
            {
                context.BeginFigure(region[0], isFilled: true);

                foreach (var point in region.Skip(1))
                {
                    context.LineTo(point);
                }

                context.EndFigure(isClosed: true);
            }

            return geometry;
        }
    }
}
