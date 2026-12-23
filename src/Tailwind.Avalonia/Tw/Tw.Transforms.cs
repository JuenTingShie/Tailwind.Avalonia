using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Tailwind.Avalonia.Spacing;

namespace Tailwind.Avalonia;

public partial class Tw
{
    // Transform utilities (translate, rotate, scale, skew, origin) accumulate into one state object per class list
    // and are applied as a single RenderTransform, so several transform classes on one element combine.
    private sealed record TransformState
    {
        public bool HasTransform { get; set; }

        public double TranslateX { get; set; }

        public double TranslateY { get; set; }

        public double TranslateZ { get; set; }

        /// <summary>
        /// The translation as a fraction of the width of the element. It is 0 when <see cref="TranslateX"/> has the pixels.
        /// </summary>
        public double PartX { get; set; }

        /// <summary>
        /// The translation as a fraction of the height of the element.
        /// </summary>
        public double PartY { get; set; }

        public double ScaleX { get; set; } = 1;

        public double ScaleY { get; set; } = 1;

        public double ScaleZ { get; set; } = 1;

        /// <summary>
        /// Whether scale-3d or scale-z-* is there. In Tailwind, scale-50 sets the depth too, but only these two use it.
        /// </summary>
        public bool ScalesDepth { get; set; }

        public double RotateDegrees { get; set; }

        /// <summary>
        /// The axis of <see cref="RotateDegrees"/>. An axis that points straight at the viewer is always this default one.
        /// </summary>
        public Vector3D RotateAxis { get; set; } = AxisZ;

        public double RotateXDegrees { get; set; }

        public double RotateYDegrees { get; set; }

        public double RotateZDegrees { get; set; }

        public double SkewXDegrees { get; set; }

        public double SkewYDegrees { get; set; }

        public RelativePoint? Origin { get; set; }

        /// <summary>
        /// How the parent's perspective-* shows this element. Null when the parent has none.
        /// </summary>
        public Projection? Projection { get; set; }

        /// <summary>
        /// Whether the element leaves the plane of its parent, which is when a perspective makes a difference.
        /// </summary>
        public bool Is3D =>
            RotateXDegrees != 0 || RotateYDegrees != 0 || TranslateZ != 0 || (RotateDegrees != 0 && RotateAxis != AxisZ);
    }

    private static readonly Vector3D AxisX = new(1, 0, 0);

    private static readonly Vector3D AxisY = new(0, 1, 0);

    private static readonly Vector3D AxisZ = new(0, 0, 1);

    private static bool TryApplyTransformToken(string token, TransformState state)
    {
        if (token.Contains(':') || token.Contains('('))
        {
            return false;
        }

        if (token.StartsWith("origin-", StringComparison.Ordinal))
        {
            if (TryParseTransformOrigin(token["origin-".Length..], out var origin))
            {
                state.Origin = origin;
                return true;
            }

            return false;
        }

        var negative = token.StartsWith('-');
        var name = negative ? token[1..] : token;
        var sign = negative ? -1 : 1;

        if (TryStripPrefix(name, "translate-x-", out var value))
        {
            if (!TryParseTranslate(value, sign, out var pixels, out var part)) { return false; }
            state.TranslateX = pixels;
            state.PartX = part;
        }
        else if (TryStripPrefix(name, "translate-y-", out value))
        {
            if (!TryParseTranslate(value, sign, out var pixels, out var part)) { return false; }
            state.TranslateY = pixels;
            state.PartY = part;
        }
        else if (TryStripPrefix(name, "translate-z-", out value))
        {
            if (!TryParseTranslate(value, sign, out var pixels, out var part) || part != 0) { return false; }
            state.TranslateZ = pixels;
        }
        else if (TryStripPrefix(name, "translate-", out value))
        {
            if (!TryParseTranslate(value, sign, out var pixels, out var part)) { return false; }
            state.TranslateX = state.TranslateY = pixels;
            state.PartX = state.PartY = part;
        }
        else if (token == "rotate-none")
        {
            state.RotateDegrees = 0;
        }
        else if (TryStripPrefix(name, "rotate-x-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.RotateXDegrees = sign * degrees;
        }
        else if (TryStripPrefix(name, "rotate-y-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.RotateYDegrees = sign * degrees;
        }
        else if (TryStripPrefix(name, "rotate-z-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.RotateZDegrees = sign * degrees;
        }
        else if (!negative && TryStripPrefix(name, "rotate-", out value) && TryParseAxisRotation(value, out var axis, out var angle))
        {
            state.RotateDegrees = angle;
            state.RotateAxis = axis;
        }
        else if (TryStripPrefix(name, "rotate-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.RotateDegrees = sign * degrees;
            state.RotateAxis = AxisZ;
        }
        else if (TryStripPrefix(name, "scale-x-", out value))
        {
            if (!TryParseScale(value, out var factor)) { return false; }
            state.ScaleX = sign * factor;
        }
        else if (TryStripPrefix(name, "scale-y-", out value))
        {
            if (!TryParseScale(value, out var factor)) { return false; }
            state.ScaleY = sign * factor;
        }
        else if (TryStripPrefix(name, "scale-z-", out value))
        {
            if (!TryParseScale(value, out var factor)) { return false; }
            state.ScaleZ = sign * factor;
            state.ScalesDepth = true;
        }
        else if (token == "scale-3d")
        {
            state.ScalesDepth = true;
        }
        else if (TryStripPrefix(name, "scale-", out value))
        {
            if (!TryParseScale(value, out var factor)) { return false; }
            state.ScaleX = sign * factor;
            state.ScaleY = sign * factor;
            state.ScaleZ = sign * factor;
        }
        else if (TryStripPrefix(name, "skew-x-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.SkewXDegrees = sign * degrees;
        }
        else if (TryStripPrefix(name, "skew-y-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.SkewYDegrees = sign * degrees;
        }
        else if (TryStripPrefix(name, "skew-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.SkewXDegrees = sign * degrees;
            state.SkewYDegrees = sign * degrees;
        }
        else
        {
            return false;
        }

        state.HasTransform = true;
        return true;
    }

    private static bool TryStripPrefix(string token, string prefix, out string rest)
    {
        if (token.StartsWith(prefix, StringComparison.Ordinal) && token.Length > prefix.Length)
        {
            rest = token[prefix.Length..];
            return true;
        }

        rest = string.Empty;
        return false;
    }

    // Either the pixels or the part is set; the other one is 0.
    private static bool TryParseTranslate(string value, int sign, out double pixels, out double part)
    {
        pixels = 0;

        if (TryParsePart(value, out part))
        {
            var isDoubleNegative = sign < 0 && part < 0;
            part *= sign;
            return !isDoubleNegative;
        }

        var isValid = (SpacingScale.TryGetPixels(value, out pixels) || TryParseArbitraryDouble(value, out pixels)) &&
            double.IsFinite(pixels) && pixels >= 0;
        pixels *= sign;
        return isValid;
    }

    private static bool TryParseNumber(string text, out double number) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) &&
        double.IsFinite(number) &&
        !text.StartsWith('-') && !text.StartsWith('+') && !text.EndsWith('.');

    // Degrees: a bare non-negative number (rotate-45) or an arbitrary value such as rotate-[12.5deg].
    private static readonly (string Unit, double Degrees)[] AngleUnits =
    [
        ("grad", 0.9),
        ("turn", 360),
        ("rad", 180 / Math.PI),
        ("deg", 1),
    ];

    private static bool TryParseDegrees(string value, out double degrees)
    {
        if (TryUnwrapArbitrary(value, out var inner))
        {
            // CSS angle units: deg (default), rad, grad and turn.
            var perUnit = 1d;

            foreach (var (unit, factor) in AngleUnits)
            {
                if (inner.EndsWith(unit, StringComparison.Ordinal))
                {
                    inner = inner[..^unit.Length];
                    perUnit = factor;
                    break;
                }
            }

            var isNegative = inner.StartsWith('-');
            var ok = TryParseNumber(isNegative ? inner[1..] : inner, out degrees);
            degrees = (isNegative ? -degrees : degrees) * perUnit;
            return ok;
        }

        return TryParseNumber(value, out degrees);
    }

    // An axis and an angle, in either order: x_45deg, 45deg_y or the direction 1_1_0_45deg. Unlike TryParseDegrees, the angle
    // needs its unit, which is what tells it from the numbers of the direction.
    private static bool TryParseAxisRotation(string value, out Vector3D axis, out double degrees)
    {
        axis = AxisZ;
        degrees = 0;

        if (!TryUnwrapArbitrary(value, out var content) ||
            content.Split('_', StringSplitOptions.RemoveEmptyEntries) is not { Length: 2 or 4 } parts)
        {
            return false;
        }

        var isAngleFirst = char.IsLetter(parts[0][^1]) && parts[0].Length > 1;
        var angle = isAngleFirst ? parts[0] : parts[^1];
        var direction = isAngleFirst ? parts[1..] : parts[..^1];

        if (!char.IsLetter(angle[^1]) || !TryParseDegrees($"[{angle}]", out degrees))
        {
            return false;
        }

        switch (direction)
        {
            case ["x"]:
                axis = AxisX;
                return true;

            case ["y"]:
                axis = AxisY;
                return true;

            case ["z"]:
                return true;

            case [var first, var second, var third]
                when TryParseSignedNumber(first, out var x) &&
                     TryParseSignedNumber(second, out var y) &&
                     TryParseSignedNumber(third, out var z):
                if (x == 0 && y == 0)
                {
                    // Seen from behind, the element turns the other way. A direction of only zeros does not turn it at all.
                    degrees *= Math.Sign(z);
                }
                else
                {
                    axis = Vector3D.Normalize(new Vector3D(x, y, z));
                }

                return true;

            default:
                return false;
        }
    }

    // Scale: a bare percentage (scale-150 = 1.5) or an arbitrary multiplier such as scale-[1.25].
    private static bool TryParseScale(string value, out double factor)
    {
        if (TryUnwrapArbitrary(value, out var inner))
        {
            var isNegative = inner.StartsWith('-');
            var ok = TryParseNumber(isNegative ? inner[1..] : inner, out factor);
            factor = isNegative ? -factor : factor;
            return ok;
        }

        if (TryParseNumber(value, out var percent))
        {
            factor = percent / 100;
            return true;
        }

        factor = default;
        return false;
    }

    // A position name, or in brackets two percentages, keywords or lengths with `_` standing for a space. RelativePoint has
    // one unit for both axes, so a length cannot be combined with a percentage or a keyword.
    private static bool TryParseTransformOrigin(string value, out RelativePoint origin)
    {
        if (TryUnwrapArbitrary(value, out var content))
        {
            return TryParseArbitraryOrigin(content, out origin);
        }

        (double X, double Y)? point = value switch
        {
            "center" => (0.5, 0.5),
            "top" => (0.5, 0),
            "top-right" => (1, 0),
            "right" => (1, 0.5),
            "bottom-right" => (1, 1),
            "bottom" => (0.5, 1),
            "bottom-left" => (0, 1),
            "left" => (0, 0.5),
            "top-left" => (0, 0),
            _ => null,
        };

        origin = point is { } p ? new RelativePoint(p.X, p.Y, RelativeUnit.Relative) : default;
        return point is not null;
    }

    private static bool TryParseArbitraryOrigin(string content, out RelativePoint origin)
    {
        var parts = content.Split('_', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 2 &&
            TryParseArbitraryDouble($"[{parts[0]}]", out var x) &&
            TryParseArbitraryDouble($"[{parts[1]}]", out var y))
        {
            origin = new RelativePoint(x, y, RelativeUnit.Absolute);
            return true;
        }

        // 0 is the same place as a percentage and as a length.
        var isRelative = TryParseObjectPositionValue(
            string.Join('_', parts.Select(static part => part == "0" ? "0%" : part)),
            out var position);
        origin = new RelativePoint(position.FractionX, position.FractionY, RelativeUnit.Relative);
        return isRelative && position is { PixelsX: 0, PixelsY: 0 };
    }

    /// <summary>
    /// The classes that each transform was built from, so that a transition can go through the angles between two 3D
    /// rotations. A matrix no longer tells them apart.
    /// </summary>
    private static readonly ConditionalWeakTable<TransformOperations, TransformState> TransformSources = [];

    private static readonly TransformState NoTransform = new();

    private static TransformState? SourceOf(TransformOperations transform) =>
        TransformSources.TryGetValue(transform, out var state) ? state : transform.IsIdentity ? NoTransform : null;

    private static TransformOperations BuildTransform(TransformState state)
    {
        var transform = state.Is3D ? Build3DTransform(state) : BuildFlatTransform(state);
        TransformSources.Add(transform, state);
        return transform;
    }

    private static TransformOperations BuildFlatTransform(TransformState state)
    {
        var builder = new TransformOperations.Builder(5);

        // CSS applies translate outermost, then rotate, then scale. Avalonia multiplies operations for row vectors,
        // so they are appended in the reverse order to get the same result (a translation is not rotated or scaled).
        if (state.SkewXDegrees != 0 || state.SkewYDegrees != 0)
        {
            builder.AppendSkew(state.SkewXDegrees * Math.PI / 180, state.SkewYDegrees * Math.PI / 180);
        }

        if (state.RotateZDegrees != 0)
        {
            builder.AppendRotate(state.RotateZDegrees * Math.PI / 180);
        }

        if (state.ScaleX != 1 || state.ScaleY != 1)
        {
            builder.AppendScale(state.ScaleX, state.ScaleY);
        }

        if (state.RotateDegrees != 0)
        {
            builder.AppendRotate(state.RotateDegrees * Math.PI / 180);
        }

        if (state.TranslateX != 0 || state.TranslateY != 0)
        {
            builder.AppendTranslate(state.TranslateX, state.TranslateY);
        }

        return builder.Build();
    }

    // CSS applies skew, rotateZ, rotateY and rotateX first, then scale, rotate and translate. Only the ends of the x and y
    // axes have to be followed, because the element itself is flat. Their depth only matters for the perspective.
    private static TransformOperations Build3DTransform(TransformState state)
    {
        var skew = BuildFlatTransform(new TransformState { SkewXDegrees = state.SkewXDegrees, SkewYDegrees = state.SkewYDegrees }).Value;
        var x = Turn(new Vector3D(skew.M11, skew.M12, 0));
        var y = Turn(new Vector3D(skew.M21, skew.M22, 0));
        var matrix = new Matrix(x.X, x.Y, y.X, y.Y, state.TranslateX, state.TranslateY);

        if (state.Projection is { } projection)
        {
            matrix = Project(matrix, x.Z / projection.Distance, y.Z / projection.Distance, state.TranslateZ / projection.Distance, projection);
        }

        var builder = new TransformOperations.Builder(1);
        builder.AppendMatrix(matrix);
        return builder.Build();

        Vector3D Turn(Vector3D vector)
        {
            vector = Rotate(vector, AxisZ, state.RotateZDegrees);
            vector = Rotate(vector, AxisY, state.RotateYDegrees);
            vector = Rotate(vector, AxisX, state.RotateXDegrees);
            vector = new Vector3D(vector.X * state.ScaleX, vector.Y * state.ScaleY, vector.Z * DepthScaleOf(state));
            return Rotate(vector, state.RotateAxis, state.RotateDegrees);
        }
    }

    private static double DepthScaleOf(TransformState state) => state.ScalesDepth ? state.ScaleZ : 1;

    /// <summary>
    /// Turns a vector around an axis of length 1 (Rodrigues' formula).
    /// </summary>
    private static Vector3D Rotate(Vector3D vector, Vector3D axis, double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        var cross = new Vector3D(
            (axis.Y * vector.Z) - (axis.Z * vector.Y),
            (axis.Z * vector.X) - (axis.X * vector.Z),
            (axis.X * vector.Y) - (axis.Y * vector.X));
        return (vector * cos) + (cross * sin) + (axis * (Vector3D.Dot(axis, vector) * (1 - cos)));
    }

    // The depths say how far a unit along x, a unit along y and the transform origin come towards the viewer, as a part of
    // the distance to the viewer. Dividing by 1 - depth enlarges what is closer. That is done around the viewpoint instead
    // of the origin.
    private static Matrix Project(Matrix matrix, double depthX, double depthY, double depth, Projection projection)
    {
        var isParallel = depthX == 0 && depthY == 0;

        if (isParallel && depth >= 1)
        {
            // All of the element is behind the viewer.
            return new Matrix(0, 0, 0, 0, 0, 0);
        }

        // Dividing everything by the same number changes nothing, but leaves a plain matrix when the element is parallel to
        // the screen. A negative number would show what is behind the viewer.
        var unit = depth < 1 ? 1 - depth : 1;

        return new Matrix(
            (matrix.M11 + (projection.OffsetX * depthX)) / unit,
            (matrix.M12 + (projection.OffsetY * depthX)) / unit,
            -depthX / unit,
            (matrix.M21 + (projection.OffsetX * depthY)) / unit,
            (matrix.M22 + (projection.OffsetY * depthY)) / unit,
            -depthY / unit,
            (matrix.M31 + (projection.OffsetX * depth)) / unit,
            (matrix.M32 + (projection.OffsetY * depth)) / unit,
            (1 - depth) / unit);
    }

    /// <summary>
    /// The transform between two others. As in CSS, each class moves from its old value to its new one.
    /// </summary>
    internal static ITransform InterpolateTransform(ITransform? from, ITransform? to, double progress)
    {
        var start = from as TransformOperations ?? TransformOperations.Identity;
        var end = to as TransformOperations ?? TransformOperations.Identity;

        return SourceOf(start) is { } first && SourceOf(end) is { } second
            ? BuildTransform(Interpolate(first, second, progress))
            : TransformOperations.Interpolate(start, end, progress);
    }

    private static TransformState Interpolate(TransformState from, TransformState to, double progress)
    {
        // An end that stays in the plane has no projection, but looks the same with that of the other end.
        var start = from.Projection ?? to.Projection;
        var end = to.Projection ?? from.Projection;
        var (axis, degrees) = InterpolateRotation(from, to, progress);

        return new TransformState
        {
            TranslateX = Between(from.TranslateX, to.TranslateX),
            TranslateY = Between(from.TranslateY, to.TranslateY),
            TranslateZ = Between(from.TranslateZ, to.TranslateZ),
            ScaleX = Between(from.ScaleX, to.ScaleX),
            ScaleY = Between(from.ScaleY, to.ScaleY),
            ScaleZ = Between(DepthScaleOf(from), DepthScaleOf(to)),
            ScalesDepth = true,
            RotateDegrees = degrees,
            RotateAxis = axis,
            RotateXDegrees = Between(from.RotateXDegrees, to.RotateXDegrees),
            RotateYDegrees = Between(from.RotateYDegrees, to.RotateYDegrees),
            RotateZDegrees = Between(from.RotateZDegrees, to.RotateZDegrees),
            SkewXDegrees = Between(from.SkewXDegrees, to.SkewXDegrees),
            SkewYDegrees = Between(from.SkewYDegrees, to.SkewYDegrees),
            Projection = start is { } a && end is { } b
                ? new Projection(Between(a.Distance, b.Distance), Between(a.OffsetX, b.OffsetX), Between(a.OffsetY, b.OffsetY))
                : null,
        };

        double Between(double first, double second) => first + ((second - first) * progress);
    }

    // Around one axis, the angle changes. An end that is not turned takes the axis of the other. Between two axes, CSS takes
    // the shortest way from one position to the other.
    private static (Vector3D Axis, double Degrees) InterpolateRotation(TransformState from, TransformState to, double progress)
    {
        if (from.RotateAxis == to.RotateAxis || from.RotateDegrees == 0 || to.RotateDegrees == 0)
        {
            var axis = from.RotateDegrees == 0 ? to.RotateAxis : from.RotateAxis;
            return (axis, from.RotateDegrees + ((to.RotateDegrees - from.RotateDegrees) * progress));
        }

        var rotation = Quaternion.Slerp(QuaternionOf(from), QuaternionOf(to), (float)progress);
        var direction = new Vector3D(rotation.X, rotation.Y, rotation.Z);
        var length = direction.Length;

        return length == 0
            ? (AxisZ, 0)
            : (Vector3D.Normalize(direction), 2 * Math.Atan2(length, rotation.W) * 180 / Math.PI);

        static Quaternion QuaternionOf(TransformState state) => Quaternion.CreateFromAxisAngle(
            new Vector3((float)state.RotateAxis.X, (float)state.RotateAxis.Y, (float)state.RotateAxis.Z),
            (float)(state.RotateDegrees * Math.PI / 180));
    }

    /// <summary>
    /// Avalonia's own transition mixes the matrices, which would squash an element that turns around instead of turning it.
    /// </summary>
    private sealed class TransformTransition : InterpolatingTransitionBase<ITransform?>
    {
        protected override ITransform? Interpolate(double progress, ITransform? from, ITransform? to) =>
            InterpolateTransform(from, to, progress);
    }
}
