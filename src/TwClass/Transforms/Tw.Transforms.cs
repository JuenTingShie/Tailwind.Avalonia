using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using TwClass.Core;
using TwClass.Spacing;

namespace TwClass;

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
        /// The translation as a part of the width of the element. It is null when <see cref="TranslateX"/> has the pixels.
        /// </summary>
        public RelativeLength? PartX { get; set; }

        /// <summary>
        /// The translation as a part of the height of the element.
        /// </summary>
        public RelativeLength? PartY { get; set; }

        public double ScaleX { get; set; } = 1;

        public double ScaleY { get; set; } = 1;

        public double ScaleZ { get; set; } = 1;

        /// <summary>
        /// Whether scale-3d or scale-z-* is there. In Tailwind, scale-50 sets the depth too, but only these two use it.
        /// </summary>
        public bool ScalesDepth { get; set; }

        public AxisRotation Rotation { get; set; } = AxisRotation.None;

        public double RotateXDegrees { get; set; }

        public double RotateYDegrees { get; set; }

        public double RotateZDegrees { get; set; }

        public double SkewXDegrees { get; set; }

        public double SkewYDegrees { get; set; }

        /// <summary>
        /// The value of transform-none or transform-[...], which stands in for rotate-x-*, rotate-y-*, rotate-z-* and
        /// skew-*. All of them set the CSS transform property, so the last one counts. Null when that is not this one.
        /// </summary>
        public ValueList<TransformFunction>? Functions { get; set; }

        public RelativePoint? Origin { get; set; }

        /// <summary>
        /// Whether backface-hidden is there. It only has an effect together with a transform.
        /// </summary>
        public bool HidesBackface { get; set; }

        /// <summary>
        /// How the parent's perspective-* shows this element. Null when the parent has none.
        /// </summary>
        public Projection? Projection { get; set; }

        /// <summary>
        /// Whether the element leaves the plane of its parent, which is when a perspective makes a difference.
        /// </summary>
        public bool Is3D => TranslateZ != 0 || Rotation.LeavesPlane || OwnFunctions.Any(static function => function.LeavesPlane);

        /// <summary>
        /// The CSS transform property. The first function is the outermost one.
        /// </summary>
        public IReadOnlyList<TransformFunction> OwnFunctions => Functions ?? (IReadOnlyList<TransformFunction>)
        [
            new RotateFunction(new AxisRotation(AxisX, RotateXDegrees)),
            new RotateFunction(new AxisRotation(AxisY, RotateYDegrees)),
            new RotateFunction(new AxisRotation(AxisZ, RotateZDegrees)),
            new SkewFunction(SkewXDegrees, SkewYDegrees),
        ];

        /// <summary>
        /// The transform that looks the same where left and right are swapped. The origin and the projection are not part
        /// of it.
        /// </summary>
        public TransformState Mirror() => this with
        {
            TranslateX = -TranslateX,
            PartX = PartX?.Negate(),
            Rotation = Rotation.Mirror(),
            RotateYDegrees = -RotateYDegrees,
            RotateZDegrees = -RotateZDegrees,
            SkewXDegrees = -SkewXDegrees,
            SkewYDegrees = -SkewYDegrees,
            Functions = Functions is { } functions
                ? new ValueList<TransformFunction>([.. functions.Select(static function => function.Mirror())])
                : null,
        };
    }

    /// <summary>
    /// A rotation around an axis of length 1. An axis that points straight at the viewer is always <see cref="AxisZ"/>.
    /// </summary>
    private readonly record struct AxisRotation(Vector3D Axis, double Degrees)
    {
        public static AxisRotation None { get; } = new(new Vector3D(0, 0, 1), 0);

        public bool LeavesPlane => Degrees != 0 && Axis != AxisZ;

        /// <summary>
        /// The rotation around a direction of any length. Seen from behind, the element turns the other way. A direction
        /// of only zeros does not turn it at all.
        /// </summary>
        public static AxisRotation Around(Vector3D direction, double degrees) => direction is { X: 0, Y: 0 }
            ? new AxisRotation(AxisZ, degrees * Math.Sign(direction.Z))
            : new AxisRotation(Vector3D.Normalize(direction), degrees);

        /// <summary>
        /// The rotation that looks the same where left and right are swapped. Around the x axis nothing changes.
        /// </summary>
        public AxisRotation Mirror() => Axis.X == 0
            ? this with { Degrees = -Degrees }
            : this with { Axis = new Vector3D(Axis.X, -Axis.Y, -Axis.Z) };
    }

    private static readonly Vector3D AxisX = new(1, 0, 0);

    private static readonly Vector3D AxisY = new(0, 1, 0);

    private static readonly Vector3D AxisZ = new(0, 0, 1);

    private static bool TryApplyTransformToken(string token, TransformState state)
    {
        if (TryStripPrefix(token, "transform-", out var list))
        {
            if (!TryParseTransformFunctions(list, out var functions)) { return false; }
            state.Functions = functions;
            state.HasTransform = true;
            return true;
        }

        if (token.Contains(':') || HasOtherParentheses(token))
        {
            return false;
        }

        if (token is "backface-hidden" or "backface-visible")
        {
            state.HidesBackface = token == "backface-hidden";
            return true;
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
            if (!TryParseTranslate(value, sign, out var pixels, out var part) || value.Contains('/') || part is not null) { return false; }
            state.TranslateZ = pixels;
        }
        else if (token == "translate-none")
        {
            state.TranslateX = state.TranslateY = state.TranslateZ = 0;
            state.PartX = state.PartY = null;
        }
        else if (TryStripPrefix(name, "translate-", out value))
        {
            if (!TryParseTranslate(value, sign, out var pixels, out var part)) { return false; }
            state.TranslateX = state.TranslateY = pixels;
            state.PartX = state.PartY = part;
        }
        else if (token == "rotate-none")
        {
            state.Rotation = AxisRotation.None;
        }
        else if (TryStripPrefix(name, "rotate-x-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.RotateXDegrees = sign * degrees;
            state.Functions = null;
        }
        else if (TryStripPrefix(name, "rotate-y-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.RotateYDegrees = sign * degrees;
            state.Functions = null;
        }
        else if (TryStripPrefix(name, "rotate-z-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.RotateZDegrees = sign * degrees;
            state.Functions = null;
        }
        else if (!negative && TryStripPrefix(name, "rotate-", out value) && TryParseAxisRotation(value, out var rotation))
        {
            state.Rotation = rotation;
        }
        else if (TryStripPrefix(name, "rotate-", out value))
        {
            // The rotate property takes no 0 without a unit either, unlike the functions behind rotate-x-* and skew-*.
            if (!TryParseDegrees(value, out var degrees) || (value is [.., var last, ']'] && !char.IsAsciiLetter(last))) { return false; }
            state.Rotation = new AxisRotation(AxisZ, sign * degrees);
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
        else if (token == "scale-none")
        {
            state.ScaleX = state.ScaleY = state.ScaleZ = 1;
            state.ScalesDepth = false;
        }
        else if (!negative && TryStripPrefix(name, "scale-", out value) && TryParseScaleList(value, out var factors))
        {
            (state.ScaleX, state.ScaleY, state.ScaleZ) = (factors[0], factors[1], factors is [_, _, var depth] ? depth : 1);
            state.ScalesDepth = factors.Length == 3;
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
            state.Functions = null;
        }
        else if (TryStripPrefix(name, "skew-y-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.SkewYDegrees = sign * degrees;
            state.Functions = null;
        }
        else if (TryStripPrefix(name, "skew-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.SkewXDegrees = sign * degrees;
            state.SkewYDegrees = sign * degrees;
            state.Functions = null;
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
    private static bool TryParseTranslate(string value, int sign, out double pixels, out RelativeLength? part)
    {
        pixels = 0;
        part = null;

        if (TryParseCalculation(value, RelativeTo.Element, out var calculation))
        {
            part = sign < 0 ? calculation.Negate() : calculation;
            return true;
        }

        if (TryParsePart(value, out var fraction))
        {
            part = fraction == 0 ? null : new RelativeLength(sign * fraction, RelativeTo.Element);
            return sign > 0 || fraction >= 0;
        }

        // Only a value in brackets can be negative itself, and not after another minus sign.
        var isValid = (SpacingScale.TryGetPixels(value, out pixels) && pixels >= 0) ||
            (TryParseArbitraryDouble(value, out pixels) && (pixels >= 0 || sign > 0));
        pixels *= sign;
        return isValid;
    }

    private static bool TryParseNumber(string text, out double number) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) &&
        double.IsFinite(number) &&
        !text.StartsWith('-') && !text.StartsWith('+') && !text.EndsWith('.');

    // Degrees: a whole number (rotate-45) or an arbitrary value such as rotate-[12.5deg], where only 0 can be
    // without a unit.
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
            // CSS angle units: deg, rad, grad and turn.
            var perUnit = 0d;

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
            ok &= perUnit != 0 || degrees == 0;
            degrees = (isNegative ? -degrees : degrees) * perUnit;
            return ok;
        }

        return ClassNumber.TryParseWhole(value, out degrees);
    }

    // An axis and an angle, in either order: x_45deg, 45deg_y or the direction 1_1_0_45deg. Unlike TryParseDegrees, the angle
    // needs its unit, which is what tells it from the numbers of the direction.
    private static bool TryParseAxisRotation(string value, out AxisRotation rotation)
    {
        rotation = default;

        if (!TryUnwrapArbitrary(value, out var content) ||
            content.Split('_', StringSplitOptions.RemoveEmptyEntries) is not { Length: 2 or 4 } parts)
        {
            return false;
        }

        var isAngleFirst = char.IsLetter(parts[0][^1]) && parts[0].Length > 1;
        var angle = isAngleFirst ? parts[0] : parts[^1];
        var direction = isAngleFirst ? parts[1..] : parts[..^1];

        if (!char.IsLetter(angle[^1]) || !TryParseDegrees($"[{angle}]", out var degrees))
        {
            return false;
        }

        Vector3D? axis = direction switch
        {
            ["x"] => AxisX,
            ["y"] => AxisY,
            ["z"] => AxisZ,
            [var first, var second, var third]
                when TryParseSignedNumber(first, out var x) &&
                     TryParseSignedNumber(second, out var y) &&
                     TryParseSignedNumber(third, out var z) => new Vector3D(x, y, z),
            _ => null,
        };

        rotation = axis is { } known ? AxisRotation.Around(known, degrees) : default;
        return axis is not null;
    }

    // Scale: a whole percentage (scale-150 = 1.5), or an arbitrary multiplier or percentage such as scale-[1.25] or scale-[125%].
    private static bool TryParseScale(string value, out double factor)
    {
        if (TryUnwrapArbitrary(value, out var inner))
        {
            return TryParseScaleFactor(inner, out factor);
        }

        if (ClassNumber.TryParseWhole(value, out double percent))
        {
            factor = percent / 100;
            return true;
        }

        factor = default;
        return false;
    }

    /// <summary>
    /// Parses a factor as CSS writes it: a number or a percentage, which can be negative.
    /// </summary>
    private static bool TryParseScaleFactor(string text, out double factor)
    {
        var isPercentage = text.EndsWith('%');
        var isNegative = text.StartsWith('-');
        var isValid = TryParseNumber(text[(isNegative ? 1 : 0)..(isPercentage ? ^1 : ^0)], out factor);
        factor = (isNegative ? -factor : factor) / (isPercentage ? 100 : 1);
        return isValid;
    }

    // scale-[1.2_80%] has a factor for each axis, and scale-[1.2_80%_2] one for the depth as well.
    private static bool TryParseScaleList(string value, out double[] factors)
    {
        factors = [];

        if (!TryUnwrapArbitrary(value, out var content) ||
            content.Split('_', StringSplitOptions.RemoveEmptyEntries) is not { Length: 2 or 3 } parts)
        {
            return false;
        }

        factors = new double[parts.Length];

        for (var index = 0; index < parts.Length; index++)
        {
            if (!TryParseScaleFactor(parts[index], out factors[index]))
            {
                return false;
            }
        }

        return true;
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
        var transform = state.Is3D || state.HidesBackface || state.Functions is { Count: > 0 } ? BuildMatrixTransform(state) : BuildFlatTransform(state);
        TransformSources.Add(transform, state);
        return transform;
    }

    private static TransformOperations BuildFlatTransform(TransformState state)
    {
        var builder = new TransformOperations.Builder(5);

        // CSS applies translate outermost, then rotate, then scale. Avalonia multiplies operations for row vectors,
        // so they are appended in the reverse order to get the same result (a translation is not rotated or scaled).
        var hasOwn = state.Functions is null;

        if (hasOwn && (state.SkewXDegrees != 0 || state.SkewYDegrees != 0))
        {
            builder.AppendSkew(state.SkewXDegrees * Math.PI / 180, state.SkewYDegrees * Math.PI / 180);
        }

        if (hasOwn && state.RotateZDegrees != 0)
        {
            builder.AppendRotate(state.RotateZDegrees * Math.PI / 180);
        }

        if (state.ScaleX != 1 || state.ScaleY != 1)
        {
            builder.AppendScale(state.ScaleX, state.ScaleY);
        }

        if (state.Rotation.Degrees != 0)
        {
            builder.AppendRotate(state.Rotation.Degrees * Math.PI / 180);
        }

        if (state.TranslateX != 0 || state.TranslateY != 0)
        {
            builder.AppendTranslate(state.TranslateX, state.TranslateY);
        }

        return builder.Build();
    }

    // CSS applies the transform property first, then scale, rotate and translate. The element itself is flat, so in the end
    // only the rows and columns for x, y and the position are left. The depth matters for the perspective of the parent.
    private static Matrix MatrixOf(TransformState state)
    {
        TransformFunction[] functions =
        [
            new TranslateFunction(new CssLength(0, state.TranslateX), new CssLength(0, state.TranslateY), state.TranslateZ),
            new RotateFunction(state.Rotation),
            new ScaleFunction(state.ScaleX, state.ScaleY, DepthScaleOf(state)),
            .. state.OwnFunctions,
        ];

        var product = functions.Reverse().Select(static function => function.ToMatrix()).Aggregate(Multiply);
        var matrix = new Matrix(
            product[0, 0], product[0, 1], product[0, 3],
            product[1, 0], product[1, 1], product[1, 3],
            product[3, 0], product[3, 1], product[3, 3]);

        if (state.Projection is { } projection)
        {
            matrix = Project(
                matrix,
                product[0, 2] / projection.Distance,
                product[1, 2] / projection.Distance,
                product[3, 2] / projection.Distance,
                projection);
        }

        return state.HidesBackface && ShowsBackface(product, matrix) ? Nothing : HideBehindViewer(matrix);
    }

    private static TransformOperations BuildMatrixTransform(TransformState state)
    {
        var builder = new TransformOperations.Builder(1);
        builder.AppendMatrix(MatrixOf(state));
        return builder.Build();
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
    private static Matrix Project(Matrix matrix, double depthX, double depthY, double depth, Projection projection) => new(
        matrix.M11 + (projection.OffsetX * depthX),
        matrix.M12 + (projection.OffsetY * depthX),
        matrix.M13 - depthX,
        matrix.M21 + (projection.OffsetX * depthY),
        matrix.M22 + (projection.OffsetY * depthY),
        matrix.M23 - depthY,
        matrix.M31 + (projection.OffsetX * depth),
        matrix.M32 + (projection.OffsetY * depth),
        matrix.M33 - depth);

    /// <summary>
    /// A transform that leaves nothing of an element to draw or to click.
    /// </summary>
    private static readonly Matrix Nothing = new(0, 0, 0, 0, 0, 0);

    /// <summary>
    /// Whether the element turns its back to the viewer. A mirrored element (-scale-x-100) does not.
    /// </summary>
    /// <param name="product">The transform with its depth.</param>
    /// <param name="matrix">What is left of it on the screen, with the perspective.</param>
    private static bool ShowsBackface(double[,] product, Matrix matrix)
    {
        // The outline of the element runs the other way around when it is turned or mirrored. The sign of the whole
        // transform tells the two apart, because only mirroring changes it.
        var whole = new Matrix4x4(
            (float)product[0, 0], (float)product[0, 1], (float)product[0, 2], (float)product[0, 3],
            (float)product[1, 0], (float)product[1, 1], (float)product[1, 2], (float)product[1, 3],
            (float)product[2, 0], (float)product[2, 1], (float)product[2, 2], (float)product[2, 3],
            (float)product[3, 0], (float)product[3, 1], (float)product[3, 2], (float)product[3, 3]);
        return matrix.GetDeterminant() * whole.GetDeterminant() < 0;
    }

    private static Matrix HideBehindViewer(Matrix matrix)
    {
        var isParallel = matrix is { M13: 0, M23: 0 };

        if (isParallel && matrix.M33 <= 0)
        {
            // All of the element is behind the viewer.
            return Nothing;
        }

        // Dividing everything by the same number changes nothing, but leaves a plain matrix when the element is parallel to
        // the screen. A negative number would show what is behind the viewer.
        var unit = matrix.M33 > 0 ? matrix.M33 : 1;

        return new Matrix(
            matrix.M11 / unit,
            matrix.M12 / unit,
            matrix.M13 / unit,
            matrix.M21 / unit,
            matrix.M22 / unit,
            matrix.M23 / unit,
            matrix.M31 / unit,
            matrix.M32 / unit,
            matrix.M33 / unit);
    }

    /// <summary>
    /// The transform between two others. As in CSS, each class moves from its old value to its new one.
    /// </summary>
    internal static ITransform InterpolateTransform(ITransform? from, ITransform? to, double progress)
    {
        var start = from as TransformOperations ?? TransformOperations.Identity;
        var end = to as TransformOperations ?? TransformOperations.Identity;

        return SourceOf(start) is { } first && SourceOf(end) is { } second && Interpolate(first, second, progress) is { } state
            ? BuildTransform(state)
            : TransformOperations.Interpolate(start, end, progress);
    }

    // Null when the functions of transform-[...] do not match. CSS then mixes matrices, and so does Avalonia.
    private static TransformState? Interpolate(TransformState from, TransformState to, double progress)
    {
        ValueList<TransformFunction>? functions = null;

        if ((from.Functions ?? to.Functions) is not null &&
            !TryInterpolateFunctions(ListOf(from), ListOf(to), progress, out functions))
        {
            return null;
        }

        // An end that stays in the plane has no projection, but looks the same with that of the other end.
        var start = from.Projection ?? to.Projection;
        var end = to.Projection ?? from.Projection;

        return new TransformState
        {
            // The end can be without any class for a transform, and then does not know.
            HidesBackface = ReferenceEquals(to, NoTransform) ? from.HidesBackface : to.HidesBackface,
            TranslateX = Between(from.TranslateX, to.TranslateX),
            TranslateY = Between(from.TranslateY, to.TranslateY),
            TranslateZ = Between(from.TranslateZ, to.TranslateZ),
            ScaleX = Between(from.ScaleX, to.ScaleX),
            ScaleY = Between(from.ScaleY, to.ScaleY),
            ScaleZ = Between(DepthScaleOf(from), DepthScaleOf(to)),
            ScalesDepth = true,
            Rotation = InterpolateRotation(from.Rotation, to.Rotation, progress),
            RotateXDegrees = Between(from.RotateXDegrees, to.RotateXDegrees),
            RotateYDegrees = Between(from.RotateYDegrees, to.RotateYDegrees),
            RotateZDegrees = Between(from.RotateZDegrees, to.RotateZDegrees),
            SkewXDegrees = Between(from.SkewXDegrees, to.SkewXDegrees),
            SkewYDegrees = Between(from.SkewYDegrees, to.SkewYDegrees),
            Functions = functions,
            Projection = start is { } a && end is { } b
                ? new Projection(Between(a.Distance, b.Distance), Between(a.OffsetX, b.OffsetX), Between(a.OffsetY, b.OffsetY))
                : null,
        };

        double Between(double first, double second) => Tw.Between(first, second, progress);

        // Without any of these classes there is no list to match, and every function of the other end starts from nothing.
        static IReadOnlyList<TransformFunction> ListOf(TransformState state) =>
            state is { Functions: null, RotateXDegrees: 0, RotateYDegrees: 0, RotateZDegrees: 0, SkewXDegrees: 0, SkewYDegrees: 0 }
                ? []
                : state.OwnFunctions;
    }

    // Around one axis, the angle changes. An end that is not turned takes the axis of the other. Between two axes, CSS takes
    // the shortest way from one position to the other.
    private static AxisRotation InterpolateRotation(AxisRotation from, AxisRotation to, double progress)
    {
        if (from.Axis == to.Axis || from.Degrees == 0 || to.Degrees == 0)
        {
            return new AxisRotation(from.Degrees == 0 ? to.Axis : from.Axis, Between(from.Degrees, to.Degrees, progress));
        }

        var rotation = Quaternion.Slerp(QuaternionOf(from), QuaternionOf(to), (float)progress);
        var direction = new Vector3D(rotation.X, rotation.Y, rotation.Z);
        var length = direction.Length;

        return length == 0
            ? AxisRotation.None
            : new AxisRotation(Vector3D.Normalize(direction), 2 * Math.Atan2(length, rotation.W) * 180 / Math.PI);

        static Quaternion QuaternionOf(AxisRotation rotation) => Quaternion.CreateFromAxisAngle(
            new Vector3((float)rotation.Axis.X, (float)rotation.Axis.Y, (float)rotation.Axis.Z),
            (float)(rotation.Degrees * Math.PI / 180));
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
