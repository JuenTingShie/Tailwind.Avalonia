using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using TwClass.Core;
using TwClass.Spacing;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TwClass;

public partial class Tw
{
    private const string OpacityMaskName = "OpacityMask";
    private const string MaskPositionHint = "[length:";

    private enum MaskSource
    {
        None,
        Gradients,
        Image,
    }

    /// <summary>
    /// How a mask combines with the ones behind it.
    /// </summary>
    private enum MaskComposite
    {
        Add,
        Intersect,
        Subtract,
        Exclude,
    }

    private readonly record struct MaskStop(Color Color, CssLength Position);

    private readonly record struct MaskGradient(MaskStop From, MaskStop To, bool IsUsed)
    {
        public static MaskGradient Default { get; } = new(
            new MaskStop(AvaloniaColors.Black, default),
            new MaskStop(AvaloniaColors.Transparent, new CssLength(1, 0)),
            false);

        public CssGradient WithShape(GradientShape shape) => new(
            shape,
            new ValueList<GradientColor>(new GradientColor(From.Color, From.Position), new GradientColor(To.Color, To.Position)),
            new GradientBlend(BlendSpace.Srgb));
    }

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

        /// <summary>
        /// The whole gradient of mask-linear-[70deg,black,transparent], which replaces <see cref="Linear"/>.
        /// </summary>
        public CssGradient? LinearImage { get; set; }

        public MaskGradient Radial { get; set; } = MaskGradient.Default;

        public RadialShape RadialShape { get; set; } = new(ObjectPosition.Center);

        /// <summary>
        /// The whole gradient of mask-radial-[...], which replaces <see cref="Radial"/>.
        /// </summary>
        public CssGradient? RadialImage { get; set; }

        public MaskGradient Conic { get; set; } = MaskGradient.Default;

        public double ConicDegrees { get; set; }

        /// <summary>
        /// The whole gradient of mask-conic-[...], which replaces <see cref="Conic"/>.
        /// </summary>
        public CssGradient? ConicImage { get; set; }

        public ImageLayers Layers { get; set; } = ImageLayers.Default;

        /// <summary>
        /// How the masks combine when a class says so. Gradient classes intersect by default, and the images of mask-[...]
        /// add up.
        /// </summary>
        public MaskComposite? Composite { get; set; }

        /// <summary>
        /// The box that the masks are placed in, from mask-origin-*.
        /// </summary>
        public ElementBox Origin { get; set; } = ElementBox.Border;

        /// <summary>
        /// The box outside of which nothing is visible, from mask-clip-*.
        /// </summary>
        public ElementBox Clip { get; set; } = ElementBox.Border;

        /// <summary>
        /// Whether the masks change with the border and padding of the element.
        /// </summary>
        public readonly bool UsesInnerBoxes => (Origin, Clip) != (ElementBox.Border, ElementBox.Border);

        /// <summary>
        /// Whether the masks are combined pixel by pixel, for the pixel density of the screen.
        /// </summary>
        public readonly bool IsBlended => Composite is MaskComposite.Subtract or MaskComposite.Exclude;
    }

    private static bool TryApplyMaskToken(string token, ref MaskState state)
    {
        var isNegative = token.StartsWith("-mask-", StringComparison.Ordinal);

        if (!TryStripPrefix(isNegative ? token[1..] : token, "mask-", out var name) || HasUnsupportedSyntax(token))
        {
            return false;
        }

        return TryApplyMaskAngle(name, isNegative ? -1 : 1, ref state) ||
            (!isNegative && (TryApplyMaskKeyword(name, ref state) ||
                TryApplyMaskPlacement(name, ref state) ||
                TryApplyMaskGradient(name, ref state) ||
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
            state.LinearImage = null;
            state.UsesEdges = false;
        }
        else if (TryStripPrefix(name, "conic-", out value) && TryParseMaskAngle(value, out degrees))
        {
            state.ConicDegrees = sign * degrees;
            state.Conic = state.Conic with { IsUsed = true };
            state.ConicImage = null;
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

        var isWhole = ClassNumber.TryParseWhole(value, out int whole);
        degrees = whole;
        return isWhole;
    }

    private static bool TryApplyMaskKeyword(string name, ref MaskState state)
    {
        switch (name)
        {
            case "none": state.Source = MaskSource.None; return true;
            case "circle": state.RadialShape = state.RadialShape with { IsCircle = true }; return true;
            case "ellipse": state.RadialShape = state.RadialShape with { IsCircle = false }; return true;
            case "radial-closest-side": SetExtent(RadialExtent.ClosestSide, ref state); return true;
            case "radial-closest-corner": SetExtent(RadialExtent.ClosestCorner, ref state); return true;
            case "radial-farthest-side": SetExtent(RadialExtent.FarthestSide, ref state); return true;
            case "radial-farthest-corner": SetExtent(RadialExtent.FarthestCorner, ref state); return true;
            case "add": state.Composite = MaskComposite.Add; return true;
            case "intersect": state.Composite = MaskComposite.Intersect; return true;
            case "subtract": state.Composite = MaskComposite.Subtract; return true;
            case "exclude": state.Composite = MaskComposite.Exclude; return true;
            case "origin-border": state.Origin = ElementBox.Border; return true;
            case "origin-padding": state.Origin = ElementBox.Padding; return true;
            case "origin-content": state.Origin = ElementBox.Content; return true;
            case "clip-border": state.Clip = ElementBox.Border; return true;
            case "clip-padding": state.Clip = ElementBox.Padding; return true;
            case "clip-content": state.Clip = ElementBox.Content; return true;
        }

        if (TryStripPrefix(name, "radial-at-", out var center) && TryGetNamedPosition(center, out var position))
        {
            state.RadialShape = state.RadialShape with { Center = position };
            return true;
        }

        return false;

        static void SetExtent(RadialExtent extent, ref MaskState state) =>
            state.RadialShape = state.RadialShape with { Extent = extent, Radius = null };
    }

    // mask-[...] with one or more images, and the classes that place them.
    private static bool TryApplyMaskPlacement(string name, ref MaskState state)
    {
        var layers = state.Layers;

        if (TryParseImages(name, out var images))
        {
            state.Layers = layers with { Images = images };
            state.Source = MaskSource.Image;
            return true;
        }

        var isPlacement = TryApplyImagePlacement(name, ref layers);
        state.Layers = layers;
        return isPlacement;
    }

    // mask-linear-[70deg,black,transparent] and the same for radial and conic.
    private static bool TryApplyMaskGradient(string name, ref MaskState state)
    {
        GradientKind? kind = name.Split("-[")[0] switch
        {
            "linear" => GradientKind.Linear,
            "radial" => GradientKind.Radial,
            "conic" => GradientKind.Conic,
            _ => null,
        };

        if (kind is null ||
            !TryUnwrapArbitrary(name[(name.IndexOf('-') + 1)..], out var content) ||
            !TryParseGradientArguments(kind.Value, content, out var shape, out var colors, out var blend) ||
            colors is null)
        {
            return false;
        }

        var gradient = new CssGradient(shape, colors, blend);
        state.Source = MaskSource.Gradients;

        switch (kind)
        {
            case GradientKind.Linear: (state.LinearImage, state.UsesEdges) = (gradient, false); break;
            case GradientKind.Radial: state.RadialImage = gradient; break;
            default: state.ConicImage = gradient; break;
        }

        return true;
    }

    private static bool TryApplyMaskValue(string name, ref MaskState state)
    {
        if (TryStripPrefix(name, "radial-at-", out var value))
        {
            if (!TryUnwrapArbitrary(value, out var center) || !TryParseObjectPositionValue(center, out var position))
            {
                return false;
            }

            state.RadialShape = state.RadialShape with { Center = position };
            return true;
        }

        // Sets the size only. It takes a from-* or to-* class to get a gradient.
        if (TryStripPrefix(name, "radial-", out value) &&
            TryUnwrapArbitrary(value, out var content) &&
            TryParseImageSize(content, out var size) &&
            size.Width is { } radiusX)
        {
            // Neither a circle nor an ellipse has a single percentage or auto as its size. As in CSS, the mask is then
            // invalid as a whole, for which the single percentage stands.
            var isValid = !content.Contains("auto", StringComparison.Ordinal) && (size.Height is not null || radiusX.Fraction == 0);
            state.RadialShape = state.RadialShape with { Radius = isValid ? (radiusX, size.Height) : (new CssLength(1, 0), null) };
            state.RadialImage = null;
            return isValid;
        }

        return false;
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

        if (!TryParseMaskPosition(value, out var position))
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

    // A whole percentage, a step of the spacing scale, or either in brackets. For any other percentage in brackets, Tailwind
    // needs a type hint: mask-b-from-[length:33.3%].
    private static bool TryParseMaskPosition(string value, out CssLength length)
    {
        length = default;
        var hasHint = value.StartsWith(MaskPositionHint, StringComparison.Ordinal);

        if (hasHint)
        {
            value = $"[{value[MaskPositionHint.Length..]}";
        }

        if (!hasHint && value.EndsWith("%]", StringComparison.Ordinal) && !ClassNumber.TryParseWhole(value[1..^2], out int _))
        {
            return false;
        }

        if (TryParseStopPosition(value, out var fraction))
        {
            length = new CssLength(fraction, 0);
            return true;
        }

        if (value.Length > 0 &&
            (value[0] == '[' ? TryParseArbitraryDouble(value, out var pixels) : TryGetSpacingStep(value, out pixels)))
        {
            length = new CssLength(0, pixels);
            return true;
        }

        return false;

        // Unlike p-px, there is no mask-b-from-px.
        static bool TryGetSpacingStep(string step, out double pixels)
        {
            pixels = 0;
            return char.IsAsciiDigit(step[0]) && SpacingScale.TryGetStep(step, out pixels);
        }
    }

    private static DeferredValue? CreateMaskValue(AvaloniaObject element, MaskState state)
    {
        if (state.Source == MaskSource.None)
        {
            return null;
        }

        var size = SizeOf(element);

        // Nothing is drawn before layout, so any size will do until then.
        if (size.Width <= 0 || size.Height <= 0)
        {
            size = new Size(1, 1);
        }

        var isMirrored = element is Visual visual && IsDrawnMirrored(visual);

        var box = new Rect(size);
        var origin = BoxOf(element, state.Origin, box, isMirrored);
        var clip = BoxOf(element, state.Clip, box, isMirrored);
        var corners = state.Clip == ElementBox.Border ? default : CornersOf(element, isMirrored);

        var scaling = state.IsBlended ? RenderScalingOf(element) : 1;

        return new DeferredValue(
            (state, size, origin, clip, corners, isMirrored, scaling),
            () =>
            {
                // An element without room for its content shows nothing. It can get some later, so this is not a failure.
                if (origin is { Width: <= 0 } or { Height: <= 0 } || clip is { Width: <= 0 } or { Height: <= 0 })
                {
                    return Brushes.Transparent;
                }

                var isImage = state.Source == MaskSource.Image;
                var brushes = isImage
                    ? BuildMaskImages(element, state, box, origin, clip)
                    : BuildMaskGradients(state, box, origin, clip);
                var mask = brushes is { Count: > 0 }
                    ? CombineMasks(brushes, size, state.Composite ?? (isImage ? MaskComposite.Add : MaskComposite.Intersect), scaling)
                    : null;

                if (mask is not null && state.Clip != ElementBox.Border)
                {
                    var whole = new GeometryDrawing { Geometry = new RectangleGeometry(box), Brush = mask };
                    mask = DrawInBox(new DrawingGroup { ClipGeometry = RoundedBox(box, clip, corners), Children = { whole } }, box);
                }

                if (mask is null)
                {
                    return null;
                }

                // Avalonia lays a mask over everything that the element draws, also its shadow and what sticks out of it. An
                // absolute place keeps it on the box of the element. Nothing outside is shown, as in CSS.
                var placed = mask as DrawingBrush ??
                    DrawInBox(new GeometryDrawing { Geometry = new RectangleGeometry(box), Brush = mask }, box);
                placed.DestinationRect = new RelativeRect(box, RelativeUnit.Absolute);

                if (isMirrored)
                {
                    Mirror(placed).TransformOrigin = new RelativePoint(box.Center, RelativeUnit.Absolute);
                }

                return placed;
            });
    }

    /// <summary>
    /// Creates a brush for every gradient in use. As in CSS, one that is not valid takes the others with it.
    /// </summary>
    private static List<Brush> BuildMaskGradients(MaskState state, Rect box, Rect origin, Rect clip)
    {
        CssGradient?[] layers =
        [
            .. state.UsesEdges
                ? new[] { Linear(state.Left, 270), Linear(state.Right, 90), Linear(state.Bottom, 180), Linear(state.Top, 0) }
                : [state.LinearImage ?? Linear(state.Linear, state.LinearDegrees)],
            state.RadialImage ?? (state.Radial.IsUsed ? state.Radial.WithShape(state.RadialShape) : null),
            state.ConicImage ?? (state.Conic.IsUsed ? state.Conic.WithShape(new ConicShape(state.ConicDegrees, ObjectPosition.Center)) : null),
        ];

        var isInvalid = state is { RadialImage: null, Radial.IsUsed: true, RadialShape.IsValid: false };

        // In Tailwind a gradient without a class is there as well but hides nothing, so added up, nothing is hidden.
        if (isInvalid || (state.Composite == MaskComposite.Add && layers.Contains(null)))
        {
            return [];
        }

        return layers
            .Select(layer => layer is not null ? Build(layer) : state.IsBlended ? new SolidColorBrush(AvaloniaColors.White) : null)
            .OfType<Brush>()
            .ToList();

        Brush? Build(CssGradient gradient)
        {
            // Repeating or moving a gradient that fills the element changes nothing.
            if (!state.UsesInnerBoxes && state.Layers.SizeOf(0).IsKeyword)
            {
                return BuildGradientBrush(gradient, box.Size);
            }

            var placement = state.Layers with { Images = new ValueList<CssImage>(gradient) };
            return DrawImage(gradient, null, placement, 0, origin, clip) is { } drawing ? DrawInBox(drawing, box) : null;
        }

        static CssGradient? Linear(MaskGradient gradient, double degrees) =>
            gradient.IsUsed ? gradient.WithShape(new LinearAngleShape(degrees)) : null;
    }

    /// <summary>
    /// Combines masks. By default only what all of them show stays visible (mask-composite: intersect). An element has one
    /// OpacityMask, so the others become the masks of nested drawings inside it. Masks that add up are drawn on top of each
    /// other. The first mask is in front, which only matters for mask-subtract.
    /// </summary>
    private static Brush CombineMasks(List<Brush> brushes, Size size, MaskComposite composite, double scaling)
    {
        if (brushes.Count == 1)
        {
            return brushes[0];
        }

        var box = new Rect(size);

        if (composite is MaskComposite.Subtract or MaskComposite.Exclude)
        {
            var mode = composite == MaskComposite.Subtract ? BitmapBlendingMode.SourceOut : BitmapBlendingMode.Xor;
            return DrawInBox(Blend(brushes.AsEnumerable().Reverse().Select(Fill), box, mode, scaling), box);
        }

        if (composite == MaskComposite.Add)
        {
            var layers = new DrawingGroup();
            layers.Children.AddRange(brushes.Select(Fill));
            return DrawInBox(layers, box);
        }

        var drawing = Fill(brushes[0]);

        foreach (var brush in brushes.Skip(1))
        {
            drawing = new DrawingGroup { OpacityMask = brush, Children = { drawing } };
        }

        return DrawInBox(drawing, box);

        Drawing Fill(Brush brush) => new GeometryDrawing { Geometry = new RectangleGeometry(box), Brush = brush };
    }

    private static List<Brush> BuildMaskImages(AvaloniaObject element, MaskState state, Rect box, Rect origin, Rect clip)
    {
        var brushes = new List<Brush>();

        for (var i = 0; i < state.Layers.Images.Count; i++)
        {
            var image = state.Layers.Images[i];
            Bitmap? bitmap = null;

            if ((image is not ImageUrl { Url: var url } || TryLoadImage(element, url, "mask", out bitmap)) &&
                DrawImage(image, bitmap, state.Layers, i, origin, clip) is { } drawing)
            {
                brushes.Add(DrawInBox(drawing, box));
            }
        }

        return brushes;
    }
}
