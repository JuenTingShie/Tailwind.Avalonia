using System.Collections.Concurrent;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    private const string CursorName = "Cursor";

    private static readonly ConcurrentDictionary<(CursorShape Shape, double Scaling), Cursor> DrawnCursors = new();

    private enum CursorShape
    {
        OpenHand,
        ClosedHand,
        ZoomIn,
        ZoomOut,
        ContextMenu,
        Cell,
        VerticalText,
    }

    /// <summary>
    /// A cursor that Avalonia has no name for, drawn here: black and white, so that it shows on any background.
    /// </summary>
    private sealed record DrawnCursor(CursorShape Shape)
    {
        private const double Side = 32;

        private static readonly Point[] OpenFingers = [new(11.5, 8), new(15.5, 6), new(19.5, 7), new(23.5, 10)];

        private static readonly Point[] ClosedFingers = [new(11.5, 13.5), new(15.5, 12.5), new(19.5, 13), new(23.5, 14.5)];

        /// <summary>
        /// The point of the picture that clicks.
        /// </summary>
        private Point HotSpot => Shape switch
        {
            CursorShape.ZoomIn or CursorShape.ZoomOut => new Point(13, 13),
            CursorShape.ContextMenu => new Point(4, 3),
            _ => new Point(16, 16),
        };

        public DeferredValue ToValue(AvaloniaObject element)
        {
            // Windows and Linux show a pixel of the picture as one of the screen, a browser and macOS as one unit.
            var scaling = OperatingSystem.IsWindows() || OperatingSystem.IsLinux() ? RenderScalingOf(element) : 1;
            return new DeferredValue((this, scaling), () =>
                TryResolveKeywordValue(element, CursorName, (Func<object>)(() => Create(scaling)), out var cursor) ? cursor : null);
        }

        private Cursor Create(double scaling) => DrawnCursors.GetOrAdd((Shape, scaling), key =>
        {
            using var picture = Draw(key.Scaling);
            return new Cursor(picture, PixelPoint.FromPoint(HotSpot, key.Scaling));
        });

        private RenderTargetBitmap Draw(double scaling)
        {
            var picture = new RenderTargetBitmap(PixelSize.FromSize(new Size(Side, Side), scaling));

            using (var context = picture.CreateDrawingContext())
            using (context.PushTransform(Matrix.CreateScale(scaling, scaling)))
            {
                switch (Shape)
                {
                    case CursorShape.OpenHand:
                        DrawHand(context, OpenFingers, new Point(6.5, 16));
                        break;

                    case CursorShape.ClosedHand:
                        DrawHand(context, ClosedFingers, new Point(9, 17.5));
                        break;

                    case CursorShape.ZoomIn:
                        DrawLens(context, "M9,13 H17 M13,9 V17");
                        break;

                    case CursorShape.ZoomOut:
                        DrawLens(context, "M9,13 H17");
                        break;

                    case CursorShape.ContextMenu:
                        DrawFilled(context, "M4,3 V19 L8,15.4 L10.6,21 L13,20 L10.4,14.4 H15.6 Z");
                        DrawFilled(context, "M17,16 H29 V30 H17 Z");
                        context.DrawGeometry(null, new Pen(Brushes.Black, 1.2), Geometry.Parse("M19.5,19.5 H26.5 M19.5,23 H26.5 M19.5,26.5 H26.5"));
                        break;

                    case CursorShape.Cell:
                        DrawFilled(context, "M13.5,7 H18.5 V13.5 H25 V18.5 H18.5 V25 H13.5 V18.5 H7 V13.5 H13.5 Z");
                        break;

                    case CursorShape.VerticalText:
                        DrawLines(context, "M8,16 H24 M5.5,11.5 Q8,12 8,16 Q8,20 5.5,20.5 M26.5,11.5 Q24,12 24,16 Q24,20 26.5,20.5", 1.4);
                        break;
                }
            }

            return picture;
        }

        // Every part is drawn in black first and then a bit thinner in white, which leaves one line around all of them.
        private static void DrawHand(DrawingContext context, Point[] fingertips, Point thumb)
        {
            foreach (var (brush, extra) in new[] { (Brushes.Black, 2.2), (Brushes.White, 0.0) })
            {
                var finger = new Pen(brush, 3 + extra, lineCap: PenLineCap.Round);

                foreach (var tip in fingertips)
                {
                    context.DrawLine(finger, tip, new Point(tip.X, 19));
                }

                context.DrawLine(finger, thumb, new Point(12, 22));
                context.DrawGeometry(
                    brush,
                    new Pen(brush, 3 + extra, lineJoin: PenLineJoin.Round),
                    Geometry.Parse("M11.5,18 H23.5 V21 Q23.5,26 19.5,26.5 H15 Q13,26 11.5,22 Z"));
            }
        }

        private static void DrawLens(DrawingContext context, string sign)
        {
            DrawLines(context, "M19.5,19.5 L26,26", 3);
            context.DrawEllipse(Brushes.White, new Pen(Brushes.White, 4), new Point(13, 13), 8, 8);
            context.DrawEllipse(null, new Pen(Brushes.Black, 1.6), new Point(13, 13), 8, 8);
            context.DrawGeometry(null, new Pen(Brushes.Black, 1.8), Geometry.Parse(sign));
        }

        private static void DrawFilled(DrawingContext context, string path)
        {
            var shape = Geometry.Parse(path);
            context.DrawGeometry(null, new Pen(Brushes.White, 3, lineJoin: PenLineJoin.Round), shape);
            context.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 1.2, lineJoin: PenLineJoin.Round), shape);
        }

        private static void DrawLines(DrawingContext context, string path, double thickness)
        {
            var shape = Geometry.Parse(path);
            context.DrawGeometry(null, new Pen(Brushes.White, thickness + 2, lineCap: PenLineCap.Round), shape);
            context.DrawGeometry(null, new Pen(Brushes.Black, thickness, lineCap: PenLineCap.Round), shape);
        }
    }
}
