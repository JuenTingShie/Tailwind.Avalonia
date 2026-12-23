using Avalonia;
using Avalonia.Media;
using Tailwind.Avalonia.Spacing;
using AvaloniaColors = Avalonia.Media.Colors;

namespace Tailwind.Avalonia;

public partial class Tw
{
    private const string OpacityMaskName = "OpacityMask";

    private enum MaskSource
    {
        None,
        Gradients,
        Image,
    }

    private enum MaskRadialSize
    {
        FarthestCorner,
        FarthestSide,
        ClosestCorner,
        ClosestSide,
    }

    private enum MaskImageSize
    {
        Auto,
        Cover,
        Contain,
    }

    /// <summary>
    /// A CSS length or percentage: a fraction of a size that is only known after layout, plus pixels.
    /// </summary>
    private readonly record struct MaskLength(double Fraction, double Pixels)
    {
        public double Resolve(double whole) => (Fraction * whole) + Pixels;
    }

    private readonly record struct MaskStop(Color Color, MaskLength Position);

    private readonly record struct MaskGradient(MaskStop From, MaskStop To, bool IsUsed)
    {
        public static MaskGradient Default { get; } = new(
            new MaskStop(AvaloniaColors.Black, default),
            new MaskStop(AvaloniaColors.Transparent, new MaskLength(1, 0)),
            false);
    }

    private readonly record struct MaskPosition(MaskLength X, MaskLength Y);

    // mask-* collects into Visual.OpacityMask. mask-image is one CSS property: a gradient class, mask-[url(...)] and
    // mask-none replace each other, but the parts that each of them has collected so far stay. The same goes for the
    // edges (mask-t-*, mask-x-*) and the angle (mask-linear-*). A record struct, so that it is its own signature.
    private record struct MaskState()
    {
        public MaskSource Source { get; set; }

        public bool UsesEdges { get; set; }

        public MaskGradient Top { get; set; } = MaskGradient.Default;

        public MaskGradient Right { get; set; } = MaskGradient.Default;

        public MaskGradient Bottom { get; set; } = MaskGradient.Default;

        public MaskGradient Left { get; set; } = MaskGradient.Default;

        public MaskGradient Linear { get; set; } = MaskGradient.Default;

        public double LinearDegrees { get; set; }

        public MaskGradient Radial { get; set; } = MaskGradient.Default;

        public bool IsCircle { get; set; }

        public MaskRadialSize RadialSize { get; set; }

        /// <summary>
        /// The one or two sizes of mask-radial-[&lt;size&gt;], which replace <see cref="RadialSize"/>.
        /// </summary>
        public (MaskLength X, MaskLength? Y)? RadialRadius { get; set; }

        public ObjectPosition RadialCenter { get; set; } = ObjectPosition.Center;

        public MaskGradient Conic { get; set; } = MaskGradient.Default;

        public double ConicDegrees { get; set; }

        public string? ImageUrl { get; set; }

        public MaskImageSize ImageSize { get; set; }

        /// <summary>
        /// The width and height of mask-size-[&lt;value&gt;], which replace <see cref="ImageSize"/>. A missing one is auto.
        /// </summary>
        public (MaskLength? Width, MaskLength? Height)? ImageLengths { get; set; }

        public MaskPosition ImagePosition { get; set; }

        public bool RepeatsX { get; set; } = true;

        public bool RepeatsY { get; set; } = true;
    }

    private static bool TryApplyMaskToken(string token, ref MaskState state)
    {
        if (token.StartsWith("mask-[url(", StringComparison.Ordinal) && token.EndsWith(")]", StringComparison.Ordinal))
        {
            var url = token["mask-[url(".Length..^2].Trim('\'', '"');

            if (url.Length == 0)
            {
                return false;
            }

            state.Source = MaskSource.Image;
            state.ImageUrl = url;
            return true;
        }

        var isNegative = token.StartsWith("-mask-", StringComparison.Ordinal);

        if (!TryStripPrefix(isNegative ? token[1..] : token, "mask-", out var name) || name.Contains(':') || name.Contains('('))
        {
            return false;
        }

        return TryApplyMaskAngle(name, isNegative ? -1 : 1, ref state) ||
            (!isNegative && (TryApplyMaskKeyword(name, ref state) ||
                TryApplyMaskValue(name, ref state) ||
                TryApplyMaskStop(name, ref state)));
    }

    // mask-linear-<number> and mask-conic-<number>, which also mask without a from-* or to-* class.
    private static bool TryApplyMaskAngle(string name, int sign, ref MaskState state)
    {
        if (TryStripPrefix(name, "linear-", out var value) && TryParseMaskAngle(value, out var degrees))
        {
            state.LinearDegrees = sign * degrees;
            state.Linear = state.Linear with { IsUsed = true };
            state.UsesEdges = false;
        }
        else if (TryStripPrefix(name, "conic-", out value) && TryParseMaskAngle(value, out degrees))
        {
            state.ConicDegrees = sign * degrees;
            state.Conic = state.Conic with { IsUsed = true };
        }
        else
        {
            return false;
        }

        state.Source = MaskSource.Gradients;
        return true;
    }

    private static bool TryParseMaskAngle(string value, out double degrees)
    {
        if (TryUnwrapArbitrary(value, out var content))
        {
            return TryParseCssAngle(content, out degrees);
        }

        var isWhole = TryParseNonNegativeInteger(value, out var whole);
        degrees = whole;
        return isWhole;
    }

    private static bool TryApplyMaskKeyword(string name, ref MaskState state)
    {
        switch (name)
        {
            case "none": state.Source = MaskSource.None; return true;
            case "circle": state.IsCircle = true; return true;
            case "ellipse": state.IsCircle = false; return true;
            case "radial-closest-side": SetRadialSize(MaskRadialSize.ClosestSide, ref state); return true;
            case "radial-closest-corner": SetRadialSize(MaskRadialSize.ClosestCorner, ref state); return true;
            case "radial-farthest-side": SetRadialSize(MaskRadialSize.FarthestSide, ref state); return true;
            case "radial-farthest-corner": SetRadialSize(MaskRadialSize.FarthestCorner, ref state); return true;
            case "auto": SetImageSize(MaskImageSize.Auto, ref state); return true;
            case "cover": SetImageSize(MaskImageSize.Cover, ref state); return true;
            case "contain": SetImageSize(MaskImageSize.Contain, ref state); return true;
            case "repeat": (state.RepeatsX, state.RepeatsY) = (true, true); return true;
            case "no-repeat": (state.RepeatsX, state.RepeatsY) = (false, false); return true;
            case "repeat-x": (state.RepeatsX, state.RepeatsY) = (true, false); return true;
            case "repeat-y": (state.RepeatsX, state.RepeatsY) = (false, true); return true;
        }

        if (TryStripPrefix(name, "radial-at-", out var center) && TryGetNamedPosition(center, out var position))
        {
            state.RadialCenter = position;
            return true;
        }

        if (TryGetNamedPosition(name, out position))
        {
            state.ImagePosition = new MaskPosition(new MaskLength(position.FractionX, 0), new MaskLength(position.FractionY, 0));
            return true;
        }

        return false;

        static void SetRadialSize(MaskRadialSize size, ref MaskState state) =>
            (state.RadialSize, state.RadialRadius) = (size, null);

        static void SetImageSize(MaskImageSize size, ref MaskState state) =>
            (state.ImageSize, state.ImageLengths) = (size, null);
    }

    // The same nine positions as object-<position>.
    private static bool TryGetNamedPosition(string name, out ObjectPosition position) =>
        ObjectPositionPresets.TryGetValue("object-" + name, out position);

    private static bool TryApplyMaskValue(string name, ref MaskState state)
    {
        if (TryStripPrefix(name, "radial-at-", out var value))
        {
            if (!TryUnwrapArbitrary(value, out var center) || !TryParseObjectPositionValue(center, out var position))
            {
                return false;
            }

            state.RadialCenter = position;
            return true;
        }

        if (TryStripPrefix(name, "position-", out value))
        {
            if (!TryUnwrapArbitrary(value, out var content) || !TryParsePositionPair(content, out var horizontal, out var vertical))
            {
                return false;
            }

            state.ImagePosition = new MaskPosition(
                new MaskLength(horizontal.Fraction, horizontal.Pixels),
                new MaskLength(vertical.Fraction, vertical.Pixels));
            return true;
        }

        if (TryStripPrefix(name, "size-", out value))
        {
            if (!TryParseMaskSizes(value, allowAuto: true, out var width, out var height))
            {
                return false;
            }

            state.ImageLengths = (width, height);
            return true;
        }

        // Sets the size only. It takes a from-* or to-* class to get a gradient.
        if (TryStripPrefix(name, "radial-", out value) &&
            TryParseMaskSizes(value, allowAuto: false, out var radiusX, out var radiusY))
        {
            state.RadialRadius = (radiusX!.Value, radiusY);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses one or two sizes in brackets, such as [50%_90%]. The second one is null when it is left out or auto.
    /// </summary>
    private static bool TryParseMaskSizes(string value, bool allowAuto, out MaskLength? first, out MaskLength? second)
    {
        first = null;
        second = null;

        if (!TryUnwrapArbitrary(value, out var content))
        {
            return false;
        }

        var parts = content.Split('_', StringSplitOptions.RemoveEmptyEntries);

        return parts.Length is 1 or 2 &&
            TryParseSize(parts[0], out first) &&
            (parts.Length == 1 || TryParseSize(parts[1], out second));

        bool TryParseSize(string part, out MaskLength? size)
        {
            size = null;

            if (allowAuto && part == "auto")
            {
                return true;
            }

            if (!TryParseMaskLength($"[{part}]", out var length) || length.Fraction < 0 || length.Pixels < 0)
            {
                return false;
            }

            size = length;
            return true;
        }
    }

    private static bool TryApplyMaskStop(string name, ref MaskState state)
    {
        var separator = name.IndexOf('-');

        if (separator < 0)
        {
            return false;
        }

        var target = name[..separator];
        var rest = name[(separator + 1)..];
        var isFrom = TryStripPrefix(rest, "from-", out var value);

        if (!isFrom && !TryStripPrefix(rest, "to-", out value))
        {
            return false;
        }

        Color? color = null;

        if (!TryParseMaskLength(value, out var position))
        {
            if (!TryParseGradientColor(value, out var parsed))
            {
                return false;
            }

            color = parsed;
        }
        else if (target == "conic" && position.Pixels != 0)
        {
            // A conic gradient runs along an angle, where a length has no meaning.
            return false;
        }

        switch (target)
        {
            case "t": state.Top = Change(state.Top); break;
            case "r": state.Right = Change(state.Right); break;
            case "b": state.Bottom = Change(state.Bottom); break;
            case "l": state.Left = Change(state.Left); break;
            case "x": (state.Left, state.Right) = (Change(state.Left), Change(state.Right)); break;
            case "y": (state.Top, state.Bottom) = (Change(state.Top), Change(state.Bottom)); break;
            case "linear": state.Linear = Change(state.Linear); break;
            case "radial": state.Radial = Change(state.Radial); break;
            case "conic": state.Conic = Change(state.Conic); break;
            default: return false;
        }

        state.Source = MaskSource.Gradients;

        if (target is not ("radial" or "conic"))
        {
            state.UsesEdges = target != "linear";
        }

        return true;

        MaskGradient Change(MaskGradient gradient)
        {
            var stop = isFrom ? gradient.From : gradient.To;
            stop = color is { } newColor ? stop with { Color = newColor } : stop with { Position = position };
            return isFrom ? gradient with { From = stop, IsUsed = true } : gradient with { To = stop, IsUsed = true };
        }
    }

    // A whole percentage, a step of the spacing scale, or either in brackets.
    private static bool TryParseMaskLength(string value, out MaskLength length)
    {
        length = default;

        if (TryParseStopPosition(value, out var fraction))
        {
            length = new MaskLength(fraction, 0);
            return true;
        }

        if (value.Length > 0 &&
            (value[0] == '[' ? TryParseArbitraryDouble(value, out var pixels) : TryGetSpacingStep(value, out pixels)))
        {
            length = new MaskLength(0, pixels);
            return true;
        }

        return false;

        // Unlike p-px, there is no mask-b-from-px.
        static bool TryGetSpacingStep(string step, out double pixels)
        {
            pixels = 0;
            return char.IsAsciiDigit(step[0]) && SpacingScale.TryGetPixels(step, out pixels);
        }
    }

    private static DeferredValue? CreateMaskValue(AvaloniaObject element, MaskState state)
    {
        if (state.Source == MaskSource.None)
        {
            return null;
        }

        var size = element is Visual visual ? visual.Bounds.Size : default;

        // Nothing is drawn before layout, so any size will do until then.
        if (size.Width <= 0 || size.Height <= 0)
        {
            size = new Size(1, 1);
        }

        if (state.Source == MaskSource.Image)
        {
            return new DeferredValue((state, size), () => BuildImageMask(element, state, size));
        }

        return TryBuildMaskGradients(state, size, out var brushes)
            ? new DeferredValue((state, size), () => CombineMasks(brushes, size))
            : null;
    }

    /// <summary>
    /// Creates a brush for every gradient in use. As in CSS, one that is not valid takes the others with it.
    /// </summary>
    private static bool TryBuildMaskGradients(MaskState state, Size size, out List<IBrush> brushes)
    {
        brushes = [];

        if (state.UsesEdges)
        {
            AddLinear(state.Left, 270, brushes);
            AddLinear(state.Right, 90, brushes);
            AddLinear(state.Bottom, 180, brushes);
            AddLinear(state.Top, 0, brushes);
        }
        else
        {
            AddLinear(state.Linear, state.LinearDegrees, brushes);
        }

        if (state.Radial.IsUsed)
        {
            if (!TryGetMaskRadius(state, size, out var radiusX, out var radiusY))
            {
                return false;
            }

            var center = ToRelativePoint(state.RadialCenter);
            brushes.Add(new RadialGradientBrush
            {
                Center = center,
                GradientOrigin = center,
                RadiusX = new RelativeScalar(radiusX / size.Width, RelativeUnit.Relative),
                RadiusY = new RelativeScalar(radiusY / size.Height, RelativeUnit.Relative),
                GradientStops = BuildMaskStops(state.Radial, radiusX),
            });
        }

        if (state.Conic.IsUsed)
        {
            brushes.Add(new ConicGradientBrush { Angle = state.ConicDegrees, GradientStops = BuildMaskStops(state.Conic, 1) });
        }

        return true;

        void AddLinear(MaskGradient gradient, double degrees, List<IBrush> target)
        {
            if (gradient.IsUsed)
            {
                var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
                var length = Math.Abs(size.Width * sin) + Math.Abs(size.Height * cos);
                var brush = new LinearGradientBrush { GradientStops = BuildMaskStops(gradient, length) };
                FitGradientAngle(brush, degrees, size);
                target.Add(brush);
            }
        }
    }

    private static GradientStops BuildMaskStops(MaskGradient gradient, double length)
    {
        var state = new GradientState();
        (state.From.Color, state.From.Position) = (gradient.From.Color, gradient.From.Position.Resolve(length) / length);
        (state.To.Color, state.To.Position) = (gradient.To.Color, gradient.To.Position.Resolve(length) / length);
        return BuildGradientStops(state);
    }

    private static bool TryGetMaskRadius(MaskState state, Size size, out double radiusX, out double radiusY)
    {
        // A center on the edge has a closest side at distance 0. CSS draws that as an almost flat ellipse.
        const double SmallestRadius = 0.01;

        if (state.RadialRadius is { } radius)
        {
            // A circle has one radius, which cannot be a percentage. An ellipse has two.
            var isValid = state.IsCircle ? radius.Y is null && radius.X.Fraction == 0 : radius.Y is not null;
            radiusX = radius.X.Resolve(size.Width);
            radiusY = radius.Y?.Resolve(size.Height) ?? radiusX;
            (radiusX, radiusY) = (Math.Max(radiusX, SmallestRadius), Math.Max(radiusY, SmallestRadius));
            return isValid;
        }

        var x = state.RadialCenter.FractionX * size.Width;
        var y = state.RadialCenter.FractionY * size.Height;
        var isClosest = state.RadialSize is MaskRadialSize.ClosestSide or MaskRadialSize.ClosestCorner;
        var isCorner = state.RadialSize is MaskRadialSize.ClosestCorner or MaskRadialSize.FarthestCorner;
        radiusX = Pick(Math.Abs(x), Math.Abs(size.Width - x));
        radiusY = Pick(Math.Abs(y), Math.Abs(size.Height - y));

        if (state.IsCircle)
        {
            radiusX = radiusY = isCorner ? Math.Sqrt((radiusX * radiusX) + (radiusY * radiusY)) : Pick(radiusX, radiusY);
        }
        else if (isCorner)
        {
            // The ellipse through a corner has the proportions of the one that touches the sides.
            (radiusX, radiusY) = (radiusX * Math.Sqrt(2), radiusY * Math.Sqrt(2));
        }

        (radiusX, radiusY) = (Math.Max(radiusX, SmallestRadius), Math.Max(radiusY, SmallestRadius));
        return true;

        double Pick(double first, double second) => isClosest ? Math.Min(first, second) : Math.Max(first, second);
    }

    /// <summary>
    /// Combines masks so that only what all of them show stays visible (mask-composite: intersect). An element has one
    /// OpacityMask, so the others become the masks of nested drawings inside it.
    /// </summary>
    private static IBrush CombineMasks(List<IBrush> brushes, Size size)
    {
        if (brushes.Count == 1)
        {
            return brushes[0];
        }

        var box = new Rect(size);
        Drawing drawing = new GeometryDrawing { Geometry = new RectangleGeometry(box), Brush = brushes[0] };

        foreach (var brush in brushes.Skip(1))
        {
            drawing = new DrawingGroup { OpacityMask = brush, Children = { drawing } };
        }

        return DrawInBox(drawing, box);
    }

    // Draws at the natural size from the top left corner and leaves out what is outside the box.
    private static DrawingBrush DrawInBox(Drawing drawing, Rect box) => new(drawing)
    {
        Stretch = Stretch.None,
        AlignmentX = AlignmentX.Left,
        AlignmentY = AlignmentY.Top,
        SourceRect = new RelativeRect(box, RelativeUnit.Absolute),
    };

    private static DrawingBrush? BuildImageMask(AvaloniaObject element, MaskState state, Size size)
    {
        if (!TryLoadImage(element, state.ImageUrl, "mask", out var bitmap))
        {
            return null;
        }

        var tile = GetMaskTileSize(state, bitmap.Size, size);

        if (tile.Width <= 0 || tile.Height <= 0)
        {
            return null;
        }

        // A percentage aligns the same point of the image and the element, as in CSS.
        var (x, width) = Span(state.ImagePosition.X.Resolve(size.Width - tile.Width), tile.Width, size.Width, state.RepeatsX);
        var (y, height) = Span(state.ImagePosition.Y.Resolve(size.Height - tile.Height), tile.Height, size.Height, state.RepeatsY);

        // Avalonia lines tiles up with the origin of the drawing, so the drawing moves instead of the DestinationRect.
        var tiles = new DrawingGroup
        {
            Transform = new TranslateTransform(x, y),
            Children =
            {
                new GeometryDrawing
                {
                    Geometry = new RectangleGeometry(new Rect(0, 0, width, height)),
                    Brush = new ImageBrush(bitmap)
                    {
                        Stretch = Stretch.Fill,
                        TileMode = TileMode.Tile,
                        DestinationRect = new RelativeRect(new Rect(tile), RelativeUnit.Absolute),
                    },
                },
            },
        };

        return DrawInBox(tiles, new Rect(size));

        // Where the tiles along one axis start, and how long they are together.
        static (double Start, double Length) Span(double offset, double tile, double box, bool repeats)
        {
            if (!repeats)
            {
                return (offset, tile);
            }

            var start = offset - (Math.Ceiling(offset / tile) * tile);
            return (start, box - start);
        }
    }

    private static Size GetMaskTileSize(MaskState state, Size image, Size box)
    {
        if (state.ImageLengths is { } lengths)
        {
            var width = lengths.Width?.Resolve(box.Width);
            var height = lengths.Height?.Resolve(box.Height);

            return (width, height) switch
            {
                ({ } w, { } h) => new Size(w, h),
                ({ } w, null) => new Size(w, w * image.Height / image.Width),
                (null, { } h) => new Size(h * image.Width / image.Height, h),
                _ => image,
            };
        }

        return state.ImageSize switch
        {
            MaskImageSize.Cover => image * Math.Max(box.Width / image.Width, box.Height / image.Height),
            MaskImageSize.Contain => image * Math.Min(box.Width / image.Width, box.Height / image.Height),
            _ => image,
        };
    }
}
