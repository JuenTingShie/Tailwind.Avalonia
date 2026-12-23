using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Tailwind.Avalonia.Spacing;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Key that <see cref="FindKeywordProperty"/> resolves to Avalonia's attached Flex.AlignSelf property.
    /// </summary>
    private const string FlexAlignSelf = "Flex.AlignSelf";

    /// <summary>
    /// Tailwind's order value for order-first; order-last is the same distance on the other side.
    /// </summary>
    private const int OrderFirst = -9999;

    /// <summary>
    /// The --container-* theme sizes that basis-3xs to basis-7xl refer to, in pixels.
    /// </summary>
    private static readonly Dictionary<string, double> ContainerScale = new(StringComparer.Ordinal)
    {
        ["3xs"] = 256,
        ["2xs"] = 288,
        ["xs"] = 320,
        ["sm"] = 384,
        ["md"] = 448,
        ["lg"] = 512,
        ["xl"] = 576,
        ["2xl"] = 672,
        ["3xl"] = 768,
        ["4xl"] = 896,
        ["5xl"] = 1024,
        ["6xl"] = 1152,
        ["7xl"] = 1280,
    };

    private readonly record struct FlexShorthand(double Grow, double Shrink, FlexBasis Basis);

    // flex-*, grow, shrink, basis-* and order-* describe a child of a FlexPanel through the attached Flex properties.
    // Tailwind emits the flex shorthand before the longhands, so grow / shrink / basis-* win over flex-* in any class
    // order. Both are collected first and merged once every token has been read.
    private sealed class FlexItemState
    {
        public FlexShorthand? Shorthand { get; set; }

        public double? Grow { get; set; }

        public double? Shrink { get; set; }

        public FlexBasis? Basis { get; set; }

        public int? Order { get; set; }

        private FlexItemState? Earlier { get; set; }

        private double? EffectiveGrow => Grow ?? Shorthand?.Grow ?? Earlier?.EffectiveGrow;

        private double? EffectiveShrink => Shrink ?? Shorthand?.Shrink ?? Earlier?.EffectiveShrink;

        private FlexBasis? EffectiveBasis => Basis ?? Shorthand?.Basis ?? Earlier?.EffectiveBasis;

        /// <summary>
        /// Starts a new variant layer. Its shorthand also replaces the longhands set so far.
        /// </summary>
        public void BeginLayer()
        {
            Earlier = new FlexItemState { Shorthand = Shorthand, Grow = Grow, Shrink = Shrink, Basis = Basis, Earlier = Earlier };
            Shorthand = null;
            Grow = Shrink = null;
            Basis = null;
        }

        public void AddValues(Dictionary<string, object> values)
        {
            Add("Flex.Grow", EffectiveGrow);
            Add("Flex.Shrink", EffectiveShrink);
            Add("Flex.Basis", EffectiveBasis);
            Add("Flex.Order", Order);

            void Add(string propertyName, object? value)
            {
                if (value is not null)
                {
                    values[propertyName] = value;
                }
            }
        }
    }

    private static bool TryApplyFlexItemToken(string token, FlexItemState state)
    {
        if (token is "grow" or "shrink")
        {
            if (token == "grow") { state.Grow = 1; } else { state.Shrink = 1; }
            return true;
        }

        if (token.StartsWith("grow-", StringComparison.Ordinal))
        {
            if (!TryParseFlexFactor(token["grow-".Length..], out var grow)) { return false; }
            state.Grow = grow;
            return true;
        }

        if (token.StartsWith("shrink-", StringComparison.Ordinal))
        {
            if (!TryParseFlexFactor(token["shrink-".Length..], out var shrink)) { return false; }
            state.Shrink = shrink;
            return true;
        }

        if (token.StartsWith("basis-", StringComparison.Ordinal))
        {
            if (!TryParseFlexBasis(token["basis-".Length..], out var basis)) { return false; }
            state.Basis = basis;
            return true;
        }

        if (token.StartsWith("flex-", StringComparison.Ordinal))
        {
            if (!TryParseFlexShorthand(token["flex-".Length..], out var shorthand)) { return false; }
            state.Shorthand = shorthand;
            return true;
        }

        if (token.StartsWith("order-", StringComparison.Ordinal) || token.StartsWith("-order-", StringComparison.Ordinal))
        {
            if (!TryParseOrder(token, out var order)) { return false; }
            state.Order = order;
            return true;
        }

        return false;
    }

    // flex-<number>, flex-<fraction>, flex-auto, flex-initial, flex-none and flex-[<value>].
    private static bool TryParseFlexShorthand(string value, out FlexShorthand shorthand)
    {
        switch (value)
        {
            case "auto":
                shorthand = new FlexShorthand(1, 1, FlexBasis.Auto);
                return true;
            case "initial":
                shorthand = new FlexShorthand(0, 1, FlexBasis.Auto);
                return true;
            case "none":
                shorthand = new FlexShorthand(0, 0, FlexBasis.Auto);
                return true;
        }

        shorthand = default;

        if (TryParseNonNegativeInteger(value, out var number))
        {
            shorthand = new FlexShorthand(number, 1, new FlexBasis(0));
            return true;
        }

        if (TryParseFraction(value, out var fraction))
        {
            shorthand = new FlexShorthand(1, 1, new FlexBasis(fraction, FlexBasisKind.Relative));
            return true;
        }

        return TryUnwrapArbitrary(value, out var content) && TryParseArbitraryFlex(content, out shorthand);
    }

    // The CSS flex shorthand with underscores for spaces: <grow>, <basis>, <grow> <shrink>, <grow> <basis> or
    // <grow> <shrink> <basis>. As in CSS, a missing grow or shrink is 1 and a missing basis is 0.
    private static bool TryParseArbitraryFlex(string content, out FlexShorthand shorthand)
    {
        shorthand = default;
        var parts = content.Split('_', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length is 0 or > 3)
        {
            return false;
        }

        if (!TryParseFactor(parts[0], out var grow))
        {
            if (parts.Length > 1 || !TryParseCssBasis(parts[0], out var onlyBasis))
            {
                return false;
            }

            shorthand = new FlexShorthand(1, 1, onlyBasis);
            return true;
        }

        double shrink = 1;
        var basis = new FlexBasis(0);

        if (parts.Length == 2 && !TryParseFactor(parts[1], out shrink))
        {
            shrink = 1;

            if (!TryParseCssBasis(parts[1], out basis))
            {
                return false;
            }
        }

        if (parts.Length == 3 && (!TryParseFactor(parts[1], out shrink) || !TryParseCssBasis(parts[2], out basis)))
        {
            return false;
        }

        shorthand = new FlexShorthand(grow, shrink, basis);
        return true;
    }

    private static bool TryParseFlexFactor(string value, out double factor)
    {
        if (TryParseNonNegativeInteger(value, out var number))
        {
            factor = number;
            return true;
        }

        factor = default;
        return TryUnwrapArbitrary(value, out var content) && TryParseFactor(content, out factor);
    }

    private static bool TryParseFlexBasis(string value, out FlexBasis basis)
    {
        switch (value)
        {
            case "auto":
                basis = FlexBasis.Auto;
                return true;
            case "full":
                basis = new FlexBasis(1, FlexBasisKind.Relative);
                return true;
        }

        if (TryParseFraction(value, out var fraction))
        {
            basis = new FlexBasis(fraction, FlexBasisKind.Relative);
            return true;
        }

        if (ContainerScale.TryGetValue(value, out var pixels) ||
            TryParseScaleOrArbitraryPixels(value, SpacingScale.TryGetPixels, static p => p >= 0, out pixels))
        {
            basis = new FlexBasis(pixels);
            return true;
        }

        basis = default;
        return TryUnwrapArbitrary(value, out var content) && TryParseCssBasis(content, out basis);
    }

    // A flex-basis as CSS writes it: auto, a percentage, a length with a unit, or a bare 0.
    private static bool TryParseCssBasis(string text, out FlexBasis basis)
    {
        if (text == "auto")
        {
            basis = FlexBasis.Auto;
            return true;
        }

        basis = default;

        if (text.EndsWith('%'))
        {
            if (!TryParseFactor(text[..^1], out var percent)) { return false; }
            basis = new FlexBasis(percent / 100, FlexBasisKind.Relative);
            return true;
        }

        if (!TryParseArbitraryDouble($"[{text}]", out var pixels) || pixels < 0 || (pixels != 0 && TryParseFactor(text, out _)))
        {
            return false;
        }

        basis = new FlexBasis(pixels);
        return true;
    }

    private static bool TryParseOrder(string token, out int order)
    {
        switch (token)
        {
            case "order-first":
                order = OrderFirst;
                return true;
            case "order-last":
                order = -OrderFirst;
                return true;
        }

        if (token.StartsWith('-'))
        {
            var isNumber = TryParseNonNegativeInteger(token["-order-".Length..], out var number);
            order = -number;
            return isNumber;
        }

        var value = token["order-".Length..];

        return TryUnwrapArbitrary(value, out var content)
            ? int.TryParse(content, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out order)
            : TryParseNonNegativeInteger(value, out order);
    }

    private static bool TryParseNonNegativeInteger(string text, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    private static bool TryParseFactor(string text, out double factor) =>
        double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out factor) &&
        double.IsFinite(factor) && text[^1] != '.';

    private static bool TryParseFraction(string text, out double fraction)
    {
        fraction = default;
        var slash = text.IndexOf('/');

        if (slash < 0 ||
            !TryParseNonNegativeInteger(text[..slash], out var numerator) ||
            !TryParseNonNegativeInteger(text[(slash + 1)..], out var denominator) ||
            denominator == 0)
        {
            return false;
        }

        fraction = (double)numerator / denominator;
        return true;
    }

    private static bool TryUnwrapArbitrary(string value, out string content)
    {
        var isArbitrary = value.Length > 2 && value[0] == '[' && value[^1] == ']';
        content = isArbitrary ? value[1..^1] : string.Empty;
        return isArbitrary;
    }

    private static bool IsFlexItem(AvaloniaObject element) => element is Visual visual && visual.GetVisualParent() is FlexPanel;

    private static bool IsSelfAlignmentToken(string token) =>
        token.StartsWith("self-", StringComparison.Ordinal) ||
        token.StartsWith("place-self-", StringComparison.Ordinal) ||
        token.StartsWith("justify-self-", StringComparison.Ordinal);

    // Inside a FlexPanel align-self is the cross axis, which is horizontal in a column, and the panel reads a child's
    // own HorizontalAlignment / VerticalAlignment as auto margins on the main axis. So self-* and place-self-* set
    // Flex.AlignSelf there and leave the alignment properties alone. justify-self has no effect in a flex container.
    private static void AddFlexSelfAlignment(string token, Dictionary<string, object> values)
    {
        if (token.StartsWith("justify-self-", StringComparison.Ordinal))
        {
            return;
        }

        values[FlexAlignSelf] = token[(token.LastIndexOf('-') + 1)..] switch
        {
            "start" => FlexAlignItems.FlexStart,
            "center" => FlexAlignItems.Center,
            "end" => FlexAlignItems.FlexEnd,
            _ => FlexAlignItems.Stretch,
        };
    }

    // The parent is not known yet when XAML sets the class, so self-alignment is resolved again on attach when the
    // element entered or left a FlexPanel.
    private static bool NeedsSelfAlignmentUpdate(Visual visual, ClassToken[] tokens)
    {
        var appliedAsFlexItem = visual.GetValue(ElementStateProperty)?.HasApplied(FlexAlignSelf) == true;
        return (IsFlexItem(visual) || appliedAsFlexItem) && tokens.Any(static token => IsSelfAlignmentToken(token.Utility));
    }
}
