using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Media;
using TwClass.Core;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// What a brush was built from, when that depends on the size of the element. The brush is fitted again whenever the
    /// size changes.
    /// </summary>
    private static readonly AttachedProperty<CssGradient?> GradientProperty =
        AvaloniaProperty.RegisterAttached<Tw, GradientBrush, CssGradient?>("Gradient");

    /// <summary>
    /// A repeating gradient whose colors take less room than this, in pixels or turns, is drawn in their average color.
    /// </summary>
    private const double SmallestPeriod = 1e-3;

    private abstract record GradientShape;

    private sealed record LinearDirectionShape(RelativePoint Start, RelativePoint End) : GradientShape
    {
        public static LinearDirectionShape Down { get; } = ParseLinearDirection("b")!;
    }

    private sealed record LinearAngleShape(double Degrees) : GradientShape;

    /// <summary>
    /// A circle or ellipse. The one or two lengths of <paramref name="Radius"/> replace the <paramref name="Extent"/>.
    /// </summary>
    private sealed record RadialShape(
        ObjectPosition Center,
        bool IsCircle = false,
        RadialExtent Extent = RadialExtent.FarthestCorner,
        (CssLength X, CssLength? Y)? Radius = null) : GradientShape
    {
        /// <summary>
        /// A circle has one radius, which cannot be a percentage. An ellipse has two.
        /// </summary>
        public bool IsValid =>
            Radius is not { } radius || (IsCircle ? radius.Y is null && radius.X.Fraction == 0 : radius.Y is not null);
    }

    private sealed record ConicShape(double Degrees, ObjectPosition Center) : GradientShape;

    private enum RadialExtent
    {
        FarthestCorner,
        FarthestSide,
        ClosestCorner,
        ClosestSide,
    }

    private enum GradientKind
    {
        Linear,
        Radial,
        Conic,
    }

    /// <summary>
    /// A color of a gradient and where it goes, or only the place where the colors around it are mixed half and half.
    /// </summary>
    private readonly record struct GradientColor(Color? Color, CssLength? Position, bool IsLegacy = true);

    /// <summary>
    /// A gradient as CSS describes it. A null <paramref name="Blend"/> depends on how the colors are written.
    /// </summary>
    private sealed record CssGradient(
        GradientShape Shape,
        ValueList<GradientColor> Colors,
        GradientBlend? Blend,
        bool IsRepeating = false) : CssImage
    {
        /// <summary>
        /// The color behind the gradient, which is mixed into its translucent colors.
        /// </summary>
        public Color? Backdrop { get; init; }

        /// <summary>
        /// Whether the brush is not the same for every size of the element.
        /// </summary>
        public bool DependsOnSize => Colors.Any(static color => color.Position is { Pixels: not 0 }) || Shape switch
        {
            LinearAngleShape => true,
            RadialShape { IsCircle: true } => true,
            RadialShape { Radius: { } radius } when radius.X.Pixels != 0 || radius.Y is { Pixels: not 0 } => true,
            RadialShape radial => HasPixels(radial.Center),
            ConicShape conic => HasPixels(conic.Center),
            _ => false,
        };

        /// <summary>
        /// As in CSS, colors in one of the old notations are mixed in sRGB. A single newer one changes that to Oklab.
        /// </summary>
        public GradientBlend EffectiveBlend =>
            Blend ?? new GradientBlend(Colors.All(static color => color.IsLegacy) ? BlendSpace.Srgb : BlendSpace.Oklab);

        private static bool HasPixels(ObjectPosition position) => position.PixelsX != 0 || position.PixelsY != 0;
    }

    // bg-linear-*, bg-radial or bg-conic and from-*, via-*, to-* collect into one gradient brush that replaces the
    // element's Background, since Avalonia has a single Background brush instead of CSS's separate background-image.
    private sealed class GradientState
    {
        public GradientShape? Shape { get; set; }

        public GradientBlend? Blend { get; set; }

        /// <summary>
        /// The colors of bg-linear-[25deg,red,teal], which replace those of from-*, via-* and to-*.
        /// </summary>
        public ValueList<GradientColor>? Colors { get; set; }

        public GradientStopState From { get; } = new(0);

        public GradientStopState Via { get; } = new(0.5);

        public GradientStopState To { get; } = new(1);

        /// <summary>
        /// Looks up the colors of the parent for from-inherit, via-inherit and to-inherit.
        /// </summary>
        public void ResolveInherit(Surroundings surroundings)
        {
            From.ResolveInherit(surroundings, static colors => colors.GradientFrom);
            Via.ResolveInherit(surroundings, static colors => colors.GradientVia);
            To.ResolveInherit(surroundings, static colors => colors.GradientTo);
        }

        public CssGradient? ToGradient(Func<Color> getCurrentColor)
        {
            if (Shape is null)
            {
                return null;
            }

            if (Colors is { } colors)
            {
                return new CssGradient(Shape, colors, Blend);
            }

            if (From.Color is null && Via.Color is null && To.Color is null)
            {
                return null;
            }

            return new CssGradient(
                Shape,
                Via.Color is null
                    ? new ValueList<GradientColor>(From.ToColor(getCurrentColor), To.ToColor(getCurrentColor))
                    : new ValueList<GradientColor>(
                        From.ToColor(getCurrentColor),
                        Via.ToColor(getCurrentColor),
                        To.ToColor(getCurrentColor)),
                Blend);
        }
    }

    private sealed class GradientStopState(double defaultPosition)
    {
        public ColorUtility? Color { get; set; }

        public bool IsLegacy { get; set; } = true;

        public double Position { get; set; } = defaultPosition;

        public void ResolveInherit(Surroundings surroundings, ClassColorPicker pick)
        {
            if (Color is { IsInherit: true })
            {
                Color = surroundings.InheritedClassColor(pick, BackgroundName);
            }
        }

        public GradientColor ToColor(Func<Color> getCurrentColor)
        {
            var color = Color is { } utility
                ? utility.Resolve(utility.IsCurrent ? getCurrentColor() : default)
                : global::Avalonia.Media.Colors.Transparent;
            return new GradientColor(color, new CssLength(Position, 0), IsLegacy);
        }
    }

    private static bool TryApplyGradientStopToken(string token, GradientState state)
    {
        if (HasUnsupportedSyntax(token))
        {
            return false;
        }

        if (token == "via-none")
        {
            state.Via.Color = null;
            return true;
        }

        return TryStripPrefix(token, "from-", out var value) ? TryApplyGradientStop(value, state.From)
            : TryStripPrefix(token, "via-", out value) ? TryApplyGradientStop(value, state.Via)
            : TryStripPrefix(token, "to-", out value) && TryApplyGradientStop(value, state.To);
    }

    private static bool TryApplyGradientStop(string value, GradientStopState stop)
    {
        if (TryParseStopPosition(value, out var position))
        {
            stop.Position = position;
            return true;
        }

        if (!TryParseColorUtility(value, out var color))
        {
            return false;
        }

        stop.Color = color;
        stop.IsLegacy = IsLegacyColor(value);
        return true;
    }

    // The colors of the theme are written as oklch(), except for these three. A color with an opacity is a color-mix().
    private static bool IsLegacyColor(string value) =>
        value is "black" or "white" or "transparent" or CurrentColorName or InheritColorName ||
        (TryUnwrapArbitrary(value, out var content) && IsLegacyCssColor(content));

    private static bool IsLegacyCssColor(string css) => !css.StartsWith("oklch(", StringComparison.OrdinalIgnoreCase);

    private static bool TryParseGradientColor(string value, out Color color)
    {
        color = default;

        if (!TryParseColorUtility(value, out var utility) || utility.IsCurrent || utility.IsInherit)
        {
            return false;
        }

        color = utility.Fixed;
        return true;
    }

    // from-10% takes whole percentages, from-[12.5%] any.
    private static bool TryParseStopPosition(string value, out double position)
    {
        position = 0;

        if (TryUnwrapArbitrary(value, out var content))
        {
            if (!content.EndsWith('%'))
            {
                return false;
            }

            var isNegative = content.StartsWith('-');

            if (!TryParseNumber(content[(isNegative ? 1 : 0)..^1], out var percent))
            {
                return false;
            }

            position = (isNegative ? -percent : percent) / 100;
            return true;
        }

        if (!value.EndsWith('%') || !ClassNumber.TryParseWhole(value[..^1], out int whole))
        {
            return false;
        }

        position = whole / 100d;
        return true;
    }

    /// <summary>
    /// Applies bg-linear-*, bg-radial-* or bg-conic-*, which choose the kind of gradient.
    /// </summary>
    private static bool TryApplyGradientShapeToken(string token, GradientState state)
    {
        if (HasUnsupportedSyntax(token))
        {
            return false;
        }

        var isNegative = token.StartsWith('-');
        var name = isNegative ? token[1..] : token;
        GradientKind? kind = name switch
        {
            _ when name.StartsWith("bg-linear-", StringComparison.Ordinal) => GradientKind.Linear,
            _ when name.StartsWith("bg-radial", StringComparison.Ordinal) => GradientKind.Radial,
            _ when name.StartsWith("bg-conic", StringComparison.Ordinal) => GradientKind.Conic,
            _ => null,
        };

        if (kind is not { } gradientKind)
        {
            return false;
        }

        // A slash in front of the bracket belongs to a modifier: bg-radial/[in_hsl].
        var bracket = name.IndexOf('[');

        if (bracket > 0 && !name[..bracket].Contains('/'))
        {
            return name[..bracket] == $"bg-{gradientKind.ToString().ToLowerInvariant()}-" &&
                TryApplyArbitraryGradient(gradientKind, name[bracket..], isNegative, state);
        }

        // Without a modifier Tailwind asks for Oklab.
        var blend = new GradientBlend(BlendSpace.Oklab);

        if (name.IndexOf('/') is var modifier and > 0)
        {
            if (!TryParseBlendModifier(name[(modifier + 1)..], out blend))
            {
                return false;
            }

            name = name[..modifier];
        }

        if (ParseNamedGradientShape(name, isNegative) is not { } shape)
        {
            return false;
        }

        (state.Shape, state.Blend, state.Colors) = (shape, blend, null);
        return true;
    }

    private static bool TryApplyArbitraryGradient(GradientKind kind, string value, bool isNegative, GradientState state)
    {
        if (!TryUnwrapArbitrary(value, out var content) ||
            !TryParseGradientArguments(kind, content, out var shape, out var colors, out var blend))
        {
            return false;
        }

        if (isNegative)
        {
            if (shape is not LinearAngleShape angle || colors is not null)
            {
                return false;
            }

            shape = new LinearAngleShape(-angle.Degrees);
        }

        (state.Shape, state.Blend, state.Colors) = (shape, blend, colors);
        return true;
    }

    private static GradientShape? ParseNamedGradientShape(string name, bool isNegative)
    {
        var sign = isNegative ? -1 : 1;

        if (TryStripPrefix(name, "bg-linear-", out var value))
        {
            return !isNegative && TryStripPrefix(value, "to-", out var side) ? ParseLinearDirection(side)
                : ClassNumber.TryParseWhole(value, out int degrees) ? new LinearAngleShape(sign * degrees)
                : null;
        }

        if (TryStripPrefix(name, "bg-conic-", out value))
        {
            return ClassNumber.TryParseWhole(value, out int degrees)
                ? new ConicShape(sign * degrees, ObjectPosition.Center)
                : null;
        }

        return (name, isNegative) switch
        {
            ("bg-radial", false) => new RadialShape(ObjectPosition.Center),
            ("bg-conic", false) => new ConicShape(0, ObjectPosition.Center),
            _ => null,
        };
    }

    /// <summary>
    /// Parses linear-gradient(...), radial-gradient(...) or conic-gradient(...), also with repeating- in front.
    /// </summary>
    private static bool TryParseGradientFunction(string text, [NotNullWhen(true)] out CssGradient? gradient)
    {
        gradient = null;
        var isRepeating = TryStripPrefix(text, "repeating-", out var once);
        text = isRepeating ? once : text;

        foreach (var kind in Enum.GetValues<GradientKind>())
        {
            if (TryStripPrefix(text, $"{kind.ToString().ToLowerInvariant()}-gradient(", out var rest) &&
                rest.EndsWith(')') &&
                TryParseGradientArguments(kind, rest[..^1], out var shape, out var colors, out var blend) &&
                colors is not null)
            {
                gradient = new CssGradient(shape, colors, blend, isRepeating);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Parses what CSS allows between the parentheses of a gradient: a shape, the colors, or both. The colors are null
    /// when there are none.
    /// </summary>
    private static bool TryParseGradientArguments(
        GradientKind kind,
        string content,
        [NotNullWhen(true)] out GradientShape? shape,
        out ValueList<GradientColor>? colors,
        out GradientBlend? blend)
    {
        colors = null;
        var arguments = SplitOutsideParentheses(content, ',').ToArray();
        var first = arguments[0].Split('_', StringSplitOptions.RemoveEmptyEntries).ToList();
        var isBlendValid = TryTakeBlend(first, out blend);
        shape = isBlendValid && (first.Count > 0 || blend is not null) ? ParseGradientShape(kind, first) : null;

        if (shape is not null)
        {
            return arguments is [_] || TryParseGradientColors(kind, arguments.AsSpan(1), out colors);
        }

        blend = null;
        shape = ParseGradientShape(kind, []);
        return TryParseGradientColors(kind, arguments, out colors) && shape is not null;
    }

    private static GradientShape? ParseGradientShape(GradientKind kind, List<string> words) => kind switch
    {
        GradientKind.Linear => ParseLinearShape(words),
        GradientKind.Radial => ParseRadialShape(words),
        _ => ParseConicShape(words),
    };

    private static GradientShape? ParseLinearShape(List<string> words)
    {
        if (words.Count == 0)
        {
            return LinearDirectionShape.Down;
        }

        if (words.Count == 1)
        {
            return TryParseCssAngle(words[0], out var degrees) ? new LinearAngleShape(degrees) : null;
        }

        var sides = words.Skip(1).ToArray();
        var vertical = sides.FirstOrDefault(static side => side is "top" or "bottom");
        var horizontal = sides.FirstOrDefault(static side => side is "left" or "right");
        var isValid = words[0] == "to" && sides.Length == (vertical is null ? 0 : 1) + (horizontal is null ? 0 : 1);
        return isValid ? ParseLinearDirection($"{vertical?[0]}{horizontal?[0]}") : null;
    }

    // circle, closest-side, 40px, 50% 80% and "at" with a position, all of them optional.
    private static RadialShape? ParseRadialShape(List<string> words)
    {
        if (!TryTakeCenter(words, out var center))
        {
            return null;
        }

        bool? isCircle = words.Remove("circle") ? true : words.Remove("ellipse") ? false : null;
        RadialExtent? extent = words is not [var name] ? null : name switch
        {
            "farthest-corner" => RadialExtent.FarthestCorner,
            "farthest-side" => RadialExtent.FarthestSide,
            "closest-corner" => RadialExtent.ClosestCorner,
            "closest-side" => RadialExtent.ClosestSide,
            _ => null,
        };

        if (extent is not null || words.Count == 0)
        {
            return new RadialShape(center, isCircle ?? false, extent ?? default);
        }

        if (words.Count > 2 ||
            !TryParseSize(words[0], out var radiusX) ||
            !TryParseSize(words[^1], out var radiusY))
        {
            return null;
        }

        var shape = new RadialShape(center, isCircle ?? (words.Count == 1), Radius: (radiusX, words.Count == 1 ? null : radiusY));
        return shape.IsValid ? shape : null;

        static bool TryParseSize(string word, out CssLength size) =>
            TryParseCssLength(word, out size) && size is { Fraction: >= 0, Pixels: >= 0 };
    }

    private static ConicShape? ParseConicShape(List<string> words)
    {
        var degrees = 0d;

        return TryTakeCenter(words, out var center) &&
            (words.Count == 0 || (words is ["from", var angle] && TryParseCssAngle(angle, out degrees)))
                ? new ConicShape(degrees, center)
                : null;
    }

    /// <summary>
    /// Takes "at" and the position after it away from the end of a list of words. Without them the position is the center.
    /// </summary>
    private static bool TryTakeCenter(List<string> words, out ObjectPosition center)
    {
        center = ObjectPosition.Center;
        var start = words.IndexOf("at");

        if (start < 0)
        {
            return true;
        }

        var isValid = TryParseObjectPositionValue(string.Join('_', words.Skip(start + 1)), out center);
        words.RemoveRange(start, words.Count - start);
        return isValid;
    }

    private static bool TryParseGradientColors(
        GradientKind kind,
        ReadOnlySpan<string> arguments,
        [NotNullWhen(true)] out ValueList<GradientColor>? colors)
    {
        colors = null;
        var parsed = new List<GradientColor>();

        foreach (var argument in arguments)
        {
            var words = SplitOutsideParentheses(argument, '_').Where(static word => word.Length > 0).ToArray();

            if (words is [var hint] && TryParsePosition(hint, out var middle))
            {
                parsed.Add(new GradientColor(null, middle));
                continue;
            }

            if (words.Length is < 1 or > 3 || !TryParseArbitraryColor($"[{words[0]}]", out var color))
            {
                return false;
            }

            var isLegacy = IsLegacyCssColor(words[0]);

            if (words.Length == 1)
            {
                parsed.Add(new GradientColor(color, null, isLegacy));
            }

            foreach (var word in words.Skip(1))
            {
                if (!TryParsePosition(word, out var position))
                {
                    return false;
                }

                parsed.Add(new GradientColor(color, position, isLegacy));
            }
        }

        // A color hint needs a color on both sides.
        var isValid = parsed.Count(static color => color.Color is not null) >= 2 &&
            parsed is [{ Color: not null }, .., { Color: not null }] &&
            !parsed.Zip(parsed.Skip(1)).Any(static pair => pair is { First.Color: null, Second.Color: null });

        if (isValid)
        {
            colors = new ValueList<GradientColor>([.. parsed]);
        }

        return isValid;

        // A conic gradient runs along an angle, where a length has no meaning.
        bool TryParsePosition(string word, out CssLength position)
        {
            if (kind != GradientKind.Conic)
            {
                return TryParseCssLength(word, out position);
            }

            var isAngle = TryParseCssAngle(word, out var degrees);
            position = new CssLength(degrees / 360, 0);
            return isAngle || (TryParseCssLength(word, out position) && position.Pixels == 0);
        }
    }

    /// <summary>
    /// Parses a length or percentage without brackets, as it is written inside a longer value.
    /// </summary>
    private static bool TryParseCssLength(string text, out CssLength length)
    {
        if (TryParseStopPosition($"[{text}]", out var fraction))
        {
            length = new CssLength(fraction, 0);
            return true;
        }

        var isLength = TryParseArbitraryDouble($"[{text}]", out var pixels);
        length = new CssLength(0, pixels);
        return isLength;
    }

    // Unlike TryParseDegrees, this does not accept 0 without a unit.
    private static bool TryParseCssAngle(string text, out double degrees)
    {
        degrees = 0;
        return text.Length > 0 && char.IsAsciiLetter(text[^1]) && TryParseDegrees($"[{text}]", out degrees);
    }

    private static LinearDirectionShape? ParseLinearDirection(string side)
    {
        (double X, double Y, double X2, double Y2)? line = side switch
        {
            "t" => (0.5, 1, 0.5, 0),
            "tr" => (0, 1, 1, 0),
            "r" => (0, 0.5, 1, 0.5),
            "br" => (0, 0, 1, 1),
            "b" => (0.5, 0, 0.5, 1),
            "bl" => (1, 0, 0, 1),
            "l" => (1, 0.5, 0, 0.5),
            "tl" => (1, 1, 0, 0),
            _ => null,
        };

        return line is { } l
            ? new LinearDirectionShape(
                new RelativePoint(l.X, l.Y, RelativeUnit.Relative),
                new RelativePoint(l.X2, l.Y2, RelativeUnit.Relative))
            : null;
    }

    /// <summary>
    /// Creates the brush that fills a box of this size with a gradient. A box without a size counts as a square.
    /// </summary>
    private static GradientBrush BuildGradientBrush(CssGradient gradient, Size size)
    {
        GradientBrush brush = gradient.Shape switch
        {
            RadialShape => new RadialGradientBrush(),
            ConicShape => new ConicGradientBrush(),
            _ => new LinearGradientBrush(),
        };

        if (gradient.DependsOnSize)
        {
            brush.SetValue(GradientProperty, gradient);
        }

        FitGradient(brush, gradient, size);
        return brush;
    }

    private static void FitGradient(GradientBrush brush, CssGradient gradient, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0)
        {
            size = new Size(1, 1);
        }

        var length = 1d;

        switch (brush, gradient.Shape)
        {
            case (LinearGradientBrush linear, LinearDirectionShape direction):
                (linear.StartPoint, linear.EndPoint) = (direction.Start, direction.End);
                var line = direction.End.Point - direction.Start.Point;
                length = new Vector(line.X * size.Width, line.Y * size.Height).Length;
                break;

            case (LinearGradientBrush linear, LinearAngleShape angle):
                length = FitGradientAngle(linear, angle.Degrees, size);
                break;

            case (RadialGradientBrush round, RadialShape radial):
                (length, var radiusY) = RadiusOf(radial, size);
                round.Center = round.GradientOrigin = ToRelativePoint(radial.Center, size);
                round.RadiusX = new RelativeScalar(length / size.Width, RelativeUnit.Relative);
                round.RadiusY = new RelativeScalar(radiusY / size.Height, RelativeUnit.Relative);
                break;

            case (ConicGradientBrush turning, ConicShape conic):
                turning.Angle = conic.Degrees;
                turning.Center = ToRelativePoint(conic.Center, size);
                break;
        }

        var stops = BlendColors(gradient, PlaceColors(gradient.Colors, length));

        if (gradient.IsRepeating)
        {
            RepeatStops(brush, gradient, stops, length);
        }
        else
        {
            brush.GradientStops = stops[0].Offset < 0 || stops[^1].Offset > 1 ? CutToGradientLine(stops) : stops;
        }

        if (gradient.Backdrop is { } backdrop)
        {
            foreach (var stop in brush.GradientStops)
            {
                stop.Color = PutInFrontOf(stop.Color, backdrop);
            }
        }
    }

    private static Color PutInFrontOf(Color front, Color back)
    {
        var frontAlpha = front.A / 255d;
        var backAlpha = back.A / 255d * (1 - frontAlpha);
        var alpha = frontAlpha + backAlpha;

        return alpha == 0
            ? front
            : Color.FromArgb((byte)Math.Round(alpha * 255), Mix(front.R, back.R), Mix(front.G, back.G), Mix(front.B, back.B));

        byte Mix(byte one, byte other) => (byte)Math.Round(((one * frontAlpha) + (other * backAlpha)) / alpha);
    }

    /// <summary>
    /// Repeats the colors of a gradient in both directions. Avalonia can only do that with the whole gradient line, which
    /// therefore becomes as long as the colors are. A conic gradient cannot repeat at all and gets every copy as stops.
    /// </summary>
    private static void RepeatStops(GradientBrush brush, CssGradient gradient, GradientStops stops, double length)
    {
        var start = stops[0].Offset;
        var period = stops[^1].Offset - start;

        if (period * length < SmallestPeriod)
        {
            brush.GradientStops = [new GradientStop(AverageColor(gradient), 0)];
            return;
        }

        var line = brush is ConicGradientBrush ? 1 : period;
        var copies = new GradientStops();

        for (var copy = Math.Floor(-start / period); start + (copy * period) < line; copy++)
        {
            copies.AddRange(stops.Select(stop => new GradientStop(stop.Color, (stop.Offset + (copy * period)) / line)));
        }

        brush.GradientStops = CutToGradientLine(copies);
        brush.SpreadMethod = GradientSpreadMethod.Repeat;

        switch (brush)
        {
            case LinearGradientBrush linear:
                var (from, to) = (linear.StartPoint.Point, linear.EndPoint.Point);
                linear.EndPoint = new RelativePoint(from + ((to - from) * period), RelativeUnit.Relative);
                break;

            case RadialGradientBrush round:
                round.RadiusX = new RelativeScalar(round.RadiusX.Scalar * period, RelativeUnit.Relative);
                round.RadiusY = new RelativeScalar(round.RadiusY.Scalar * period, RelativeUnit.Relative);
                break;
        }
    }

    /// <summary>
    /// The one color of a repeating gradient that has no length: the average with the colors spread evenly.
    /// </summary>
    private static Color AverageColor(CssGradient gradient)
    {
        var colors = new ValueList<GradientColor>([.. gradient.Colors.Select(static color => color with { Position = null })]);
        var stops = BlendColors(gradient, PlaceColors(colors, 1));
        double alpha = 0, red = 0, green = 0, blue = 0;

        // Every stop counts for half of the way to the ones next to it.
        for (var i = 0; i < stops.Count; i++)
        {
            var share = (stops[Math.Min(i + 1, stops.Count - 1)].Offset - stops[Math.Max(i - 1, 0)].Offset) / 2;
            var color = stops[i].Color;
            var weight = share * color.A;
            alpha += weight;
            red += weight * color.R;
            green += weight * color.G;
            blue += weight * color.B;
        }

        return alpha == 0
            ? default
            : Color.FromArgb(ToByte(alpha), ToByte(red / alpha), ToByte(green / alpha), ToByte(blue / alpha));

        static byte ToByte(double value) => (byte)Math.Round(value);
    }

    private static RelativePoint ToRelativePoint(ObjectPosition position, Size size) => new(
        position.FractionX + (position.PixelsX / size.Width),
        position.FractionY + (position.PixelsY / size.Height),
        RelativeUnit.Relative);

    private static (double X, double Y) RadiusOf(RadialShape shape, Size size)
    {
        // A center on the edge has a closest side at distance 0. CSS draws that as an almost flat ellipse.
        const double SmallestRadius = 0.01;

        double radiusX, radiusY;

        if (shape.Radius is { } radius)
        {
            radiusX = radius.X.Resolve(size.Width);
            radiusY = radius.Y?.Resolve(size.Height) ?? radiusX;
        }
        else
        {
            var x = (shape.Center.FractionX * size.Width) + shape.Center.PixelsX;
            var y = (shape.Center.FractionY * size.Height) + shape.Center.PixelsY;
            var isCorner = shape.Extent is RadialExtent.ClosestCorner or RadialExtent.FarthestCorner;
            radiusX = Pick(Math.Abs(x), Math.Abs(size.Width - x));
            radiusY = Pick(Math.Abs(y), Math.Abs(size.Height - y));

            if (shape.IsCircle)
            {
                radiusX = radiusY = isCorner ? Math.Sqrt((radiusX * radiusX) + (radiusY * radiusY)) : Pick(radiusX, radiusY);
            }
            else if (isCorner)
            {
                // The ellipse through a corner has the proportions of the one that touches the sides.
                (radiusX, radiusY) = (radiusX * Math.Sqrt(2), radiusY * Math.Sqrt(2));
            }
        }

        return (Math.Max(radiusX, SmallestRadius), Math.Max(radiusY, SmallestRadius));

        double Pick(double first, double second) => shape.Extent is RadialExtent.ClosestSide or RadialExtent.ClosestCorner
            ? Math.Min(first, second)
            : Math.Max(first, second);
    }

    /// <summary>
    /// Sets the end points of a gradient at an angle and returns the distance between them. The CSS gradient line runs
    /// through the center and is just long enough for the first and last color to reach the corners.
    /// </summary>
    private static double FitGradientAngle(LinearGradientBrush brush, double degrees, Size size)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        var length = Math.Abs(size.Width * sin) + Math.Abs(size.Height * cos);
        var x = sin * length / 2 / size.Width;
        var y = cos * length / 2 / size.Height;

        brush.StartPoint = new RelativePoint(0.5 - x, 0.5 + y, RelativeUnit.Relative);
        brush.EndPoint = new RelativePoint(0.5 + x, 0.5 - y, RelativeUnit.Relative);
        return length;
    }

    /// <summary>
    /// Turns the colors into stops, with more of them where Avalonia would mix two colors in another way.
    /// </summary>
    private static GradientStops BlendColors(CssGradient gradient, double[] offsets)
    {
        var blend = gradient.EffectiveBlend;
        var stops = new GradientStops();
        var previous = 0;

        for (var i = 1; i < offsets.Length; i++)
        {
            if (gradient.Colors[i].Color is null)
            {
                continue;
            }

            double? hint = i - previous > 1 ? offsets[previous + 1] : null;
            AddBlend(previous, i, hint);
            previous = i;
        }

        return stops;

        void AddBlend(int first, int last, double? hint)
        {
            var (start, end) = (offsets[first], offsets[last]);
            var from = FadeInto(gradient.Colors[first].Color!.Value, gradient.Colors[last].Color!.Value);
            var to = FadeInto(gradient.Colors[last].Color!.Value, gradient.Colors[first].Color!.Value);
            Add(from, start);

            if (end > start && (hint is not null || !IsMixedByAvalonia(from, to, blend)))
            {
                // CSS bends the progress so that it is a half at the hint.
                var middle = hint is { } place ? Math.Clamp((place - start) / (end - start), 1e-6, 1 - 1e-6) : 0.5;
                var exponent = Math.Log(0.5) / Math.Log(middle);

                for (var piece = 1; piece < PiecesPerBlend; piece++)
                {
                    var progress = (double)piece / PiecesPerBlend;
                    Add(Blend(from, to, Math.Pow(progress, exponent), blend), start + ((end - start) * progress));
                }
            }

            Add(to, end);
        }

        // Two blends share the color between them, unless that is transparent: it then fades out of one color and into
        // another, which takes a stop for each side.
        void Add(Color color, double offset)
        {
            if (stops.Count == 0 || stops[^1].Offset != offset || stops[^1].Color != color)
            {
                stops.Add(new GradientStop(color, offset));
            }
        }
    }

    /// <summary>
    /// Finds the place of every color. As in CSS, one that would come before the one in front of it moves up to it, and
    /// those without a position are spread evenly.
    /// </summary>
    private static double[] PlaceColors(ValueList<GradientColor> colors, double length)
    {
        var offsets = colors.Select(color => color.Position?.Resolve(length) / length).ToArray();
        offsets[0] ??= 0;
        offsets[^1] ??= 1;
        var previous = 0;

        for (var i = 1; i < offsets.Length; i++)
        {
            if (offsets[i] is not { } offset)
            {
                continue;
            }

            var start = offsets[previous]!.Value;
            offsets[i] = Math.Max(start, offset);

            for (var between = previous + 1; between < i; between++)
            {
                offsets[between] = start + ((offsets[i] - start) * (between - previous) / (i - previous));
            }

            previous = i;
        }

        return offsets.Select(static offset => offset!.Value).ToArray();
    }

    // Offsets only go from 0 to 1 in Avalonia, so stops outside that range (to-150%) are replaced by the colors that the
    // gradient has at its ends.
    private static GradientStops CutToGradientLine(GradientStops stops)
    {
        var cut = new GradientStops { new GradientStop(ColorAt(stops, 0, isAfter: true), 0) };
        cut.AddRange(stops.Where(static stop => stop.Offset is > 0 and < 1));
        cut.Add(new GradientStop(ColorAt(stops, 1, isAfter: false), 1));
        return cut;
    }

    // Where the color changes abruptly, there is one just before and another just after the offset.
    private static Color ColorAt(GradientStops stops, double offset, bool isAfter)
    {
        var next = stops.FirstOrDefault(stop => isAfter ? stop.Offset > offset : stop.Offset >= offset);
        var previous = stops.LastOrDefault(stop => isAfter ? stop.Offset <= offset : stop.Offset < offset);

        if (next is null || previous is null)
        {
            return (next ?? previous)!.Color;
        }

        var progress = (offset - previous.Offset) / (next.Offset - previous.Offset);
        return Color.FromArgb(
            Mix(previous.Color.A, next.Color.A),
            Mix(previous.Color.R, next.Color.R),
            Mix(previous.Color.G, next.Color.G),
            Mix(previous.Color.B, next.Color.B));

        byte Mix(byte first, byte second) => (byte)Math.Round(first + ((second - first) * progress));
    }
}
