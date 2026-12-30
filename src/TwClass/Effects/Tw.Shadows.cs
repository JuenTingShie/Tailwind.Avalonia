using System.Globalization;
using Avalonia;
using Avalonia.Media;
using TwClass.Colors;
using TwClass.Effects;
using TwClass.Theme;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TwClass;

public partial class Tw
{
    private const string CurrentColorName = "current";

    private const string InheritColorName = "inherit";

    /// <summary>
    /// What shadow-*, inset-shadow-*, ring-* and inset-ring-* ask for. Tailwind keeps each of the four in its own
    /// variables and combines them into one box-shadow, and so does <see cref="Compose"/>.
    /// </summary>
    private sealed class ShadowState
    {
        public ShadowLayers Shadow { get; } = new();

        public ShadowLayers InsetShadow { get; } = new();

        public RingLayer Ring { get; } = new(ThemeNamespace.DefaultRingColor);

        public RingLayer InsetRing { get; } = new(null);

        /// <summary>
        /// Looks up the colors of the parent.
        /// </summary>
        public void ResolveInherit(Surroundings surroundings)
        {
            Shadow.ResolveInherit(surroundings, static colors => colors.Shadow, BoxShadowName);
            InsetShadow.ResolveInherit(surroundings, static colors => colors.InsetShadow, BoxShadowName);
            Ring.ResolveInherit(surroundings, static colors => colors.Ring);
            InsetRing.ResolveInherit(surroundings, static colors => colors.InsetRing);
        }

        /// <summary>
        /// Whether a class sets a size. A color on its own draws nothing.
        /// </summary>
        public bool HasValue =>
            Shadow.Size is not null || InsetShadow.Size is not null || Ring.Width is not null || InsetRing.Width is not null;

        public bool UsesCurrentColor =>
            Shadow.UsesCurrentColor ||
            InsetShadow.UsesCurrentColor ||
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
    /// A color class: a fixed color, the text color of the element (currentColor) with an opacity, or the color that the
    /// parent has. The last one is replaced by one of the others before it is used.
    /// </summary>
    private readonly record struct ColorUtility(Color Fixed, bool IsCurrent, double Opacity, bool IsInherit = false)
    {
        public static ColorUtility Current { get; } = new(default, true, 1);

        public static ColorUtility Inherit { get; } = new(default, false, 1, true);

        public ColorUtility WithOpacity(double opacity) => IsCurrent
            ? this with { Opacity = Opacity * opacity }
            : this with { Fixed = MultiplyOpacity(Fixed, opacity) };

        /// <summary>
        /// The same color with this opacity, whatever it had before.
        /// </summary>
        public ColorUtility ReplaceOpacity(double opacity) => IsCurrent
            ? this with { Opacity = opacity }
            : this with { Fixed = ApplyOpacity(Fixed, opacity) };

        public Color Resolve(Color currentColor) => IsCurrent ? MultiplyOpacity(currentColor, Opacity) : Fixed;
    }

    /// <summary>
    /// One shadow of a list with the color that it has unless a color class replaces that. None does for a fixed one, which
    /// comes from a variable as a whole.
    /// </summary>
    private readonly record struct ShadowLayer(BoxShadow Shadow, ColorUtility Color, bool IsFixed = false);

    /// <summary>
    /// shadow-*, inset-shadow-*, text-shadow-* or drop-shadow-*.
    /// </summary>
    private sealed class ShadowLayers
    {
        /// <summary>
        /// The shadows from back to front, or null without a class for the size.
        /// </summary>
        public IReadOnlyList<ShadowLayer>? Size { get; set; }

        /// <summary>
        /// The opacity after the slash in shadow-lg/50, which a color class is multiplied with.
        /// </summary>
        public double ColorOpacity { get; set; } = 1;

        /// <summary>
        /// Null keeps the colors that the shadows have themselves.
        /// </summary>
        public ColorUtility? Color { get; set; }

        public bool UsesCurrentColor =>
            Size?.Any(layer => ((layer.IsFixed ? null : Color) ?? layer.Color).IsCurrent) == true;

        /// <summary>
        /// The color for shadow-inherit on a child. As in Tailwind it includes the opacity after the slash.
        /// </summary>
        public ColorUtility? InheritableColor => Color?.WithOpacity(ColorOpacity);

        /// <summary>
        /// Looks up shadow-inherit. Without a color on the parent, the shadow keeps the color of the theme.
        /// </summary>
        public void ResolveInherit(Surroundings surroundings, ClassColorPicker pick, string propertyName)
        {
            if (Color is { IsInherit: true })
            {
                Color = surroundings.InheritedClassColor(pick, propertyName);
                ColorOpacity = 1;
            }
        }

        public IEnumerable<BoxShadow> Resolve(Color currentColor) => (Size ?? []).Select(layer => layer.Shadow with
        {
            Color = Color is { } color && !layer.IsFixed
                ? MultiplyOpacity(color.Resolve(currentColor), ColorOpacity)
                : layer.Color.Resolve(currentColor),
        });
    }

    /// <summary>
    /// ring-* or inset-ring-*, which is a shadow with only a spread.
    /// </summary>
    /// <param name="defaultColor">The theme variable with the color of a ring without a color class.</param>
    private sealed class RingLayer(string? defaultColor)
    {
        public double? Width { get; set; }

        /// <summary>
        /// The color of a class, or null without one.
        /// </summary>
        public ColorUtility? OwnColor { get; set; }

        public ColorUtility Color => OwnColor ?? FindDefaultColor();

        /// <summary>
        /// Whether the ring needs the color of the theme, and that is wrong. As in CSS, the whole box-shadow is then.
        /// </summary>
        public bool HasWrongDefault => defaultColor is not null && Width is not null && OwnColor is null && ThemeVariables.Current.IsWrong(defaultColor);

        public void ResolveInherit(Surroundings surroundings, ClassColorPicker pick)
        {
            if (OwnColor is { IsInherit: true })
            {
                OwnColor = surroundings.InheritedClassColor(pick, BoxShadowName);
            }
        }

        private ColorUtility FindDefaultColor() =>
            defaultColor is not null && ThemeVariables.Current.IsChanged(defaultColor) && ThemeVariables.Current.TryGetValue(defaultColor, out var value, out _) &&
            TailwindCssColorParser.TryParse(value.Text, out var color)
                ? new ColorUtility(color, false, 1)
                : ColorUtility.Current;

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

        return TryApplyShadowLayers(token, "shadow-", BoxShadowScale.TryGetShadows, ShadowKind.Box, state.Shadow) ||
            TryApplyShadowLayers(token, "inset-shadow-", BoxShadowScale.TryGetInsetShadows, ShadowKind.InsetBox, state.InsetShadow) ||
            TryApplyRing(token, "ring", state.Ring) ||
            TryApplyRing(token, "inset-ring", state.InsetRing);
    }

    private delegate bool ShadowScaleLookup(string token, out BoxShadows shadows);

    private enum ShadowKind
    {
        /// <summary>
        /// box-shadow, which can have a spread and be inside the box.
        /// </summary>
        Box,

        /// <summary>
        /// A box-shadow that Tailwind puts inside the box.
        /// </summary>
        InsetBox,

        /// <summary>
        /// text-shadow or drop-shadow().
        /// </summary>
        Effect,
    }

    private static bool TryApplyShadowLayers(
        string token,
        string prefix,
        ShadowScaleLookup scale,
        ShadowKind kind,
        ShadowLayers layers)
    {
        if (!token.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var value = token[prefix.Length..];

        if (TryGetLayers(value, out var size))
        {
            layers.Size = size;
            return true;
        }

        // A slash inside the brackets belongs to a color.
        if (value.IndexOf('/', value.StartsWith('[') ? Math.Max(0, value.IndexOf(']')) : 0) is > 0 and var slash &&
            TryGetLayers(value[..slash], out size) &&
            size.Count > 0 &&
            TryParseOpacity(value[(slash + 1)..], out var opacity))
        {
            layers.Size = size.Select(layer => layer.IsFixed ? layer : layer with { Color = layer.Color.ReplaceOpacity(opacity) }).ToArray();
            layers.ColorOpacity = opacity;
            return true;
        }

        if (!TryParseColorUtility(value, out var color))
        {
            return false;
        }

        layers.Color = color;
        return true;

        bool TryGetLayers(string name, out IReadOnlyList<ShadowLayer> found)
        {
            if (scale(name, out var shadows))
            {
                var sized = new List<ShadowLayer>();

                foreach (var shadow in shadows)
                {
                    sized.Add(new ShadowLayer(shadow, new ColorUtility(shadow.Color, false, 1)));
                }

                found = sized;
                return true;
            }

            ValueList<ShadowLayer>? list;
            var isVariable = name.EndsWith(FixedShadow, StringComparison.Ordinal);
            var end = isVariable ? name.Length - FixedShadow.Length : name.IndexOf(ThemeShadow, StringComparison.Ordinal);
            var isTheme = !isVariable && end >= 0;
            var fixedLayers = isTheme ? name[(end + ThemeShadow.Length)..] : string.Empty;
            list = null;

            // With an opacity after it, only the part before the slash is a list.
            var isList = fixedLayers.All(static character => character is '0' or '1') && TryParseList<ShadowLayer>(
                end < 0 ? name : name[..end],
                (string text, out ShadowLayer layer) => TryParseCssShadow(text, isTheme && kind == ShadowKind.InsetBox ? ShadowKind.Box : kind, out layer),
                out list);
            var parsed = isList ? list!.ToArray() : [];

            for (var i = 0; i < parsed.Length; i++)
            {
                parsed[i] = parsed[i] with { IsFixed = isVariable || (i < fixedLayers.Length && fixedLayers[i] == '1') };

                // Tailwind writes inset before the variable, which is only for the first shadow of the list.
                if (isVariable && i > 0 && kind == ShadowKind.InsetBox)
                {
                    parsed[i] = parsed[i] with { Shadow = parsed[i].Shadow with { IsInset = false } };
                }
            }

            // The first shadow of a CSS list is in front.
            Array.Reverse(parsed);
            found = parsed;
            return isList;
        }
    }

    /// <summary>
    /// Parses a CSS shadow: two to four lengths in a row, and before or after them a color and inset.
    /// </summary>
    private static bool TryParseCssShadow(string text, ShadowKind kind, out ShadowLayer layer)
    {
        layer = default;
        var words = SplitOutsideParentheses(text, '_');
        words.RemoveAll(static word => word.Length == 0);
        var inset = kind == ShadowKind.Box ? words.FindIndex(static word => word.Equals("inset", StringComparison.OrdinalIgnoreCase)) : -1;
        var isInset = inset >= 0;

        if (isInset)
        {
            if (inset > 0 && inset < words.Count - 1 && IsLength(words[inset - 1]) && IsLength(words[inset + 1]))
            {
                return false;
            }

            // Only one of them, so that a second one is left over and not valid.
            words.RemoveAt(inset);
        }

        var color = ColorUtility.Current;

        if (words.Count > 0 && !TryTakeColor(0))
        {
            TryTakeColor(words.Count - 1);
        }

        var lengths = new List<double>();

        foreach (var word in words)
        {
            if (!TryParseArbitraryDouble($"[{word}]", out var length))
            {
                return false;
            }

            lengths.Add(length);
        }

        if (lengths.Count < 2 || lengths.Count > (kind == ShadowKind.Effect ? 3 : 4) || lengths.ElementAtOrDefault(2) < 0)
        {
            return false;
        }

        var blur = lengths.ElementAtOrDefault(2);
        layer = new ShadowLayer(
            new BoxShadow
            {
                OffsetX = lengths[0],
                OffsetY = lengths[1],
                Blur = kind == ShadowKind.Effect ? blur : BoxShadowScale.ToAvaloniaBlur(blur),
                Spread = lengths.ElementAtOrDefault(3),
                IsInset = isInset || kind == ShadowKind.InsetBox,
            },
            color);
        return true;

        static bool IsLength(string word) => TryParseArbitraryDouble($"[{word}]", out _);

        bool TryTakeColor(int index)
        {
            var word = words[index];

            if (TryParseArbitraryColor($"[{word}]", out var parsed))
            {
                color = new ColorUtility(parsed, false, 1);
            }
            else if (!word.Equals("currentcolor", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            words.RemoveAt(index);
            return true;
        }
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

        ring.OwnColor = color;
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

        if (value == InheritColorName)
        {
            color = ColorUtility.Inherit;
            return true;
        }

        // A '(' outside brackets is a variable that could not be replaced, such as (--name,red).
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

        return SolidColorOf(brush);
    }

    private static Color SolidColorOf(IBrush? brush) =>
        brush is ISolidColorBrush solid ? MultiplyOpacity(solid.Color, solid.Opacity) : AvaloniaColors.Black;
}
