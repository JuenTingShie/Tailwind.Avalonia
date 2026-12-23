using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Tailwind.Avalonia.Effects;
using AvaloniaColors = Avalonia.Media.Colors;

namespace Tailwind.Avalonia;

public partial class Tw
{
    private const string CurrentColorName = "current";

    /// <summary>
    /// What shadow-*, inset-shadow-*, ring-* and inset-ring-* ask for. Tailwind keeps each of the four in its own
    /// variables and combines them into one box-shadow, and so does <see cref="Compose"/>.
    /// </summary>
    private sealed class ShadowState
    {
        public ShadowLayers Shadow { get; } = new();

        public ShadowLayers InsetShadow { get; } = new();

        public RingLayer Ring { get; } = new();

        public RingLayer InsetRing { get; } = new();

        /// <summary>
        /// Whether a class sets a size. A color on its own draws nothing.
        /// </summary>
        public bool HasValue =>
            Shadow.Size is not null || InsetShadow.Size is not null || Ring.Width is not null || InsetRing.Width is not null;

        public bool UsesCurrentColor =>
            Shadow is { Size: not null, Color.IsCurrent: true } ||
            InsetShadow is { Size: not null, Color.IsCurrent: true } ||
            Ring is { Width: not null, Color.IsCurrent: true } ||
            InsetRing is { Width: not null, Color.IsCurrent: true };

        /// <summary>
        /// Puts the layers in the order that CSS shows them: inset shadow in front, then inset ring, ring and shadow.
        /// Avalonia paints a list of shadows from first to last, so the front one comes last. It also starts inset shadows
        /// at the middle of a border that is as wide on every side, where CSS starts them at the inner edge.
        /// </summary>
        public BoxShadows Compose(Color currentColor, Thickness border)
        {
            BoxShadow[] layers =
            [
                .. Shadow.Resolve(currentColor),
                .. Ring.Resolve(currentColor, isInset: false),
                .. InsetRing.Resolve(currentColor, isInset: true),
                .. InsetShadow.Resolve(currentColor),
            ];

            for (var i = 0; border.IsUniform && i < layers.Length; i++)
            {
                if (layers[i].IsInset)
                {
                    layers[i].Spread += border.Left / 2;
                }
            }

            return layers.Length == 0 ? default : new BoxShadows(layers[0], layers[1..]);
        }
    }

    /// <summary>
    /// A color class: a fixed color, or the text color of the element (currentColor) with an opacity.
    /// </summary>
    private readonly record struct ColorUtility(Color Fixed, bool IsCurrent, double Opacity)
    {
        public static ColorUtility Current { get; } = new(default, true, 1);

        public Color Resolve(Color currentColor) => IsCurrent ? MultiplyOpacity(currentColor, Opacity) : Fixed;
    }

    /// <summary>
    /// shadow-* or inset-shadow-*.
    /// </summary>
    private sealed class ShadowLayers
    {
        public BoxShadows? Size { get; set; }

        /// <summary>
        /// The opacity after the slash in shadow-lg/50, which a color class is multiplied with.
        /// </summary>
        public double ColorOpacity { get; set; } = 1;

        /// <summary>
        /// Null keeps the translucent black of the theme.
        /// </summary>
        public ColorUtility? Color { get; set; }

        public IEnumerable<BoxShadow> Resolve(Color currentColor)
        {
            if (Size is not { } size)
            {
                yield break;
            }

            foreach (var layer in size)
            {
                yield return Color is { } color
                    ? layer with { Color = MultiplyOpacity(color.Resolve(currentColor), ColorOpacity) }
                    : layer;
            }
        }
    }

    /// <summary>
    /// ring-* or inset-ring-*, which is a shadow with only a spread.
    /// </summary>
    private sealed class RingLayer
    {
        public double? Width { get; set; }

        public ColorUtility Color { get; set; } = ColorUtility.Current;

        public IEnumerable<BoxShadow> Resolve(Color currentColor, bool isInset)
        {
            if (Width is > 0 and var width)
            {
                yield return new BoxShadow { Spread = width, Color = Color.Resolve(currentColor), IsInset = isInset };
            }
        }
    }

    private static bool TryApplyShadowToken(string token, ShadowState state)
    {
        if (token.Contains(':'))
        {
            return false;
        }

        return TryApplyShadowLayers(token, "shadow-", BoxShadowScale.TryGetShadows, state.Shadow) ||
            TryApplyShadowLayers(token, "inset-shadow-", BoxShadowScale.TryGetInsetShadows, state.InsetShadow) ||
            TryApplyRing(token, "ring", state.Ring) ||
            TryApplyRing(token, "inset-ring", state.InsetRing);
    }

    private delegate bool ShadowScaleLookup(string token, out BoxShadows shadows);

    private static bool TryApplyShadowLayers(string token, string prefix, ShadowScaleLookup scale, ShadowLayers layers)
    {
        if (!token.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var value = token[prefix.Length..];

        if (scale(value, out var size))
        {
            layers.Size = size;
            return true;
        }

        if (value.IndexOf('/') is > 0 and var slash &&
            scale(value[..slash], out size) &&
            size.Count > 0 &&
            TryParseOpacity(value[(slash + 1)..], out var opacity))
        {
            var recolored = new List<BoxShadow>();

            foreach (var layer in size)
            {
                recolored.Add(layer with { Color = ApplyOpacity(layer.Color, opacity) });
            }

            layers.Size = new BoxShadows(recolored[0], recolored.Skip(1).ToArray());
            layers.ColorOpacity = opacity;
            return true;
        }

        if (!TryParseColorUtility(value, out var color))
        {
            return false;
        }

        layers.Color = color;
        return true;
    }

    private static bool TryApplyRing(string token, string name, RingLayer ring)
    {
        if (token == name)
        {
            ring.Width = 1;
            return true;
        }

        if (!token.StartsWith(name + "-", StringComparison.Ordinal))
        {
            return false;
        }

        var value = token[(name.Length + 1)..];

        // ring-<number> is that many pixels (ring-3, ring-6, ...).
        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            ring.Width = number;
            return true;
        }

        if (TryParseArbitraryDouble(value, out var pixels))
        {
            if (pixels < 0)
            {
                return false;
            }

            ring.Width = pixels;
            return true;
        }

        if (!TryParseColorUtility(value, out var color))
        {
            return false;
        }

        ring.Color = color;
        return true;
    }

    private static bool TryParseColorUtility(string value, out ColorUtility color)
    {
        color = ColorUtility.Current;

        if (value == CurrentColorName)
        {
            return true;
        }

        if (value.StartsWith(CurrentColorName + "/", StringComparison.Ordinal))
        {
            var isValid = TryParseOpacity(value[(CurrentColorName.Length + 1)..], out var opacity);
            color = color with { Opacity = opacity };
            return isValid;
        }

        // A '(' outside brackets is the custom property shorthand, which is not supported.
        if ((value.Contains('(') && !value.StartsWith('[')) || !TryResolveUtilityColor(value, out var fixedColor))
        {
            return false;
        }

        color = new ColorUtility(fixedColor, false, 1);
        return true;
    }

    private static Color MultiplyOpacity(Color color, double opacity) => ApplyOpacity(color, color.A / 255d * opacity);

    // currentColor: the text color set in the same class list, otherwise the element's inherited Foreground.
    private static Color ResolveCurrentColor(AvaloniaObject element, IBrush? classForeground)
    {
        // The base value, because the current one can be halfway through a transition.
        var property = global::Avalonia.Controls.Documents.TextElement.ForegroundProperty;
        var brush = classForeground ?? (element.GetBaseValue(property) is { HasValue: true } own ? own.Value : element.GetValue(property));

        return brush is ISolidColorBrush solid ? MultiplyOpacity(solid.Color, solid.Opacity) : AvaloniaColors.Black;
    }
}
