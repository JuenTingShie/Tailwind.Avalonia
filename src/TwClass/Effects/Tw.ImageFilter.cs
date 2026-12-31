using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Threading;
using TwClass.Core;

namespace TwClass;

public partial class Tw
{
    // Avalonia has no effect that changes colors, so grayscale, brightness-* and the like work on the pixels of an Image.
    // The filtered picture is drawn by a child of the Image, and Image.Source stays what the application set. Blur, shadow,
    // opacity, mask and transform apply to the Image together with that child, as they do in CSS.

    /// <summary>
    /// The filter functions that work on colors, 1 being 100%. A function without a class is null.
    /// </summary>
    private readonly record struct ImageFilter(
        double? Brightness,
        double? Contrast,
        double? Grayscale,
        double? HueDegrees,
        double? Invert,
        double? Saturation,
        double? Sepia)
    {
        private static readonly Matrix4x4 Gray = ColorMatrix(
            0.213f, 0.715f, 0.072f,
            0.213f, 0.715f, 0.072f,
            0.213f, 0.715f, 0.072f);

        private static readonly Matrix4x4 Brown = ColorMatrix(
            0.393f, 0.769f, 0.189f,
            0.349f, 0.686f, 0.168f,
            0.272f, 0.534f, 0.131f);

        private static readonly Matrix4x4 QuarterTurn = ColorMatrix(
            0f, 0f, 1f,
            0.356f, 0.855f, -0.211f,
            -0.574f, 1.430f, 0.144f);

        /// <summary>
        /// The functions that change something, in the order that Tailwind applies them in, whatever the order of the classes.
        /// The numbers are those of https://www.w3.org/TR/filter-effects-1/.
        /// </summary>
        public Matrix4x4[] ToSteps()
        {
            var steps = new List<Matrix4x4>();
            Add(Brightness, static amount => Scale(amount, 0));
            Add(Contrast, static amount => Scale(amount, 0.5f - (0.5f * amount)));
            Add(Grayscale, static amount => Matrix4x4.Lerp(Matrix4x4.Identity, Gray, Math.Min(amount, 1)));
            Add(HueDegrees, static degrees => Turn(degrees * MathF.PI / 180));
            Add(Invert, static amount => Scale(1 - (2 * Math.Min(amount, 1)), Math.Min(amount, 1)));
            Add(Saturation, static amount => Matrix4x4.Lerp(Gray, Matrix4x4.Identity, amount));
            Add(Sepia, static amount => Matrix4x4.Lerp(Matrix4x4.Identity, Brown, Math.Min(amount, 1)));
            return [.. steps];

            void Add(double? amount, Func<float, Matrix4x4> create)
            {
                if (amount is { } value && create((float)value) is { IsIdentity: false } step)
                {
                    steps.Add(step);
                }
            }
        }

        // gray + cos * (color - gray) + sin * (quarter turn - gray)
        private static Matrix4x4 Turn(float angle)
        {
            var (sin, cos) = MathF.SinCos(angle);
            var turned = Gray + ((Matrix4x4.Identity - Gray) * cos) + ((QuarterTurn - Gray) * sin);
            turned.M44 = 1;
            return turned;
        }

        // Colors are multiplied by their opacity, and so is what is added to them.
        private static Matrix4x4 Scale(float factor, float offset) =>
            Matrix4x4.CreateScale(factor) with { M41 = offset, M42 = offset, M43 = offset };

        // The numbers come as in the specification, with a row for each result. Vector4.Transform has them in columns.
        private static Matrix4x4 ColorMatrix(
            float redOfRed, float greenOfRed, float blueOfRed,
            float redOfGreen, float greenOfGreen, float blueOfGreen,
            float redOfBlue, float greenOfBlue, float blueOfBlue) => new(
                redOfRed, redOfGreen, redOfBlue, 0,
                greenOfRed, greenOfGreen, greenOfBlue, 0,
                blueOfRed, blueOfGreen, blueOfBlue, 0,
                0, 0, 0, 1);
    }

    private static readonly AttachedProperty<FilteredPicture?> FilteredPictureProperty =
        AvaloniaProperty.RegisterAttached<Tw, Image, FilteredPicture?>("FilteredPicture");

    private static bool TryApplyImageFilterToken(string token, ref ImageFilter? filter)
    {
        var current = filter ?? default;

        switch (token)
        {
            case "grayscale": filter = current with { Grayscale = 1 }; return true;
            case "invert": filter = current with { Invert = 1 }; return true;
            case "sepia": filter = current with { Sepia = 1 }; return true;
        }

        var isNegative = token.StartsWith('-');

        if (TryStripPrefix(isNegative ? token[1..] : token, "hue-rotate-", out var angle))
        {
            // hue-rotate() is one of the few functions of CSS that take a 0 without a unit.
            var degrees = 0d;

            if (angle != "[0]" && !TryParseMaskAngle(angle, out degrees))
            {
                return false;
            }

            filter = current with { HueDegrees = isNegative ? -degrees : degrees };
            return true;
        }

        var separator = token.IndexOf('-');

        if (separator <= 0 || !TryParseAmount(token[(separator + 1)..], out var amount))
        {
            return false;
        }

        switch (token[..separator])
        {
            case "brightness": filter = current with { Brightness = amount }; return true;
            case "contrast": filter = current with { Contrast = amount }; return true;
            case "grayscale": filter = current with { Grayscale = amount }; return true;
            case "invert": filter = current with { Invert = amount }; return true;
            case "saturate": filter = current with { Saturation = amount }; return true;
            case "sepia": filter = current with { Sepia = amount }; return true;
            default: return false;
        }
    }

    // A whole percentage, or in brackets a number or a percentage.
    private static bool TryParseAmount(string value, out double amount)
    {
        if (ClassNumber.TryParseWhole(value, out int percent))
        {
            amount = percent / 100d;
            return true;
        }

        return (TryParsePercentage(value, out amount) && amount >= 0) ||
            (TryUnwrapArbitrary(value, out var content) && TryParseNumber(content, out amount));
    }

    private static void SyncImageFilter(AvaloniaObject element, ImageFilter? filter)
    {
        if (element is not Image image)
        {
            return;
        }

        var picture = image.GetValue(FilteredPictureProperty);

        if (filter is { } value)
        {
            if (picture is null)
            {
                picture = new FilteredPicture(image);
                image.SetValue(FilteredPictureProperty, picture);
            }

            picture.Show(value);
        }
        else if (picture is not null)
        {
            picture.Remove();
            image.ClearValue(FilteredPictureProperty);
        }
    }

    private static readonly ConditionalWeakTable<Bitmap, FilteredBitmap> FilteredBitmaps = [];

    /// <summary>
    /// The filtered copies of a bitmap: the last one, so that an Image with hover:grayscale filters it once, and every other
    /// one that an Image still shows.
    /// </summary>
    private sealed class FilteredBitmap(Bitmap source)
    {
        private int _seen;
        private readonly Dictionary<ImageFilter, WeakReference<WriteableBitmap>> _copies = [];
        private WriteableBitmap? _last;

        /// <summary>
        /// Whether the application can draw something else into the bitmap.
        /// </summary>
        public bool CanChange => source is WriteableBitmap or RenderTargetBitmap;

        /// <summary>
        /// Counts how often the content of the bitmap was found to be another one.
        /// </summary>
        public int Version { get; private set; }

        /// <summary>
        /// Looks whether the content is still the same.
        /// </summary>
        public void Refresh()
        {
            if (CanChange && BitmapMembers.VersionOf(source) is var version && version != _seen)
            {
                _seen = version;
                Version++;
                _copies.Clear();
                _last = null;
            }
        }

        // shortcut: the whole picture is filtered at its own size, scale it down first when photos of many megapixels are slow
        public WriteableBitmap Show(ImageFilter filter)
        {
            if (_copies.TryGetValue(filter, out var copy) && copy.TryGetTarget(out var known))
            {
                return _last = known;
            }

            var filtered = Copy();

            using (var buffer = filtered.Lock())
            {
                var steps = filter.ToSteps();
                var row = new byte[buffer.Size.Width * 4];

                for (var y = 0; y < buffer.Size.Height; y++)
                {
                    var address = buffer.Address + (y * buffer.RowBytes);
                    Marshal.Copy(address, row, 0, row.Length);
                    FilterPixels(row, steps);
                    Marshal.Copy(row, 0, address, row.Length);
                }
            }

            foreach (var (unused, _) in _copies.Where(static copy => !copy.Value.TryGetTarget(out _)).ToArray())
            {
                _copies.Remove(unused);
            }

            _copies[filter] = new WeakReference<WriteableBitmap>(filtered);
            return _last = filtered;
        }

        private WriteableBitmap Copy()
        {
            var copy = new WriteableBitmap(source.PixelSize, source.Dpi, PixelFormats.Bgra8888, AlphaFormat.Premul);
            using var buffer = copy.Lock();

            // A WriteableBitmap also counts when it is only read. Whatever it counts beyond that is from the application.
            var before = BitmapMembers.VersionOf(source);
            source.CopyPixels(buffer);
            _seen += Math.Min(BitmapMembers.VersionOf(source) - before, 1);
            return copy;
        }
    }

    /// <summary>
    /// How often the application has written to a bitmap. Avalonia counts it, but nothing public tells.
    /// </summary>
    private static class BitmapMembers
    {
        // An accessor cannot find the member of a generic type in the browser.
        private static readonly PropertyInfo Item = Type.GetType(Reference, throwOnError: true)!.GetProperty("Item")!;

        private const string Reference = "Avalonia.Utilities.IRef`1[[Avalonia.Platform.IBitmapImpl, Avalonia.Base]], Avalonia.Base";

        public static int VersionOf(Bitmap bitmap) =>
            GetVersion((IBitmapImpl)Item.GetValue(GetPlatformImpl(bitmap), BindingFlags.DoNotWrapExceptions, null, null, null)!);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_PlatformImpl")]
        [return: UnsafeAccessorType(Reference)]
        private static extern object GetPlatformImpl(Bitmap bitmap);

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_Version")]
        private static extern int GetVersion(IBitmapImpl implementation);
    }

    private static void FilterPixels(Span<byte> pixels, Matrix4x4[] steps)
    {
        for (; pixels.Length > 0; pixels = pixels[4..])
        {
            var color = new Vector4(pixels[2], pixels[1], pixels[0], pixels[3]);
            var most = new Vector4(color.W);

            foreach (var step in steps)
            {
                // Every function cuts off what is too dark or too bright before the next one.
                color = Vector4.Clamp(Vector4.Transform(color, step), Vector4.Zero, most);
            }

            pixels[2] = (byte)(color.X + 0.5f);
            pixels[1] = (byte)(color.Y + 0.5f);
            pixels[0] = (byte)(color.Z + 0.5f);
        }
    }

    /// <summary>
    /// Draws nothing, but tells when the picture is drawn once more although nobody asked for it here. An application that
    /// has written to a bitmap invalidates the Image, which its child is not told.
    /// </summary>
    private sealed class RedrawWatcher(Rect bounds, Action redrawn) : ICustomDrawOperation
    {
        private bool _isDrawn;

        public Rect Bounds { get; } = bounds;

        public bool HitTest(Point p) => false;

        public bool Equals(ICustomDrawOperation? other) => ReferenceEquals(this, other);

        public void Render(ImmediateDrawingContext context)
        {
            if (_isDrawn)
            {
                Dispatcher.UIThread.Post(redrawn);
            }

            _isDrawn = true;
        }

        public void Dispose()
        {
        }
    }

    /// <summary>
    /// Draws the filtered picture of an Image in the place of its own.
    /// </summary>
    private sealed class FilteredPicture : Visual
    {
        private static readonly StyledProperty<IImage?> SourceProperty = AvaloniaProperty.Register<FilteredPicture, IImage?>("Source");

        private readonly Image _image;
        private ImageFilter _filter;
        private bool _hasEffect;
        private IDisposable? _hiddenOriginal;
        private int _drawnVersion;

        /// <summary>
        /// Keeps the copy for this filter while it is on screen.
        /// </summary>
        private WriteableBitmap? _drawn;

        // Also draws again when the source reports a change, such as another part of a CroppedBitmap.
        static FilteredPicture() => AffectsRender<FilteredPicture>(SourceProperty);

        public FilteredPicture(Image image)
        {
            _image = image;
            ChildrenOf(image).Add(this);
            image.PropertyChanged += OnImageChanged;
        }

        // An Image is never mirrored either.
        protected override bool BypassFlowDirectionPolicies => true;

        public void Show(ImageFilter filter)
        {
            _filter = filter;
            _hasEffect = filter.ToSteps().Length > 0;
            Refresh(isNewSource: true);
        }

        public void Remove()
        {
            _image.PropertyChanged -= OnImageChanged;
            ShowOriginal();
            ChildrenOf(_image).Remove(this);
        }

        /// <summary>
        /// Gives the Image its own blend mode back, until the next <see cref="Show"/>.
        /// </summary>
        public void ShowOriginal()
        {
            _hiddenOriginal?.Dispose();
            _hiddenOriginal = null;
        }

        public override void Render(DrawingContext context)
        {
            if (_hiddenOriginal is null || BitmapOf(_image.Source) is not { } bitmap)
            {
                return;
            }

            var filtered = FilteredBitmaps.GetValue(bitmap, static bitmap => new FilteredBitmap(bitmap));
            filtered.Refresh();
            _drawnVersion = filtered.Version;
            _drawn = filtered.Show(_filter);
            var picture = Replace(_image.Source!, _drawn);

            // The same places as in Image.Render.
            var box = new Rect(Bounds.Size);
            var scale = _image.Stretch.CalculateScaling(box.Size, picture.Size, _image.StretchDirection);
            var target = box.CenterRect(new Rect(picture.Size * scale)).Intersect(box);
            var source = new Rect(picture.Size).CenterRect(new Rect(target.Size / scale));
            var blendMode = _image.GetBaseValue(Image.BlendModeProperty).GetValueOrDefault();

            using (context.PushRenderOptions(new RenderOptions { BitmapBlendingMode = blendMode }))
            {
                context.DrawImage(picture, source, target);
            }

            if (filtered.CanChange)
            {
                context.Custom(new RedrawWatcher(target, OnRedrawn));
            }
        }

        private void OnRedrawn()
        {
            if (_hiddenOriginal is null || BitmapOf(_image.Source) is not { } bitmap || !FilteredBitmaps.TryGetValue(bitmap, out var filtered))
            {
                return;
            }

            try
            {
                filtered.Refresh();
            }
            catch (ObjectDisposedException)
            {
                // The application is done with the bitmap, but the Image still has it.
                return;
            }

            if (filtered.Version != _drawnVersion)
            {
                InvalidateVisual();
            }
        }

        private void OnImageChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Image.SourceProperty)
            {
                Refresh(isNewSource: true);
            }
            else if (e.Property == BoundsProperty || e.Property == Image.StretchProperty || e.Property == Image.StretchDirectionProperty)
            {
                Refresh(isNewSource: false);
            }
        }

        private void Refresh(bool isNewSource)
        {
            var source = _image.Source is PositionedImageSource positioned ? positioned.Inner : _image.Source;
            var canFilter = BitmapOf(source) is not null;

            if (isNewSource && !canFilter && source is not null)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                    _image,
                    "Tw.Class cannot filter the colors of a {SourceType}, only those of a bitmap; the utility was ignored.",
                    source.GetType());
            }

            if (_hasEffect && canFilter)
            {
                // Avalonia draws nothing of a bitmap with this mode. The value of the application or of mix-blend-* stays
                // below that of an animation.
                _hiddenOriginal ??= _image.SetValue(Image.BlendModeProperty, BitmapBlendingMode.Destination, BindingPriority.Animation);
            }
            else
            {
                ShowOriginal();
            }

            SetValue(SourceProperty, source);
            Bounds = new Rect(_image.Bounds.Size);
            InvalidateVisual();
        }

        private static Bitmap? BitmapOf(IImage? source) => source switch
        {
            Bitmap bitmap => bitmap,
            CroppedBitmap { Source: Bitmap whole } => whole,
            PositionedImageSource positioned => BitmapOf(positioned.Inner),
            _ => null,
        };

        /// <summary>
        /// The same picture with another bitmap.
        /// </summary>
        private static IImage Replace(IImage source, Bitmap bitmap) => source switch
        {
            CroppedBitmap part => new CroppedBitmap(bitmap, part.SourceRect),
            PositionedImageSource positioned => positioned.With(Replace(positioned.Inner, bitmap)),
            _ => bitmap,
        };

        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_VisualChildren")]
        private static extern IAvaloniaList<Visual> ChildrenOf(Visual visual);
    }
}
