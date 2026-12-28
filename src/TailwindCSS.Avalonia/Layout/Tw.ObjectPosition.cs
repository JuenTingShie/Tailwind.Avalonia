using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Media;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    // object-position places an Image's bitmap inside its box. Avalonia's Image has no alignment property, so the two
    // axes are handled by what Avalonia does offer:
    //
    //   * Where the bitmap is smaller than the box (object-contain, object-scale-down, object-none on a big box) the
    //     Image control shrinks to the bitmap and layout places it in the box, so the position becomes the control's
    //     HorizontalAlignment / VerticalAlignment. Those only have start, center and end, so a percentage snaps to
    //     the nearest of 0%, 50% and 100%.
    //   * Where the bitmap overflows the box (object-cover, object-none on a small box) Image crops around the
    //     center. Wrapping Image.Source in a thin IImage decorator moves the cropped window, so any percentage is
    //     exact. The wrapper is installed with SetCurrentValue so a Source binding keeps working, and it is removed
    //     again with the class.
    //
    // A length starts from the left or top (0%). The wrapper then draws the bitmap that far away from there.
    //
    // object-center is Avalonia's own behavior, so it assigns and installs nothing.
    private readonly record struct ObjectPosition(double FractionX, double FractionY, double PixelsX = 0, double PixelsY = 0)
    {
        public static ObjectPosition Center { get; } = new(0.5, 0.5);

        public bool IsDefault => this == Center;
    }

    private static readonly Dictionary<string, ObjectPosition> ObjectPositionPresets = new(StringComparer.Ordinal)
    {
        ["object-top-left"] = new(0, 0),
        ["object-top"] = new(0.5, 0),
        ["object-top-right"] = new(1, 0),
        ["object-left"] = new(0, 0.5),
        ["object-center"] = new(0.5, 0.5),
        ["object-right"] = new(1, 0.5),
        ["object-bottom-left"] = new(0, 1),
        ["object-bottom"] = new(0.5, 1),
        ["object-bottom-right"] = new(1, 1),
    };

    private static readonly ConditionalWeakTable<Image, ObjectPositionHelper> ObjectPositionHelpers = [];

    private static bool TryParseObjectPositionUtility(string token, out ObjectPosition position)
    {
        if (ObjectPositionPresets.TryGetValue(token, out position))
        {
            return true;
        }

        // object-[<x>_<y>] takes CSS object-position values with `_` standing for a space. This library accepts
        // keywords, percentages and lengths, but not object-(<custom-property>).
        const string Prefix = "object-[";

        if (token.StartsWith(Prefix, StringComparison.Ordinal) && token.EndsWith(']'))
        {
            return TryParseObjectPositionValue(token[Prefix.Length..^1], out position);
        }

        position = default;
        return false;
    }

    private enum PositionAxis
    {
        Either,
        Horizontal,
        Vertical,
    }

    private readonly record struct PositionComponent(PositionAxis Axis, double Fraction, double Pixels = 0);

    private static bool TryParseObjectPositionValue(string value, out ObjectPosition position)
    {
        position = default;

        if (!TryParsePositionPair(value, out var horizontal, out var vertical))
        {
            return false;
        }

        position = new ObjectPosition(horizontal.Fraction, vertical.Fraction, horizontal.Pixels, vertical.Pixels);
        return true;
    }

    /// <summary>
    /// Parses a CSS position of one, two or four parts. Only background-position also takes three of them.
    /// </summary>
    private static bool TryParsePositionPair(
        string value,
        out PositionComponent horizontal,
        out PositionComponent vertical,
        bool allowsThreeValues = false)
    {
        horizontal = default;
        vertical = default;

        var parts = value.Split('_', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 4 || (parts.Length == 3 && allowsThreeValues))
        {
            return TryParseSideOffsets(parts, out horizontal, out vertical);
        }

        if (parts.Length is < 1 or > 2 || !TryParsePositionComponent(parts[0], out var first))
        {
            return false;
        }

        var center = new PositionComponent(PositionAxis.Either, 0.5);

        if (parts.Length == 1)
        {
            // A single keyword names one axis and centers the other (top -> center top); a percentage is the x position.
            (horizontal, vertical) = first.Axis == PositionAxis.Vertical ? (center, first) : (first, center);
        }
        else
        {
            if (!TryParsePositionComponent(parts[1], out var second))
            {
                return false;
            }

            // Keywords may come in either order (top_left == left_top); otherwise the order is x then y.
            (horizontal, vertical) = first.Axis == PositionAxis.Vertical || second.Axis == PositionAxis.Horizontal
                ? (second, first)
                : (first, second);
        }

        return horizontal.Axis != PositionAxis.Vertical && vertical.Axis != PositionAxis.Horizontal;
    }

    // right_10px_bottom_20px measures from the named sides. With three parts one of the sides has no distance.
    private static bool TryParseSideOffsets(string[] parts, out PositionComponent horizontal, out PositionComponent vertical)
    {
        horizontal = vertical = default;
        var sides = new List<PositionComponent>();

        for (var i = 0; i < parts.Length; i++)
        {
            if (!char.IsAsciiLetter(parts[i][0]) || !TryParsePositionComponent(parts[i], out var side))
            {
                return false;
            }

            if (i + 1 < parts.Length &&
                !char.IsAsciiLetter(parts[i + 1][0]) &&
                TryParsePositionComponent(parts[i + 1], out var distance))
            {
                if (side.Axis == PositionAxis.Either)
                {
                    return false;
                }

                var sign = side.Fraction == 1 ? -1 : 1;
                side = side with { Fraction = side.Fraction + (sign * distance.Fraction), Pixels = sign * distance.Pixels };
                i++;
            }

            sides.Add(side);
        }

        if (sides.Count != 2)
        {
            return false;
        }

        (horizontal, vertical) = sides[0].Axis == PositionAxis.Vertical || sides[1].Axis == PositionAxis.Horizontal
            ? (sides[1], sides[0])
            : (sides[0], sides[1]);
        return horizontal.Axis != PositionAxis.Vertical && vertical.Axis != PositionAxis.Horizontal;
    }

    private static bool TryParsePositionComponent(string text, out PositionComponent component)
    {
        component = default;

        switch (text)
        {
            case "left": component = new(PositionAxis.Horizontal, 0); return true;
            case "right": component = new(PositionAxis.Horizontal, 1); return true;
            case "top": component = new(PositionAxis.Vertical, 0); return true;
            case "bottom": component = new(PositionAxis.Vertical, 1); return true;
            case "center": component = new(PositionAxis.Either, 0.5); return true;
        }

        if (text.EndsWith('%') &&
            double.TryParse(text[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var percent) &&
            double.IsFinite(percent))
        {
            component = new(PositionAxis.Either, percent / 100.0);
            return true;
        }

        if (TryParseArbitraryDouble($"[{text}]", out var pixels))
        {
            component = new(PositionAxis.Either, 0, pixels);
            return true;
        }

        return false;
    }

    // The alignment half of a position: the control's alignment on the axes where the bitmap is smaller than the box.
    // Center is Avalonia's default (a Stretch-aligned Image that shrinks to its bitmap is centered), so it assigns
    // nothing and leaves any explicit alignment alone. Values between the anchors snap to the nearest one.
    private static void AssignObjectPositionAlignment(
        AvaloniaObject element,
        Dictionary<string, object> keywordValues,
        ObjectPosition position,
        ref object? horizontalAssigned,
        ref object? verticalAssigned)
    {
        // The last object-position class replaces the whole position, so withdraw what an earlier one assigned,
        // unless a later utility (self-*, justify-self-*) has since taken the property over.
        Withdraw(keywordValues, "HorizontalAlignment", ref horizontalAssigned);
        Withdraw(keywordValues, "VerticalAlignment", ref verticalAssigned);

        // An alignment is in the coordinates of the parent. The image itself is never mirrored.
        var isMirrored = element is Visual visual && SidesOf(visual, isOutside: true).IsLeftOnRight;

        horizontalAssigned = SnapToAnchor(isMirrored ? 1 - position.FractionX : position.FractionX) switch
        {
            0 => HorizontalAlignment.Left,
            2 => HorizontalAlignment.Right,
            _ => (object?)null,
        };

        verticalAssigned = SnapToAnchor(position.FractionY) switch
        {
            0 => VerticalAlignment.Top,
            2 => VerticalAlignment.Bottom,
            _ => (object?)null,
        };

        if (horizontalAssigned is not null)
        {
            keywordValues["HorizontalAlignment"] = horizontalAssigned;
        }

        if (verticalAssigned is not null)
        {
            keywordValues["VerticalAlignment"] = verticalAssigned;
        }

        static void Withdraw(Dictionary<string, object> values, string property, ref object? assigned)
        {
            if (assigned is not null && values.TryGetValue(property, out var current) && current.Equals(assigned))
            {
                values.Remove(property);
            }

            assigned = null;
        }

        // 0 = start, 1 = center, 2 = end.
        static int SnapToAnchor(double fraction) => (int)Math.Round(Math.Clamp(fraction, 0, 1) * 2, MidpointRounding.AwayFromZero);
    }

    private static void SyncObjectPosition(AvaloniaObject element, ObjectPosition? position)
    {
        if (element is not Image image)
        {
            if (position is not null)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                    element,
                    "Tw.Class ignored an object-position utility: {Element} is not an Image.",
                    element.GetType().Name);
            }

            return;
        }

        if (position is { } value)
        {
            if (ObjectPositionHelpers.TryGetValue(image, out var helper))
            {
                helper.Position = value;
            }
            else
            {
                ObjectPositionHelpers.Add(image, new ObjectPositionHelper(image, value));
            }
        }
        else if (ObjectPositionHelpers.TryGetValue(image, out var existing))
        {
            existing.Dispose();
            ObjectPositionHelpers.Remove(image);
        }
    }

    /// <summary>
    /// Moves the cropped window of a bitmap that overflows its box. <paramref name="sourceRect"/> and
    /// <paramref name="destRect"/> are the rectangles Image passes to Draw (the bitmap is centered and cropped to the
    /// viewport). On each axis where the scaled bitmap is longer than the viewport the window slides to
    /// <paramref name="fractionX"/> / <paramref name="fractionY"/> of the overflow; axes where it fits are untouched,
    /// because layout already placed the control there. Returns false for degenerate input, in which case the caller
    /// draws the original rectangles.
    /// </summary>
    internal static bool TryPlaceCroppedImage(
        Size sourceSize,
        Size viewport,
        Rect sourceRect,
        Rect destRect,
        double fractionX,
        double fractionY,
        out Rect placedSource)
    {
        placedSource = sourceRect;

        if (!SlideAxis(fractionX, sourceSize.Width, viewport.Width, sourceRect.Width, destRect.Width, out var sourceX) ||
            !SlideAxis(fractionY, sourceSize.Height, viewport.Height, sourceRect.Height, destRect.Height, out var sourceY))
        {
            return false;
        }

        placedSource = new Rect(sourceX ?? sourceRect.X, sourceY ?? sourceRect.Y, sourceRect.Width, sourceRect.Height);
        return true;
    }

    private static bool SlideAxis(
        double fraction,
        double sourceLength,
        double viewportLength,
        double sourceRectLength,
        double destLength,
        out double? sourceStart)
    {
        sourceStart = null;

        if (!(sourceRectLength > 0) || !(destLength > 0) || !(viewportLength > 0))
        {
            return false;
        }

        // Image scales the bitmap by destLength / sourceRectLength and shows a window of sourceRectLength of it. When
        // the window is shorter than the whole bitmap the bitmap overflows, and CSS puts the point `fraction` of the
        // way along the bitmap at the point `fraction` of the way along the box: the window starts that fraction of
        // the way through the hidden part. Fractions outside 0..1 would push the bitmap off the box, so they clamp.
        var hidden = sourceLength - sourceRectLength;

        if (hidden > HiddenTolerance)
        {
            sourceStart = Math.Clamp(fraction, 0, 1) * hidden;
        }

        return true;
    }

    /// <summary>
    /// Moves a bitmap along one axis by a length. <paramref name="source"/> and <paramref name="dest"/> are the start and
    /// length of the rectangles Image passes to Draw. A bitmap that fits in its box moves as a whole. One that overflows is
    /// cut off at the box. Returns false when nothing of it is left to see.
    /// </summary>
    internal static bool TryShiftImage(
        double pixels,
        double sourceLength,
        double viewportLength,
        ref (double Start, double Length) source,
        ref (double Start, double Length) dest)
    {
        if (pixels == 0 || !(source.Length > 0) || !(dest.Length > 0))
        {
            return true;
        }

        if (sourceLength - source.Length <= HiddenTolerance)
        {
            dest.Start += pixels;
            return true;
        }

        var scale = dest.Length / source.Length;
        var start = Math.Max(0, pixels);
        var end = Math.Min(viewportLength, pixels + (sourceLength * scale));
        source = ((start - pixels) / scale, (end - start) / scale);
        dest = (start, end - start);
        return end > start;
    }

    /// <summary>
    /// The part of a bitmap that has to be hidden before it counts as larger than its box, to allow for rounding.
    /// </summary>
    private const double HiddenTolerance = 1e-6;

    private sealed class PositionedImageSource : IImage
    {
        private readonly Image _owner;
        private readonly ObjectPosition _position;

        public PositionedImageSource(IImage inner, Image owner, ObjectPosition position)
        {
            Inner = inner;
            _owner = owner;
            _position = position;
        }

        public IImage Inner { get; }

        public Size Size => Inner.Size;

        public PositionedImageSource With(IImage inner) => new(inner, _owner, _position);

        public void Draw(DrawingContext context, Rect sourceRect, Rect destRect)
        {
            if (TryPlaceCroppedImage(
                Size,
                _owner.Bounds.Size,
                sourceRect,
                destRect,
                _position.FractionX,
                _position.FractionY,
                out var placedSource))
            {
                sourceRect = placedSource;
            }

            var sourceX = (sourceRect.X, sourceRect.Width);
            var sourceY = (sourceRect.Y, sourceRect.Height);
            var destX = (destRect.X, destRect.Width);
            var destY = (destRect.Y, destRect.Height);

            if (TryShiftImage(_position.PixelsX, Size.Width, _owner.Bounds.Width, ref sourceX, ref destX) &&
                TryShiftImage(_position.PixelsY, Size.Height, _owner.Bounds.Height, ref sourceY, ref destY))
            {
                Inner.Draw(
                    context,
                    new Rect(sourceX.X, sourceY.Y, sourceX.Width, sourceY.Height),
                    new Rect(destX.X, destY.Y, destX.Width, destY.Height));
            }
        }
    }

    private sealed class ObjectPositionHelper : IDisposable
    {
        private readonly Image _image;
        private ObjectPosition _position;
        private bool _updating;

        // Image redraws when a DrawingImage changes in place through an internal Avalonia interface that a wrapper
        // cannot implement, so the helper forwards that notification itself. Other IImage types that change in place
        // need their Source reassigned to redraw while an object-position utility is active.
        private DrawingImage? _watched;

        public ObjectPositionHelper(Image image, ObjectPosition position)
        {
            _image = image;
            _position = position;
            image.PropertyChanged += OnPropertyChanged;
            Refresh();
        }

        public ObjectPosition Position
        {
            set
            {
                if (_position == value)
                {
                    return;
                }

                _position = value;
                Refresh();
            }
        }

        public void Dispose()
        {
            _image.PropertyChanged -= OnPropertyChanged;
            Watch(null);

            if (_image.Source is PositionedImageSource wrapped)
            {
                SetSource(wrapped.Inner);
            }
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            // A new Source (set directly, or pushed by a binding) replaces our wrapper, so wrap the new image.
            if (!_updating && e.Property == Image.SourceProperty)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            var source = _image.Source is PositionedImageSource wrapped ? wrapped.Inner : _image.Source;

            Watch(source as DrawingImage);
            SetSource(source is null || _position.IsDefault ? source : new PositionedImageSource(source, _image, _position));
        }

        private void Watch(DrawingImage? drawing)
        {
            if (ReferenceEquals(_watched, drawing))
            {
                return;
            }

            _watched?.Invalidated -= OnInnerInvalidated;

            _watched = drawing;

            _watched?.Invalidated += OnInnerInvalidated;
        }

        private void OnInnerInvalidated(object? sender, EventArgs e) => _image.InvalidateVisual();

        private void SetSource(IImage? target)
        {
            if (ReferenceEquals(target, _image.Source))
            {
                return;
            }

            _updating = true;

            try
            {
                _image.SetCurrentValue(Image.SourceProperty, target);
            }
            finally
            {
                _updating = false;
            }
        }
    }
}
