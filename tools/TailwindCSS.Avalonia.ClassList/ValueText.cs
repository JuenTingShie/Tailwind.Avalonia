using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Transformation;

namespace TailwindCSS.Avalonia.ClassList;

/// <summary>
/// Writes a property value the way it reads best next to a class name.
/// </summary>
internal static partial class ValueText
{
    public static string Format(object? value)
    {
        var text = value switch
        {
            null => "null",
            double.NaN => "Auto",
            Thickness { IsUniform: true } thickness => Number(thickness.Left),
            CornerRadius { IsUniform: true } radius => Number(radius.TopLeft),
            ISolidColorBrush brush => ToHex(brush.Color),
            // A mask of one gradient, which is drawn on the box of the element.
            DrawingBrush { Drawing: GeometryDrawing { Brush: { } inner } } => Format(inner),
            ILinearGradientBrush linear => $"linear({Number(GetAngle(linear))}deg, {FormatStops(linear.GradientStops)})",
            IConicGradientBrush conic => $"conic({Number(conic.Angle)}deg, {FormatStops(conic.GradientStops)})",
            IRadialGradientBrush radial => $"radial({FormatStops(radial.GradientStops)})",
            BlurEffect blur => $"blur({Number(blur.Radius)})",
            DropShadowEffect shadow => $"drop-shadow({Number(shadow.OffsetX)} {Number(shadow.OffsetY)} {Number(shadow.BlurRadius)} {ToHex(new Color((byte)Math.Round(shadow.Color.A * shadow.Opacity), shadow.Color.R, shadow.Color.G, shadow.Color.B))})",
            TextDecoration decoration => FormatDecoration(decoration),
            TransformOperations { Operations.Count: 0 } => "none",
            TransformOperations operations => string.Join(" ", operations.Operations.Select(FormatOperation)),
            TransitionBase transition => $"{transition.Property?.Name} {Number(transition.Duration.TotalMilliseconds)}ms",
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            string plain => plain,
            IEnumerable items when value.ToString() == value.GetType().ToString() => string.Join(", ", items.Cast<object?>().Select(Format)),
            // An object without a text of its own, such as a brush that combines two masks.
            _ when value.ToString() == value.GetType().ToString() => value.GetType().Name,
            _ => value.ToString() ?? string.Empty,
        };

        return LongFraction().Replace(text, static match => Number(double.Parse(match.Value, CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// The color as CSS writes it: #rrggbb, with the alpha at the end when the color is not opaque.
    /// </summary>
    public static string ToHex(Color color) =>
        color.A == byte.MaxValue
            ? $"#{color.R:x2}{color.G:x2}{color.B:x2}"
            : $"#{color.R:x2}{color.G:x2}{color.B:x2}{color.A:x2}";

    /// <summary>
    /// The direction as CSS counts it: 0 is up, 90 is right.
    /// </summary>
    private static double GetAngle(ILinearGradientBrush brush)
    {
        var direction = brush.EndPoint.Point - brush.StartPoint.Point;
        var degrees = Math.Atan2(direction.X, -direction.Y) * 180 / Math.PI;

        return Math.Round(degrees < 0 ? degrees + 360 : degrees, 2) % 360;
    }

    /// <summary>
    /// The colors in order, with a position only where the stops are not evenly spread.
    /// </summary>
    private static string FormatStops(IReadOnlyList<IGradientStop> stops)
    {
        var isEven = stops.Index().All(entry => Math.Abs((entry.Item.Offset * (stops.Count - 1)) - entry.Index) < 0.001);

        return string.Join(" → ", stops.Select(stop => isEven ? ToHex(stop.Color) : $"{ToHex(stop.Color)} {Number(stop.Offset * 100)}%"));
    }

    private static string FormatDecoration(TextDecoration decoration)
    {
        // underline-offset-* starts at the baseline. The class names the top of the line, Avalonia gets the middle.
        var isFromBaseline = decoration.Location == TextDecorationLocation.Baseline;
        var hasOwnThickness = decoration.StrokeThicknessUnit == TextDecorationUnit.Pixel;
        var thickness = hasOwnThickness
            ? decoration.StrokeThickness
            : decoration.StrokeThickness * TextElement.FontSizeProperty.GetDefaultValue(typeof(TextBlock));
        var offset = isFromBaseline ? decoration.StrokeOffset - (thickness / 2) : decoration.StrokeOffset;

        string?[] parts =
        [
            (isFromBaseline ? TextDecorationLocation.Underline : decoration.Location).ToString(),
            decoration.Stroke is { } stroke ? Format(stroke) : null,
            decoration.StrokeDashArray is { Count: > 0 } dashes ? $"dashes {string.Join(" ", dashes)}" : null,
            hasOwnThickness ? $"thickness {Number(thickness)}" : null,
            decoration.IsSet(TextDecoration.StrokeOffsetProperty) ? $"offset {Number(offset)}{(isFromBaseline ? " from the baseline" : null)}" : null,
        ];

        return string.Join(" ", parts.OfType<string>());
    }

    private static string FormatOperation(TransformOperation operation) => operation.Type switch
    {
        TransformOperation.OperationType.Translate =>
            $"translate({Number(operation.Data.Translate.X)}, {Number(operation.Data.Translate.Y)})",
        TransformOperation.OperationType.Rotate => $"rotate({Number(operation.Data.Rotate.Angle * 180 / Math.PI)}deg)",
        TransformOperation.OperationType.Scale => $"scale({Number(operation.Data.Scale.X)}, {Number(operation.Data.Scale.Y)})",
        TransformOperation.OperationType.Skew => $"skew({Number(operation.Data.Skew.X * 180 / Math.PI)}deg, {Number(operation.Data.Skew.Y * 180 / Math.PI)}deg)",
        TransformOperation.OperationType.Matrix => FormatMatrix(operation.Matrix),
        _ => operation.Type.ToString(),
    };

    private static string FormatMatrix(Matrix matrix)
    {
        double[] values = [matrix.M11, matrix.M12, matrix.M21, matrix.M22, matrix.M31, matrix.M32];

        return $"matrix({string.Join(", ", values.Select(Number))})";
    }

    private static string Number(double value) => Math.Round(value, 2).ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\d+\.\d{3,}")]
    private static partial Regex LongFraction();
}
