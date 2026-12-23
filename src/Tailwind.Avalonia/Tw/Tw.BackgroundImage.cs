using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Tailwind.Avalonia;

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

    /// <summary>
    /// The box that the size and position of a background image refer to.
    /// </summary>
    private enum BackgroundOrigin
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
    // result replaces the element's Background, because Avalonia has a single one for the color and the image. Unset
    // parts follow the CSS defaults: natural size, repeating, anchored top left.
    private sealed class BackgroundState
    {
        public BackgroundSource Source { get; set; }

        public GradientState Gradient { get; } = new();

        public ImageLayers Layers { get; set; } = ImageLayers.Default;

        public BackgroundOrigin Origin { get; set; }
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

        BackgroundOrigin? origin = name switch
        {
            "origin-border" => BackgroundOrigin.Border,
            "origin-padding" => BackgroundOrigin.Padding,
            "origin-content" => BackgroundOrigin.Content,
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

    /// <summary>
    /// Parses bg-clip-*. The sizing is null for bg-clip-text, which moves the background into the Foreground.
    /// </summary>
    private static bool TryParseBackgroundClipUtility(string token, out BackgroundSizing? sizing)
    {
        sizing = token switch
        {
            "bg-clip-border" => BackgroundSizing.OuterBorderEdge,
            "bg-clip-padding" => BackgroundSizing.InnerBorderEdge,
            _ => null,
        };

        return sizing is not null || token == "bg-clip-text";
    }

    /// <summary>
    /// Creates the value for a background image, or returns null when no class sets one. An image that cannot be loaded
    /// leaves a gradient of other classes or the <paramref name="color"/> visible. On a mirrored element the brush is
    /// mirrored once more.
    /// </summary>
    private static DeferredValue? CreateBackgroundValue(
        AvaloniaObject element,
        BackgroundState state,
        IBrush? color,
        Func<Color> getCurrentColor,
        bool isMirrored)
    {
        var gradient = state.Gradient.ToGradient(getCurrentColor);
        var placement = state.Layers with { Images = new ValueList<CssImage>() };

        if (state.Source == BackgroundSource.Images)
        {
            var layers = state.Layers;
            return new DeferredValue(
                (layers, state.Origin, gradient, SignatureOf(color), isMirrored),
                () => BuildBackgroundImages(element, layers, state.Origin, isMirrored) ?? BuildGradient() ?? color);
        }

        return state.Source == BackgroundSource.Gradient && gradient is not null
            ? new DeferredValue((gradient, placement, state.Origin, isMirrored), BuildGradient)
            : null;

        IBrush? BuildGradient() => gradient is null
            ? null
            : BuildBackgroundImages(element, state.Layers with { Images = new ValueList<CssImage>(gradient) }, state.Origin, isMirrored);
    }

    private static IBrush? BuildBackgroundImages(AvaloniaObject element, ImageLayers layers, BackgroundOrigin origin, bool isMirrored)
    {
        var bitmaps = new Bitmap?[layers.Images.Count];
        var isEmpty = true;

        for (var i = 0; i < bitmaps.Length; i++)
        {
            isEmpty &= layers.Images[i] is ImageUrl { Url: var url } && !TryLoadImage(element, url, "background", out bitmaps[i]);
        }

        if (isEmpty)
        {
            return null;
        }

        if (TryBuildPlainBrush(layers, origin, bitmaps, SizeOf(element)) is { } plain)
        {
            return isMirrored ? Mirror(plain) : plain;
        }

        var painter = new BackgroundPainter(element, layers, origin, bitmaps, isMirrored);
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
    private static Brush? TryBuildPlainBrush(ImageLayers layers, BackgroundOrigin origin, Bitmap?[] bitmaps, Size size)
    {
        if (layers.Images.Count > 1 || origin != BackgroundOrigin.PaintedArea || !layers.SizeOf(0).IsKeyword)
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
                ? new ImageBrush(bitmap)
                {
                    Stretch = Stretch.Fill,
                    TileMode = TileMode.Tile,
                    DestinationRect = new RelativeRect(new Rect(bitmap.Size), RelativeUnit.Absolute),
                }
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
        BackgroundOrigin origin,
        Bitmap?[] bitmaps,
        bool isMirrored)
    {
        private (Rect Area, Rect Canvas)? _painted;

        public void Paint(DrawingBrush brush)
        {
            var box = new Rect(SizeOf(element));

            // Nothing is drawn before layout, so any size will do until then.
            if (box.Width <= 0 || box.Height <= 0)
            {
                box = new Rect(0, 0, 1, 1);
            }

            var border = ThicknessOf("BorderThickness");
            var canvas = ValueOf<BackgroundSizing>(BackgroundSizingName) switch
            {
                BackgroundSizing.OuterBorderEdge => box,
                BackgroundSizing.InnerBorderEdge => box.Deflate(border),
                _ => box.Deflate(border * 0.5),
            };
            var area = origin switch
            {
                BackgroundOrigin.Border => box,
                BackgroundOrigin.Padding => box.Deflate(border),
                BackgroundOrigin.Content => box.Deflate(border + ThicknessOf("Padding")),
                _ => canvas,
            };

            if (_painted == (area, canvas))
            {
                return;
            }

            _painted = (area, canvas);
            var drawings = new DrawingGroup();

            // The first image is in front, and what is drawn last covers the rest.
            for (var i = layers.Images.Count - 1; i >= 0; i--)
            {
                if ((layers.Images[i] is CssGradient || bitmaps[i] is not null) &&
                    DrawImage(layers.Images[i], bitmaps[i], layers, i, area, canvas) is { } drawing)
                {
                    drawings.Children.Add(drawing);
                }
            }

            brush.SourceRect = new RelativeRect(canvas, RelativeUnit.Absolute);
            brush.Drawing = drawings;
        }

        // As the user sees it, because the brush is mirrored after it has been painted.
        private Thickness ThicknessOf(string propertyName)
        {
            var own = ValueOf<Thickness>(propertyName);
            return isMirrored ? new Thickness(own.Right, own.Top, own.Left, own.Bottom) : own;
        }

        private T ValueOf<T>(string propertyName)
            where T : struct =>
            FindKeywordProperty(element.GetType(), propertyName) is { } property && element.GetValue(property) is T value ? value : default;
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
