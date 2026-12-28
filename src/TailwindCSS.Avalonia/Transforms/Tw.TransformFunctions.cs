using System.Diagnostics.CodeAnalysis;
using Avalonia;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// One function of the CSS transform property.
    /// </summary>
    private abstract record TransformFunction
    {
        /// <summary>
        /// The function of the same kind that changes nothing.
        /// </summary>
        public abstract TransformFunction Identity { get; }

        /// <summary>
        /// Whether it takes the element out of the plane of its parent.
        /// </summary>
        public virtual bool LeavesPlane => false;

        /// <summary>
        /// The 4x4 matrix for row vectors, which is the order in which matrix3d() lists its numbers.
        /// </summary>
        public abstract double[,] ToMatrix();

        /// <summary>
        /// The function part of the way to another one. Null when the two can only be mixed as matrices.
        /// </summary>
        public abstract TransformFunction? Towards(TransformFunction end, double progress);

        /// <summary>
        /// The function that looks the same where left and right are swapped.
        /// </summary>
        public abstract TransformFunction Mirror();
    }

    private sealed record TranslateFunction(CssLength X, CssLength Y, double Z) : TransformFunction
    {
        public override TransformFunction Identity => new TranslateFunction(default, default, 0);

        public override bool LeavesPlane => Z != 0;

        public bool IsRelative => X.Fraction != 0 || Y.Fraction != 0;

        public TranslateFunction Resolve(Size size) =>
            new(new CssLength(0, X.Resolve(size.Width)), new CssLength(0, Y.Resolve(size.Height)), Z);

        public override double[,] ToMatrix() => new[,] { { 1, 0, 0, 0 }, { 0, 1, 0, 0 }, { 0, 0, 1, 0 }, { X.Pixels, Y.Pixels, Z, 1 } };

        public override TransformFunction? Towards(TransformFunction end, double progress) => end is TranslateFunction to
            ? new TranslateFunction(
                new CssLength(0, Between(X.Pixels, to.X.Pixels, progress)),
                new CssLength(0, Between(Y.Pixels, to.Y.Pixels, progress)),
                Between(Z, to.Z, progress))
            : null;

        public override TransformFunction Mirror() => this with { X = new CssLength(-X.Fraction, -X.Pixels) };
    }

    private sealed record ScaleFunction(double X, double Y, double Z) : TransformFunction
    {
        public override TransformFunction Identity => new ScaleFunction(1, 1, 1);

        public override double[,] ToMatrix() => new[,] { { X, 0, 0, 0 }, { 0, Y, 0, 0 }, { 0, 0, Z, 0 }, { 0, 0, 0, 1 } };

        public override TransformFunction? Towards(TransformFunction end, double progress) => end is ScaleFunction to
            ? new ScaleFunction(Between(X, to.X, progress), Between(Y, to.Y, progress), Between(Z, to.Z, progress))
            : null;

        public override TransformFunction Mirror() => this;
    }

    private sealed record RotateFunction(AxisRotation Rotation) : TransformFunction
    {
        public override TransformFunction Identity => new RotateFunction(Rotation with { Degrees = 0 });

        public override bool LeavesPlane => Rotation.LeavesPlane;

        public override double[,] ToMatrix()
        {
            var x = Rotate(AxisX, Rotation.Axis, Rotation.Degrees);
            var y = Rotate(AxisY, Rotation.Axis, Rotation.Degrees);
            var z = Rotate(AxisZ, Rotation.Axis, Rotation.Degrees);
            return new[,] { { x.X, x.Y, x.Z, 0 }, { y.X, y.Y, y.Z, 0 }, { z.X, z.Y, z.Z, 0 }, { 0, 0, 0, 1 } };
        }

        public override TransformFunction? Towards(TransformFunction end, double progress) =>
            end is RotateFunction to ? new RotateFunction(InterpolateRotation(Rotation, to.Rotation, progress)) : null;

        public override TransformFunction Mirror() => new RotateFunction(Rotation.Mirror());
    }

    private sealed record SkewFunction(double XDegrees, double YDegrees) : TransformFunction
    {
        public override TransformFunction Identity => new SkewFunction(0, 0);

        public override double[,] ToMatrix() => new[,]
        {
            { 1, Math.Tan(YDegrees * Math.PI / 180), 0, 0 },
            { Math.Tan(XDegrees * Math.PI / 180), 1, 0, 0 },
            { 0, 0, 1, 0 },
            { 0, 0, 0, 1 },
        };

        public override TransformFunction? Towards(TransformFunction end, double progress) => end is SkewFunction to
            ? new SkewFunction(Between(XDegrees, to.XDegrees, progress), Between(YDegrees, to.YDegrees, progress))
            : null;

        public override TransformFunction Mirror() => new SkewFunction(-XDegrees, -YDegrees);
    }

    /// <summary>
    /// The perspective() function, which is about the element itself. The parameter is 1 divided by the distance to the
    /// viewer, or 0 for none.
    /// </summary>
    private sealed record PerspectiveFunction(double Closeness) : TransformFunction
    {
        public override TransformFunction Identity => new PerspectiveFunction(0);

        public override double[,] ToMatrix() => new[,] { { 1, 0, 0, 0 }, { 0, 1, 0, 0 }, { 0, 0, 1, -Closeness }, { 0, 0, 0, 1 } };

        public override TransformFunction? Towards(TransformFunction end, double progress) =>
            end is PerspectiveFunction to ? new PerspectiveFunction(Between(Closeness, to.Closeness, progress)) : null;

        public override TransformFunction Mirror() => this;
    }

    /// <summary>
    /// matrix() and matrix3d(): 16 numbers, row by row.
    /// </summary>
    private sealed record MatrixFunction(ValueList<double> Numbers) : TransformFunction
    {
        public override TransformFunction Identity => new MatrixFunction(new ValueList<double>(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1));

        public override bool LeavesPlane => Numbers[2] != 0 || Numbers[6] != 0 || Numbers[14] != 0;

        public override double[,] ToMatrix()
        {
            var matrix = new double[4, 4];

            for (var index = 0; index < Numbers.Count; index++)
            {
                matrix[index / 4, index % 4] = Numbers[index];
            }

            return matrix;
        }

        public override TransformFunction? Towards(TransformFunction end, double progress) => null;

        // The numbers that turn x into something else or the other way around change their sign.
        public override TransformFunction Mirror() => new MatrixFunction(
            new ValueList<double>([.. Numbers.Select(static (number, index) => index / 4 == 0 != (index % 4 == 0) ? -number : number)]));
    }

    private static double Between(double start, double end, double progress) => start + ((end - start) * progress);

    private static double[,] Multiply(double[,] first, double[,] second)
    {
        var product = new double[4, 4];

        for (var row = 0; row < 4; row++)
        {
            for (var column = 0; column < 4; column++)
            {
                for (var index = 0; index < 4; index++)
                {
                    product[row, column] += first[row, index] * second[index, column];
                }
            }
        }

        return product;
    }

    /// <summary>
    /// Parses the value of transform-*: none, or CSS transform functions in brackets, with or without `_` between them.
    /// </summary>
    private static bool TryParseTransformFunctions(string value, [NotNullWhen(true)] out ValueList<TransformFunction>? functions)
    {
        functions = null;
        var isArbitrary = TryUnwrapArbitrary(value, out var content);

        if ((isArbitrary ? content : value) == "none")
        {
            functions = new ValueList<TransformFunction>();
            return true;
        }

        if (!isArbitrary)
        {
            return false;
        }

        var parsed = new List<TransformFunction>();

        for (var rest = content.Trim('_'); rest.Length > 0;)
        {
            var open = rest.IndexOf('(');
            var close = rest.IndexOf(')');

            if (open < 0 || close < open ||
                ParseTransformFunction(rest[..open], rest[(open + 1)..close].Split(',').Select(static argument => argument.Trim('_')).ToArray()) is not { } function)
            {
                return false;
            }

            parsed.Add(function);
            rest = rest[(close + 1)..].TrimStart('_');
        }

        functions = new ValueList<TransformFunction>([.. parsed]);
        return parsed.Count > 0;
    }

    // CSS does not care about the case of a function name: translateX is the same as translatex.
    private static TransformFunction? ParseTransformFunction(string name, string[] arguments)
    {
        switch (name.ToLowerInvariant(), arguments)
        {
            case ("translate" or "translatex", [var first]) when TryParseCssLength(first, out var x):
                return new TranslateFunction(x, default, 0);

            case ("translate", [var first, var second]) when TryParseCssLength(first, out var x) && TryParseCssLength(second, out var y):
                return new TranslateFunction(x, y, 0);

            case ("translatey", [var first]) when TryParseCssLength(first, out var y):
                return new TranslateFunction(default, y, 0);

            // There is no depth to take a percentage of.
            case ("translatez", [var first]) when TryParseArbitraryDouble($"[{first}]", out var z):
                return new TranslateFunction(default, default, z);

            case ("translate3d", [var first, var second, var third])
                when TryParseCssLength(first, out var x) && TryParseCssLength(second, out var y) && TryParseArbitraryDouble($"[{third}]", out var z):
                return new TranslateFunction(x, y, z);

            case ("scale", [var first]) when TryParseScaleFactor(first, out var both):
                return new ScaleFunction(both, both, 1);

            case ("scale", [var first, var second]) when TryParseScaleFactor(first, out var x) && TryParseScaleFactor(second, out var y):
                return new ScaleFunction(x, y, 1);

            case ("scalex", [var first]) when TryParseScaleFactor(first, out var x):
                return new ScaleFunction(x, 1, 1);

            case ("scaley", [var first]) when TryParseScaleFactor(first, out var y):
                return new ScaleFunction(1, y, 1);

            case ("scalez", [var first]) when TryParseScaleFactor(first, out var z):
                return new ScaleFunction(1, 1, z);

            case ("scale3d", [var first, var second, var third])
                when TryParseScaleFactor(first, out var x) && TryParseScaleFactor(second, out var y) && TryParseScaleFactor(third, out var z):
                return new ScaleFunction(x, y, z);

            case ("rotate" or "rotatez", [var first]) when TryParseFunctionAngle(first, out var degrees):
                return new RotateFunction(new AxisRotation(AxisZ, degrees));

            case ("rotatex", [var first]) when TryParseFunctionAngle(first, out var degrees):
                return new RotateFunction(new AxisRotation(AxisX, degrees));

            case ("rotatey", [var first]) when TryParseFunctionAngle(first, out var degrees):
                return new RotateFunction(new AxisRotation(AxisY, degrees));

            case ("rotate3d", [var first, var second, var third, var angle])
                when TryParseSignedNumber(first, out var x) && TryParseSignedNumber(second, out var y) &&
                     TryParseSignedNumber(third, out var z) && TryParseFunctionAngle(angle, out var degrees):
                return new RotateFunction(AxisRotation.Around(new Vector3D(x, y, z), degrees));

            case ("skew" or "skewx", [var first]) when TryParseFunctionAngle(first, out var x):
                return new SkewFunction(x, 0);

            case ("skew", [var first, var second]) when TryParseFunctionAngle(first, out var x) && TryParseFunctionAngle(second, out var y):
                return new SkewFunction(x, y);

            case ("skewy", [var first]) when TryParseFunctionAngle(first, out var y):
                return new SkewFunction(0, y);

            case ("perspective", ["none"]):
                return new PerspectiveFunction(0);

            case ("perspective", [var first]) when TryParseArbitraryDouble($"[{first}]", out var distance) && distance >= 0:
                return new PerspectiveFunction(1 / Math.Max(distance, SmallestPerspective));

            case ("matrix", { Length: 6 }) when ParseNumbers(arguments) is [var a, var b, var c, var d, var x, var y]:
                return new MatrixFunction(new ValueList<double>(a, b, 0, 0, c, d, 0, 0, 0, 0, 1, 0, x, y, 0, 1));

            case ("matrix3d", { Length: 16 }) when ParseNumbers(arguments) is { } numbers:
                return new MatrixFunction(new ValueList<double>(numbers));

            default:
                return null;
        }
    }

    private static double[]? ParseNumbers(string[] texts)
    {
        var numbers = new double[texts.Length];

        for (var index = 0; index < texts.Length; index++)
        {
            if (texts[index].Length == 0 || !TryParseSignedNumber(texts[index], out numbers[index]))
            {
                return null;
            }
        }

        return numbers;
    }

    // Unlike other CSS angles, the ones of these functions can be 0 without a unit.
    private static bool TryParseFunctionAngle(string text, out double degrees)
    {
        degrees = 0;
        return text == "0" || TryParseCssAngle(text, out degrees);
    }

    /// <summary>
    /// Mixes two lists of functions one by one, as CSS does. The shorter list is filled up with functions that change
    /// nothing. Fails when two functions in the same place are not of the same kind.
    /// </summary>
    private static bool TryInterpolateFunctions(
        IReadOnlyList<TransformFunction> from,
        IReadOnlyList<TransformFunction> to,
        double progress,
        [NotNullWhen(true)] out ValueList<TransformFunction>? functions)
    {
        functions = null;
        var mixed = new TransformFunction[Math.Max(from.Count, to.Count)];

        for (var index = 0; index < mixed.Length; index++)
        {
            var start = index < from.Count ? from[index] : to[index].Identity;
            var end = index < to.Count ? to[index] : from[index].Identity;

            if (start.Towards(end, progress) is not { } function)
            {
                return false;
            }

            mixed[index] = function;
        }

        functions = new ValueList<TransformFunction>(mixed);
        return true;
    }
}
