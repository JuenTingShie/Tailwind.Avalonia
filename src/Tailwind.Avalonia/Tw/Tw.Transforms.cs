using System.Globalization;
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

        public double ScaleX { get; set; } = 1;

        public double ScaleY { get; set; } = 1;

        public double RotateDegrees { get; set; }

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
        public bool Is3D => RotateXDegrees != 0 || RotateYDegrees != 0;
    }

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
            if (!TryParseTranslate(value, out var pixels)) { return false; }
            state.TranslateX = sign * pixels;
        }
        else if (TryStripPrefix(name, "translate-y-", out value))
        {
            if (!TryParseTranslate(value, out var pixels)) { return false; }
            state.TranslateY = sign * pixels;
        }
        else if (TryStripPrefix(name, "translate-", out value))
        {
            if (!TryParseTranslate(value, out var pixels)) { return false; }
            state.TranslateX = sign * pixels;
            state.TranslateY = sign * pixels;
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
        else if (TryStripPrefix(name, "rotate-", out value))
        {
            if (!TryParseDegrees(value, out var degrees)) { return false; }
            state.RotateDegrees = sign * degrees;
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
        else if (TryStripPrefix(name, "scale-", out value))
        {
            if (!TryParseScale(value, out var factor)) { return false; }
            state.ScaleX = sign * factor;
            state.ScaleY = sign * factor;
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

    private static bool TryParseTranslate(string value, out double pixels) =>
        (SpacingScale.TryGetPixels(value, out pixels) || TryParseArbitraryDouble(value, out pixels)) &&
        double.IsFinite(pixels) && pixels >= 0;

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
        return isRelative;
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

    // CSS applies skew, rotateZ, rotateY and rotateX first and scale, rotate and translate, which stay in the plane, last.
    // The depth that the two rotations give a point only matters for the perspective.
    private static TransformOperations Build3DTransform(TransformState state)
    {
        var (sinX, cosX) = Math.SinCos(state.RotateXDegrees * Math.PI / 180);
        var (sinY, cosY) = Math.SinCos(state.RotateYDegrees * Math.PI / 180);

        var before = BuildFlatTransform(new TransformState
        {
            SkewXDegrees = state.SkewXDegrees,
            SkewYDegrees = state.SkewYDegrees,
            RotateZDegrees = state.RotateZDegrees,
        }).Value;
        var after = BuildFlatTransform(state with { SkewXDegrees = 0, SkewYDegrees = 0, RotateZDegrees = 0 }).Value;
        var matrix = before * new Matrix(cosY, sinY * sinX, 0, cosX, 0, 0) * after;

        if (state.Projection is { } projection)
        {
            // How far a unit along x and along y comes towards the viewer, as a part of the distance to the viewer.
            var depthX = ((before.M12 * sinX) - (before.M11 * sinY * cosX)) / projection.Distance;
            var depthY = ((before.M22 * sinX) - (before.M21 * sinY * cosX)) / projection.Distance;

            // Dividing by 1 - depth enlarges what is closer. That is done around the viewpoint instead of the origin.
            matrix = new Matrix(
                matrix.M11 + (projection.OffsetX * depthX),
                matrix.M12 + (projection.OffsetY * depthX),
                -depthX,
                matrix.M21 + (projection.OffsetX * depthY),
                matrix.M22 + (projection.OffsetY * depthY),
                -depthY,
                matrix.M31,
                matrix.M32,
                1);
        }

        var builder = new TransformOperations.Builder(1);
        builder.AppendMatrix(matrix);
        return builder.Build();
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

        return new TransformState
        {
            TranslateX = Between(from.TranslateX, to.TranslateX),
            TranslateY = Between(from.TranslateY, to.TranslateY),
            ScaleX = Between(from.ScaleX, to.ScaleX),
            ScaleY = Between(from.ScaleY, to.ScaleY),
            RotateDegrees = Between(from.RotateDegrees, to.RotateDegrees),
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

    /// <summary>
    /// Avalonia's own transition mixes the matrices, which would squash an element that turns around instead of turning it.
    /// </summary>
    private sealed class TransformTransition : InterpolatingTransitionBase<ITransform?>
    {
        protected override ITransform? Interpolate(double progress, ITransform? from, ITransform? to) =>
            InterpolateTransform(from, to, progress);
    }
}
