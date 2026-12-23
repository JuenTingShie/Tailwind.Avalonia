using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Media;
using AvaloniaColors = Avalonia.Media.Colors;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The angle of a gradient built by bg-linear-&lt;angle&gt;. Its end points depend on the size of the element, so
    /// they are set again whenever that changes.
    /// </summary>
    private static readonly AttachedProperty<double?> GradientAngleProperty =
        AvaloniaProperty.RegisterAttached<Tw, LinearGradientBrush, double?>("GradientAngle");

    private abstract record GradientShape;

    private sealed record LinearDirectionShape(RelativePoint Start, RelativePoint End) : GradientShape;

    private sealed record LinearAngleShape(double Degrees) : GradientShape;

    private sealed record RadialShape(ObjectPosition Center) : GradientShape;

    private sealed record ConicShape(double Degrees, ObjectPosition Center) : GradientShape;

    // bg-linear-*, bg-radial or bg-conic and from-*, via-*, to-* collect into one gradient brush that replaces the
    // element's Background, since Avalonia has a single Background brush instead of CSS's separate background-image.
    private sealed class GradientState
    {
        public GradientShape? Shape { get; set; }

        public GradientStopState From { get; } = new(0);

        public GradientStopState Via { get; } = new(0.5);

        public GradientStopState To { get; } = new(1);

        public bool IsUsable => Shape is not null && (From.Color is not null || Via.Color is not null || To.Color is not null);

        public object Signature =>
            (Shape, From.Color, From.Position, Via.Color, Via.Position, To.Color, To.Position);
    }

    private sealed class GradientStopState(double defaultPosition)
    {
        public Color? Color { get; set; }

        public double Position { get; set; } = defaultPosition;
    }

    private static bool TryApplyGradientToken(string token, GradientState state)
    {
        if (token.Contains(':') || token.Contains('('))
        {
            return false;
        }

        if (TryParseGradientShape(token, out var shape))
        {
            state.Shape = shape;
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

        if (!TryParseGradientColor(value, out var color))
        {
            return false;
        }

        stop.Color = color;
        return true;
    }

    private static bool TryParseGradientColor(string value, out Color color)
    {
        color = default;

        if (!TryParseBrushUtility("bg-" + value, out var utility) || utility.Brush is not ISolidColorBrush solid)
        {
            return false;
        }

        color = Color.FromArgb(
            (byte)Math.Round(solid.Color.A * solid.Opacity),
            solid.Color.R,
            solid.Color.G,
            solid.Color.B);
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

        if (!value.EndsWith('%') || !TryParseNonNegativeInteger(value[..^1], out var whole))
        {
            return false;
        }

        position = whole / 100d;
        return true;
    }

    private static bool TryParseGradientShape(string token, [NotNullWhen(true)] out GradientShape? shape)
    {
        var isNegative = token.StartsWith('-');
        var name = isNegative ? token[1..] : token;
        var sign = isNegative ? -1 : 1;
        shape = null;

        if (TryStripPrefix(name, "bg-linear-", out var value))
        {
            if (!isNegative && TryStripPrefix(value, "to-", out var side))
            {
                shape = ParseLinearDirection(side);
            }
            else if (TryParseNonNegativeInteger(value, out var whole))
            {
                shape = new LinearAngleShape(sign * whole);
            }
            else if (TryUnwrapArbitrary(value, out var content) && TryParseCssAngle(content, out var degrees))
            {
                shape = new LinearAngleShape(sign * degrees);
            }
        }
        else if (TryStripPrefix(name, "bg-conic-", out value) && TryParseNonNegativeInteger(value, out var angle))
        {
            shape = new ConicShape(sign * angle, ObjectPosition.Center);
        }
        else if (!isNegative)
        {
            shape = name switch
            {
                "bg-radial" => new RadialShape(ObjectPosition.Center),
                "bg-conic" => new ConicShape(0, ObjectPosition.Center),
                _ => ParseArbitraryGradientShape(name),
            };
        }

        return shape is not null;
    }

    // bg-radial-[at_<position>] and bg-conic-[from_<angle>_at_<position>], where either half of the latter is optional.
    private static GradientShape? ParseArbitraryGradientShape(string name)
    {
        if (TryStripPrefix(name, "bg-radial-", out var value))
        {
            return TryUnwrapArbitrary(value, out var position) && TryParseGradientCenter(position, out var radialCenter)
                ? new RadialShape(radialCenter)
                : null;
        }

        if (!TryStripPrefix(name, "bg-conic-", out value) || !TryUnwrapArbitrary(value, out var content))
        {
            return null;
        }

        var degrees = 0d;

        if (TryStripPrefix(content, "from_", out var rest))
        {
            var end = rest.IndexOf('_');

            if (!TryParseCssAngle(end < 0 ? rest : rest[..end], out degrees))
            {
                return null;
            }

            if (end < 0)
            {
                return new ConicShape(degrees, ObjectPosition.Center);
            }

            content = rest[(end + 1)..];
        }

        return TryParseGradientCenter(content, out var center) ? new ConicShape(degrees, center) : null;
    }

    private static bool TryParseGradientCenter(string value, out ObjectPosition center)
    {
        center = default;
        return TryStripPrefix(value, "at_", out var position) && TryParseObjectPositionValue(position, out center);
    }

    // Unlike rotate-[<angle>], which also accepts a bare number, CSS gradients need a unit.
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

    // CSS ignores the hue of a fully transparent stop, but Avalonia mixes it in (AvaloniaColors.Transparent is white), which
    // would tint the fade. Giving the stop its neighbor's hue makes the color fade out unchanged.
    private static Color FadeInto(Color stop, Color neighbor) =>
        stop.A == 0 ? Color.FromArgb(0, neighbor.R, neighbor.G, neighbor.B) : stop;

    private static IBrush BuildGradientBrush(GradientState state)
    {
        var stops = BuildGradientStops(state);

        switch (state.Shape)
        {
            case LinearDirectionShape linear:
                return new LinearGradientBrush { StartPoint = linear.Start, EndPoint = linear.End, GradientStops = stops };

            case LinearAngleShape linear:
                var brush = new LinearGradientBrush { GradientStops = stops };
                brush.SetValue(GradientAngleProperty, linear.Degrees);
                FitGradientAngle(brush, linear.Degrees, default);
                return brush;

            case RadialShape radial:
                var origin = ToRelativePoint(radial.Center);
                return new RadialGradientBrush
                {
                    Center = origin,
                    GradientOrigin = origin,
                    RadiusX = FarthestCornerRadius(radial.Center.FractionX),
                    RadiusY = FarthestCornerRadius(radial.Center.FractionY),
                    GradientStops = stops,
                };

            case ConicShape conic:
                return new ConicGradientBrush
                {
                    Angle = conic.Degrees,
                    Center = ToRelativePoint(conic.Center),
                    GradientStops = stops,
                };

            default:
                throw new InvalidOperationException("The gradient has no shape.");
        }
    }

    private static RelativePoint ToRelativePoint(ObjectPosition position) =>
        new(position.FractionX, position.FractionY, RelativeUnit.Relative);

    // The CSS default is an ellipse through the farthest corner with the proportions of one that touches the farthest
    // sides, which makes each radius sqrt(2) times the distance to the farthest side.
    private static RelativeScalar FarthestCornerRadius(double center) =>
        new(Math.Sqrt(2) * Math.Max(Math.Abs(center), Math.Abs(1 - center)), RelativeUnit.Relative);

    /// <summary>
    /// Sets the end points of a gradient at an angle. The CSS gradient line runs through the center and is just long
    /// enough for the first and last color to reach the corners. An element without a size counts as a square.
    /// </summary>
    private static void FitGradientAngle(LinearGradientBrush brush, double degrees, Size size)
    {
        var (width, height) = size.Width > 0 && size.Height > 0 ? (size.Width, size.Height) : (1, 1);
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        var halfLength = (Math.Abs(width * sin) + Math.Abs(height * cos)) / 2;
        var x = sin * halfLength / width;
        var y = cos * halfLength / height;

        brush.StartPoint = new RelativePoint(0.5 - x, 0.5 + y, RelativeUnit.Relative);
        brush.EndPoint = new RelativePoint(0.5 + x, 0.5 - y, RelativeUnit.Relative);
    }

    private static GradientStops BuildGradientStops(GradientState state)
    {
        var from = state.From.Color ?? AvaloniaColors.Transparent;
        var to = state.To.Color ?? AvaloniaColors.Transparent;
        var start = state.From.Position;
        var stops = new GradientStops();

        // As in CSS, a stop that would come before the one in front of it moves up to it.
        if (state.Via.Color is { } via)
        {
            var middle = Math.Max(start, state.Via.Position);
            stops.Add(new GradientStop(FadeInto(from, via), start));
            stops.Add(new GradientStop(FadeInto(via, from), middle));

            // A transparent middle fades out of one color and into another, so it needs a stop for each side.
            if (FadeInto(via, to) != FadeInto(via, from))
            {
                stops.Add(new GradientStop(FadeInto(via, to), middle));
            }

            stops.Add(new GradientStop(FadeInto(to, via), Math.Max(middle, state.To.Position)));
        }
        else
        {
            stops.Add(new GradientStop(FadeInto(from, to), start));
            stops.Add(new GradientStop(FadeInto(to, from), Math.Max(start, state.To.Position)));
        }

        return stops[0].Offset < 0 || stops[^1].Offset > 1 ? CutToGradientLine(stops) : stops;
    }

    // Offsets only go from 0 to 1 in Avalonia, so stops outside that range (to-150%) are replaced by the colors that the
    // gradient has at its ends.
    private static GradientStops CutToGradientLine(GradientStops stops)
    {
        var cut = new GradientStops { new GradientStop(ColorAt(stops, 0), 0) };
        cut.AddRange(stops.Where(static stop => stop.Offset is > 0 and < 1));
        cut.Add(new GradientStop(ColorAt(stops, 1), 1));
        return cut;
    }

    private static Color ColorAt(GradientStops stops, double offset)
    {
        var next = stops.FirstOrDefault(stop => stop.Offset >= offset);
        var previous = stops.LastOrDefault(stop => stop.Offset < offset);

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
