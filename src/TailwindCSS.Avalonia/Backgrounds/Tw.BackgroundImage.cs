using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    private const string BackgroundName = "Background";

    private const string BackgroundSizingName = "BackgroundSizing";

    /// <summary>
    /// What draws the images of a background, so that they can be placed again when the size of the element changes.
    /// </summary>
    private static readonly AttachedProperty<BackgroundPainter?> BackgroundPainterProperty =
        AvaloniaProperty.RegisterAttached<Tw, DrawingBrush, BackgroundPainter?>("BackgroundPainter");

    private enum BackgroundSource
    {
        None,
        Gradient,
        Images,
    }

    private enum BackgroundClip
    {
        Border,
        Padding,
        Content,
        Text,
    }

    /// <summary>
    /// A box of an element that images are placed in or cut off at.
    /// </summary>
    private enum ElementBox
    {
        /// <summary>
        /// The part of the element that has a background, which Avalonia decides with BackgroundSizing.
        /// </summary>
        PaintedArea,
        Border,
        Padding,
        Content,
    }

    // background-image is one CSS property: a gradient class, bg-[url(avares://...)] and bg-none replace each other. The
    // result goes into the element's Background together with the color, because Avalonia has a single one. Unset parts follow the CSS defaults: natural size, repeating, anchored top left.
    private sealed class BackgroundState
    {
        public BackgroundSource Source { get; set; }

        public GradientState Gradient { get; } = new();

        public ImageLayers Layers { get; set; } = ImageLayers.Default;

        public ElementBox Origin { get; set; }

        /// <summary>
        /// Whether bg-clip-content leaves the border and padding without a background.
        /// </summary>
        public bool IsClippedToContent { get; set; }

        /// <summary>
        /// How each image is mixed with the images behind it and the color, from bg-blend-*.
        /// </summary>
        public BitmapBlendingMode BlendMode { get; set; } = BitmapBlendingMode.SourceOver;

        public bool IsBlended => BlendMode != BitmapBlendingMode.SourceOver;
    }

    private static bool TryApplyBackgroundToken(string token, BackgroundState state)
    {
        if (TryApplyGradientStopToken(token, state.Gradient))
        {
            return true;
        }

        if (TryApplyGradientShapeToken(token, state.Gradient))
        {
            state.Source = BackgroundSource.Gradient;
            return true;
        }

        if (!TryStripPrefix(token, "bg-", out var name) || HasUnsupportedSyntax(token))
        {
            return false;
        }

        if (name == "none")
        {
            state.Source = BackgroundSource.None;
            return true;
        }

        if (TryParseImages(name, out var images))
        {
            state.Layers = state.Layers with { Images = images };
            state.Source = BackgroundSource.Images;
            return true;
        }

        // The same modes as mix-blend-<mode>, except for the one that only that has.
        if (name.StartsWith("blend-", StringComparison.Ordinal) && name != "blend-plus-lighter" &&
            KeywordUtilities.TryGetValue("mix-" + name, out var blend))
        {
            state.BlendMode = (BitmapBlendingMode)blend[0].Value;
            return true;
        }

        ElementBox? origin = name switch
        {
            "origin-border" => ElementBox.Border,
            "origin-padding" => ElementBox.Padding,
            "origin-content" => ElementBox.Content,
            _ => null,
        };

        if (origin is { } box)
        {
            state.Origin = box;
            return true;
        }

        var layers = state.Layers;
        var isPlacement = TryApplyImagePlacement(name, ref layers);
        state.Layers = layers;
        return isPlacement;
    }

    private static bool TryParseBackgroundClipUtility(string token, out BackgroundClip clip)
    {
        BackgroundClip? parsed = token switch
        {
            "bg-clip-border" => BackgroundClip.Border,
            "bg-clip-padding" => BackgroundClip.Padding,
            "bg-clip-content" => BackgroundClip.Content,
            "bg-clip-text" => BackgroundClip.Text,
            _ => null,
        };

        clip = parsed ?? default;
        return parsed is not null;
    }

    /// <summary>
    /// Creates the value for a background that is more than a <paramref name="color"/>, or returns null when no class asks
    /// for one. The color is behind the images, and alone when none of them can be loaded. On a mirrored element the brush
    /// is mirrored once more.
    /// </summary>
    private static DeferredValue? CreateBackgroundValue(
        AvaloniaObject element,
        BackgroundState state,
        IBrush? color,
        Func<Color> getCurrentColor,
        bool isMirrored)
    {
        var gradient = state.Gradient.ToGradient(getCurrentColor);
        var noImages = state.Layers with { Images = new ValueList<CssImage>() };
        var scaling = state.IsBlended ? RenderScalingOf(element) : 1;
        var signature = (state.Origin, state.IsClippedToContent, state.BlendMode, scaling, SignatureOf(color), isMirrored);

        if (state.Source == BackgroundSource.Images)
        {
            var layers = state.Layers;
            return new DeferredValue((layers, gradient, signature), () => Build(layers) ?? BuildGradient() ?? BuildColor());
        }

        if (state.Source == BackgroundSource.Gradient && gradient is not null)
        {
            return new DeferredValue((gradient, noImages, signature), BuildGradient);
        }

        return state.IsClippedToContent && color is not null ? new DeferredValue(signature, BuildColor) : null;

        IBrush? BuildGradient() =>
            gradient is null ? null : Build(noImages with { Images = new ValueList<CssImage>(gradient) });

        IBrush? BuildColor() => state.IsClippedToContent && color is not null ? Build(noImages) : color;

        IBrush? Build(ImageLayers layers) => BuildBackgroundImages(element, layers, state, color, isMirrored);
    }

    private static IBrush? BuildBackgroundImages(
        AvaloniaObject element,
        ImageLayers layers,
        BackgroundState state,
        IBrush? color,
        bool isMirrored)
    {
        var bitmaps = new Bitmap?[layers.Images.Count];
        var isEmpty = bitmaps.Length > 0;

        for (var i = 0; i < bitmaps.Length; i++)
        {
            isEmpty &= layers.Images[i] is ImageUrl { Url: var url } && !TryLoadImage(element, url, "background", out bitmaps[i]);
        }

        if (isEmpty)
        {
            return null;
        }

        // A gradient that fills the element can have the color mixed in, so that a brush of Avalonia itself still draws it.
        if (color is ISolidColorBrush { Color: var solid, Opacity: var opacity } &&
            layers.Images is [CssGradient gradient] && layers.SizeOf(0).IsKeyword &&
            state is { Origin: ElementBox.PaintedArea, IsClippedToContent: false, IsBlended: false })
        {
            var backdrop = Color.FromArgb((byte)Math.Round(solid.A * opacity), solid.R, solid.G, solid.B);
            layers = layers with { Images = new ValueList<CssImage>(gradient with { Backdrop = backdrop }) };
            color = null;
        }

        if (color is null && !state.IsClippedToContent && TryBuildPlainBrush(layers, state.Origin, bitmaps, SizeOf(element)) is { } plain)
        {
            return isMirrored ? Mirror(plain) : plain;
        }

        var painter = new BackgroundPainter(element, layers, state, color, bitmaps, isMirrored);
        var brush = new DrawingBrush { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top };
        brush.SetValue(BackgroundPainterProperty, painter);
        painter.Paint(brush);
        return isMirrored ? Mirror(brush) : brush;
    }

    /// <summary>
    /// Swaps left and right in a brush, so that it looks as intended on an element that Avalonia draws mirrored.
    /// </summary>
    private static Brush Mirror(Brush brush)
    {
        brush.Transform = new ScaleTransform(-1, 1);
        brush.TransformOrigin = RelativePoint.Center;
        return brush;
    }

    /// <summary>
    /// Creates a brush of Avalonia itself when that can place the image. It needs no update when the element is resized.
    /// </summary>
    private static Brush? TryBuildPlainBrush(ImageLayers layers, ElementBox origin, Bitmap?[] bitmaps, Size size)
    {
        if (layers.Images.Count > 1 || origin != ElementBox.PaintedArea || !layers.SizeOf(0).IsKeyword)
        {
            return null;
        }

        if (layers.Images[0] is CssGradient gradient)
        {
            return BuildGradientBrush(gradient, size);
        }

        var fit = layers.SizeOf(0).Fit;
        var isRepeated = (layers.RepeatX, layers.RepeatY) != (ImageRepeat.None, ImageRepeat.None);
        var position = layers.PositionOf(0);
        var bitmap = bitmaps[0]!;

        if (fit == ImageFit.Auto)
        {
            // With Stretch.None, Avalonia draws one image pixel per device pixel, which is too small on a high-density
            // screen. Filling a box of the natural size gives one image pixel per unit, as in CSS.
            return (position, layers.RepeatX, layers.RepeatY) == (default, ImageRepeat.Repeat, ImageRepeat.Repeat)
                ? Tile(DrawBitmap(bitmap, bitmap.Size), bitmap.Size)
                : null;
        }

        if (AlignmentOf(position.X) is not { } horizontal ||
            AlignmentOf(position.Y) is not { } vertical ||
            (isRepeated && fit == ImageFit.Contain))
        {
            return null;
        }

        return new ImageBrush(bitmap)
        {
            Stretch = fit == ImageFit.Cover ? Stretch.UniformToFill : Stretch.Uniform,
            AlignmentX = (AlignmentX)horizontal,
            AlignmentY = (AlignmentY)vertical,
        };

        // Start, center and end have the same numbers for both axes.
        static int? AlignmentOf(CssLength length) => length switch
        {
            { Pixels: not 0 } => null,
            { Fraction: 0 } => (int)AlignmentX.Left,
            { Fraction: 0.5 } => (int)AlignmentX.Center,
            { Fraction: 1 } => (int)AlignmentX.Right,
            _ => null,
        };
    }

    private static Size SizeOf(AvaloniaObject element) => element is Visual visual ? visual.Bounds.Size : default;

    /// <summary>
    /// Draws background images that Avalonia's own brushes cannot place.
    /// </summary>
    private sealed class BackgroundPainter(
        AvaloniaObject element,
        ImageLayers layers,
        BackgroundState options,
        IBrush? color,
        Bitmap?[] bitmaps,
        bool isMirrored)
    {
        private (Rect Area, Rect Canvas, Rect Content, CornerRadius Corners)? _painted;

        public void Paint(DrawingBrush brush)
        {
            var (origin, isClippedToContent) = (options.Origin, options.IsClippedToContent);
            var box = new Rect(SizeOf(element));

            // Nothing is drawn before layout, so any size will do until then.
            if (box.Width <= 0 || box.Height <= 0)
            {
                box = new Rect(0, 0, 1, 1);
            }

            var canvas = BoxOf(element, ElementBox.PaintedArea, box, isMirrored);
            var content = BoxOf(element, ElementBox.Content, box, isMirrored);

            // Without a class the area is what has a background, but as in CSS not only the content.
            var area = BoxOf(element, isClippedToContent && origin == ElementBox.PaintedArea ? ElementBox.Padding : origin, box, isMirrored);
            var corners = isClippedToContent ? CornersOf(element, isMirrored) : default;
            var state = (area, canvas, content, corners);

            if (_painted == state)
            {
                return;
            }

            _painted = state;
            var drawings = new List<Drawing>();

            if (color is not null)
            {
                drawings.Add(new GeometryDrawing { Geometry = new RectangleGeometry(canvas), Brush = color });
            }

            // The first image is in front, and what is drawn last covers the rest.
            for (var i = layers.Images.Count - 1; i >= 0; i--)
            {
                if ((layers.Images[i] is CssGradient || bitmaps[i] is not null) &&
                    DrawImage(layers.Images[i], bitmaps[i], layers, i, area, canvas) is { } drawing)
                {
                    drawings.Add(drawing);
                }
            }

            brush.SourceRect = new RelativeRect(canvas, RelativeUnit.Absolute);
            var result = new DrawingGroup { ClipGeometry = isClippedToContent ? RoundedBox(box, content, corners) : null };
            result.Children.AddRange(
                options.IsBlended && canvas is { Width: > 0, Height: > 0 }
                    ? [Blend(drawings, canvas, options.BlendMode, RenderScalingOf(element))]
                    : drawings);
            brush.Drawing = result;
        }
    }

    /// <summary>
    /// Finds a box of an element with these bounds, as the user sees it. The brush of an element that is drawn mirrored is
    /// itself mirrored after it has been painted.
    /// </summary>
    private static Rect BoxOf(AvaloniaObject element, ElementBox box, Rect bounds, bool isMirrored)
    {
        var border = ValueOf<Thickness>(element, "BorderThickness");
        var inset = box switch
        {
            ElementBox.Border => default,
            ElementBox.Padding => border,
            ElementBox.Content => border + ValueOf<Thickness>(element, "Padding"),
            _ => ValueOf<BackgroundSizing>(element, BackgroundSizingName) switch
            {
                BackgroundSizing.OuterBorderEdge => default,
                BackgroundSizing.InnerBorderEdge => border,
                _ => border * 0.5,
            },
        };

        return bounds.Deflate(isMirrored ? new Thickness(inset.Right, inset.Top, inset.Left, inset.Bottom) : inset);
    }

    private static CornerRadius CornersOf(AvaloniaObject element, bool isMirrored)
    {
        var own = ValueOf<CornerRadius>(element, CornerRadiusName);
        return isMirrored ? new CornerRadius(own.TopRight, own.TopLeft, own.BottomLeft, own.BottomRight) : own;
    }

    private static T ValueOf<T>(AvaloniaObject element, string propertyName)
        where T : struct =>
        FindKeywordProperty(element.GetType(), propertyName) is { } property && element.GetValue(property) is T value ? value : default;

    /// <summary>
    /// Outlines a box inside an element. Its corners are rounder the closer it is to the edge, as in CSS.
    /// </summary>
    private static Geometry RoundedBox(Rect bounds, Rect box, CornerRadius corners)
    {
        if (corners == default || box.Width <= 0 || box.Height <= 0)
        {
            return new RectangleGeometry(box);
        }

        // Corners that do not fit next to each other all shrink by the same factor.
        var fit = Math.Min(1, Math.Min(
            bounds.Width / Math.Max(corners.TopLeft + corners.TopRight, corners.BottomLeft + corners.BottomRight),
            bounds.Height / Math.Max(corners.TopLeft + corners.BottomLeft, corners.TopRight + corners.BottomRight)));
        var (left, top, right, bottom) =
            (box.X - bounds.X, box.Y - bounds.Y, bounds.Right - box.Right, bounds.Bottom - box.Bottom);
        var topLeft = Corner(corners.TopLeft, left, top);
        var topRight = Corner(corners.TopRight, right, top);
        var bottomRight = Corner(corners.BottomRight, right, bottom);
        var bottomLeft = Corner(corners.BottomLeft, left, bottom);
        var outline = new StreamGeometry();

        using (var context = outline.Open())
        {
            context.BeginFigure(new Point(box.X + topLeft.Width, box.Y), isFilled: true);
            context.LineTo(new Point(box.Right - topRight.Width, box.Y));
            Round(topRight, new Point(box.Right, box.Y + topRight.Height));
            context.LineTo(new Point(box.Right, box.Bottom - bottomRight.Height));
            Round(bottomRight, new Point(box.Right - bottomRight.Width, box.Bottom));
            context.LineTo(new Point(box.X + bottomLeft.Width, box.Bottom));
            Round(bottomLeft, new Point(box.X, box.Bottom - bottomLeft.Height));
            context.LineTo(new Point(box.X, box.Y + topLeft.Height));
            Round(topLeft, new Point(box.X + topLeft.Width, box.Y));
            context.EndFigure(isClosed: true);

            void Round(Size radius, Point end)
            {
                if (radius != default)
                {
                    context.ArcTo(end, radius, 0, isLargeArc: false, SweepDirection.Clockwise);
                }
            }
        }

        return outline;

        // A corner without a radius on one side is square.
        Size Corner(double radius, double insetX, double insetY)
        {
            var (x, y) = ((radius * fit) - insetX, (radius * fit) - insetY);
            return x > 0 && y > 0 ? new Size(x, y) : default;
        }
    }

    /// <summary>
    /// Images that a brush still uses, by URL, so that a mask is not decoded again for every size of its element.
    /// </summary>
    private static readonly ConcurrentDictionary<string, WeakReference<Bitmap>> LoadedImages = new(StringComparer.Ordinal);

    /// <summary>
    /// Loads an avares:// image, or logs why that is not possible.
    /// </summary>
    private static bool TryLoadImage(AvaloniaObject element, string? url, string purpose, [NotNullWhen(true)] out Bitmap? bitmap)
    {
        if (url is not null && LoadedImages.TryGetValue(url, out var loaded) && loaded.TryGetTarget(out bitmap))
        {
            return true;
        }

        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "avares")
            {
                throw new InvalidOperationException($"'{url}' is not an avares:// resource URI.");
            }

            using var stream = AssetLoader.Open(uri);
            bitmap = new Bitmap(stream);
            LoadedImages[url] = new WeakReference<Bitmap>(bitmap);
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or ArgumentException or UriFormatException)
        {
            global::Avalonia.Logging.Logger.TryGet(global::Avalonia.Logging.LogEventLevel.Warning, LogArea)?.Log(
                element,
                "Tw.Class could not load the {Purpose} image '{Url}' ({Reason}); the utility was ignored.",
                purpose,
                url,
                exception.Message);
            bitmap = null;
            return false;
        }
    }
}
