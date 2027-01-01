using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia.Media;
using TwClass.Colors;
using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The end of a class with a whole shadow from a variable. Color classes do not change such a shadow, because Tailwind
    /// does not see the colors in it.
    /// </summary>
    private const string FixedShadow = " fixed";

    /// <summary>
    /// The end of a class with a named shadow of the theme, which says itself whether it is inside. After it comes which of
    /// the shadows keep their color (see <see cref="ThemeVariables.FixedLayersOf"/>).
    /// </summary>
    private const string ThemeShadow = " theme ";

    /// <summary>
    /// The line height after the slash of a font size that is the one of the parent.
    /// </summary>
    private const string InheritedModifier = "/ inherit";

    /// <summary>
    /// A class without its modifier, after its variables were looked up.
    /// </summary>
    /// <param name="Utility">The class that has the same result without a variable.</param>
    /// <param name="Problem">What is wrong with the variable, or null.</param>
    private readonly record struct VariableResult(string Utility, string? Problem = null);

    /// <summary>
    /// Rewrites a class with theme variables or a type hint into the class with the same result that has the value itself:
    /// text-(length:--text-lg) becomes text-[18px]. When a variable does not exist or has the wrong type, this is the class
    /// for what CSS does then (see <see cref="VariableUse"/>). A class that is something else stays as it is.
    /// </summary>
    private static VariableResult ResolveVariables(string utility)
    {
        var result = ReplaceVariables(VariableClass.WithSpaces(utility, ThemeVariables.Current));
        return result with { Utility = Calculate(result.Utility) };
    }

    /// <summary>
    /// Writes the results of the calculations in a class, and the lengths in cm, mm, Q, in, pc and pt in pixels: p-[1in]
    /// becomes p-[96px]. A calculation with em stays until there is a font size. This is empty when CSS does not take the
    /// result of a calculation.
    /// </summary>
    /// <param name="utility">The class without its variants.</param>
    /// <param name="sizeOf">The pixels that 1 of a unit stands for, or null when that is not known.</param>
    private static string Calculate(string utility, Func<string, double?>? sizeOf = null)
    {
        sizeOf ??= static _ => null;
        var start = utility.IndexOf("-[", StringComparison.Ordinal);

        if (!CssMath.IsNeeded(utility))
        {
            return utility;
        }

        var slash = ClassOrder.IndexOfModifier(utility);
        var (name, modifier) = slash < 0 ? (utility, string.Empty) : (utility[..slash], CssMath.Fold(utility[slash..], sizeOf));
        var content = start > 0 && name.EndsWith(']') ? name[(start + 2)..^1] : string.Empty;
        var hint = VariableClass.FindHint(content);
        content = hint is null ? content : content[(hint.Length + 1)..];

        if (!CssMath.IsWhole(content))
        {
            // A track cannot be smaller than 0, and neither can a picture or the size of a flex item.
            var isSize = name.StartsWith("grid-", StringComparison.Ordinal) || name.StartsWith("flex-", StringComparison.Ordinal) || name.StartsWith("auto-", StringComparison.Ordinal) || name.Contains("-size-", StringComparison.Ordinal);
            return CssMath.Fold(name, sizeOf, isSize) + modifier;
        }

        var isNegative = name.StartsWith('-');
        var root = name[(isNegative ? 1 : 0)..start];
        var folded = CssMath.Fold(content, sizeOf);

        if (CssMath.IsWhole(folded))
        {
            return name + modifier;
        }

        var value = CssValue.Read(folded) with { IsComputed = true };

        if (VariableUses.Find(root, hint ?? VariableClass.HintOfCalculation(root)) is { } use)
        {
            // The result is a number that CSS does not take, also when it is 0. Tailwind only changes the sign of an angle that
            // is none of a calculation.
            if (((value.Type & CssTypes.AnyNumber) != 0 && ((use.Accepts | use.Unsupported) & CssTypes.AnyNumber) == 0) ||
                (isNegative && root == "bg-linear"))
            {
                return string.Empty;
            }

            value = use.Settle(isNegative ? value.Negate() : value);
            isNegative = isNegative && value.Text.StartsWith('-');
            value = isNegative ? value.Negate() : value;
            value = root == "font" && (value.Type & CssTypes.Number) != 0 ? value with { Text = RoundWeight(value.Text) } : value;
            hint = KeepHint(use, value.Text) is { Length: > 0 } kept ? kept.TrimEnd(':') : hint;
        }

        return $"{(isNegative ? "-" : string.Empty)}{root}-[{(hint is null ? string.Empty : hint + ":")}{value.Text}]{modifier}";
    }

    private static VariableResult ReplaceVariables(string utility)
    {
        var changesClasses = ThemeVariables.Current.ChangesClasses;

        if (!changesClasses && IsWithoutVariable(utility))
        {
            return new VariableResult(utility);
        }

        // These two are not variants here (see TryParsePseudoElementBrush).
        foreach (var variant in new[] { "placeholder:", "selection:" })
        {
            if (TryStripPrefix(utility, variant, out var rest))
            {
                var inner = ReplaceVariables(rest);

                // There is no selection around the selected text that it could inherit a color from.
                var name = variant == "selection:" && inner is { Problem: not null, Utility: "text-inherit" } ? "text-current" : inner.Utility;
                return inner with { Utility = variant + name };
            }
        }

        if (changesClasses && ResolveThemeClass(utility) is { } named)
        {
            if (named.Problem is not null || IsWithoutVariable(named.Utility))
            {
                return named;
            }

            utility = named.Utility;
        }
        else if (IsWithoutVariable(utility) && !(ThemeVariables.Current.ChangesOpacity && ClassOrder.IndexOfModifier(utility) >= 0))
        {
            return new VariableResult(utility);
        }

        var slash = ClassOrder.IndexOfModifier(utility);

        return (slash < 0 ? ResolveValue(utility) : ResolveModifier(utility[..slash], utility[(slash + 1)..])) ?? new VariableResult(utility);
    }

    private static bool IsWithoutVariable(string utility)
    {
        var bracket = utility.AsSpan().IndexOfAny('[', '(');
        return bracket < 0 || (!utility.Contains("--", StringComparison.Ordinal) && utility.IndexOf(':', bracket) < 0);
    }

    /// <summary>
    /// Whether a class sets the font size. Its size can still wait for the font, the window or a container.
    /// </summary>
    private static bool IsFontSize(string utility) =>
        utility.StartsWith("text-", StringComparison.Ordinal) &&
        (TryParseFontSizeUtility(utility, out _) ||
            (ReplaceLayoutUnits(utility, static _ => SizeInTrial) is { } sized && TryParseFontSizeUtility(ReplaceFontUnits(sized, static _ => CssMath.UsualFontSize), out _)));

    private static VariableResult? ResolveModifier(string utility, string modifier) =>
        ResolveValue(utility) is { } result ? ResolveModifier(result, modifier) : null;

    private static VariableResult? ResolveModifier(VariableResult result, string modifier)
    {
        var isFontSize = IsFontSize(result.Utility);

        // The colors of the shadow do not change, and what stands in for a wrong value has no opacity.
        if (result.Utility.EndsWith(FixedShadow, StringComparison.Ordinal) || result.Utility == "text-shadow-none" || (result.Problem is not null && !isFontSize))
        {
            return result;
        }

        if (!VariableClass.TryReadVariable(modifier, out var hint, out var variable))
        {
            // As in Tailwind, bg-red-500/half has the opacity --opacity-half, but shadow-md/half does not.
            if (ThemeVariables.Current.FindOpacity(modifier) is not { } opacity || isFontSize ||
                result.Utility.Contains(ThemeShadow, StringComparison.Ordinal) || IsShadowSize(result.Utility))
            {
                return result with { Utility = $"{result.Utility}/{modifier}" };
            }

            variable = opacity;
        }

        // Tailwind has no type hints in a modifier.
        if (hint.Length > 0)
        {
            return null;
        }

        if (isFontSize)
        {
            var lineHeight = VariableClass.CheckModifier(ModifierTarget.LineHeight, variable, ThemeVariables.Current, out var height);
            return lineHeight.Problem is null
                ? result with { Utility = $"{result.Utility}/[{height.Text}]" }
                : new VariableResult(result.Utility + InheritedModifier, result.Problem ?? lineHeight.Problem);
        }

        if (VariableUses.FindRoot(result.Utility) is not { } root)
        {
            return null;
        }

        var isShadow = VariableUses.Find(root, string.Empty) is { Accepts: CssTypes.Shadow } && IsShadowSize(result.Utility);

        if (VariableUses.Find(root, isShadow ? string.Empty : "color") is not { } use ||
            (!isShadow && (use.Accepts != CssTypes.Color || !TryParseColorUtility(result.Utility[(root.Length + 1)..], out _))))
        {
            return null;
        }

        var target = isShadow ? ModifierTarget.ShadowOpacity : ModifierTarget.ColorOpacity;
        var verdict = VariableClass.CheckModifier(target, variable, ThemeVariables.Current, out var value);

        return verdict.Problem is null
            ? result with { Utility = $"{result.Utility}/[{(isShadow ? ClampOpacity(value.Text) : value.Text)}]" }
            : new VariableResult(verdict.State == VariableState.Missing ? use.Missing : use.Wrong, verdict.Problem);
    }

    private static VariableResult? ResolveValue(string utility)
    {
        if (VariableClass.Read(utility, out var isPlain) is not { } item)
        {
            return isPlain ? new VariableResult(utility) : null;
        }

        var verdict = item.Check(ThemeVariables.Current);

        return verdict.State switch
        {
            VariableState.Unsupported => null,
            VariableState.Missing => new VariableResult(item.Use.Missing, verdict.Problem),
            VariableState.Wrong => new VariableResult(item.Use.Wrong, verdict.Problem),
            _ => item.Variable is null ? ReplaceVariables(item) : ReadVariable(item, item.Variable),
        };
    }

    /// <summary>
    /// For a class whose whole value is a variable that it can have.
    /// </summary>
    private static VariableResult ReadVariable(VariableClass item, string variable)
    {
        var (root, use) = (item.Root, item.Use);
        ThemeVariables.Current.TryGetValue(variable, out var value, out _, OklchOfDefault);

        if (item.IsNegative && (value.Type & (CssTypes.AnyLength | CssTypes.AnyNumber | CssTypes.AnyPercentage | CssTypes.Angle)) != 0)
        {
            value = CssValue.Read(value.Negate().Text) with { IsComputed = value.IsComputed };
        }

        value = use.Settle(value);

        if (use.Accepts == CssTypes.Fonts && value.Type != CssTypes.Fonts)
        {
            return new VariableResult($"font-[{VariableClass.WithoutSpaces(value.Text.Replace("_", @"\_", StringComparison.Ordinal))}]");
        }

        if (root == "animate")
        {
            return new VariableResult(value.Text == CssAnimation.None ? "animate-none" : $"animate-[{VariableClass.WithoutSpaces(value.Text.Replace("_", @"\_", StringComparison.Ordinal))}]");
        }

        if (value.Type == CssTypes.Fonts)
        {
            // The class of the same list has the fonts that this library uses for it.
            return new VariableResult("font-" + ThemeVariables.FindDefaultFonts(value.Text));
        }

        // A number is the weight that the class has in brackets.
        if (root == "font" && FindFontWeight(value.Text) is { } weight)
        {
            return new VariableResult(weight);
        }

        if (value.Type == CssTypes.Shadow && use.Accepts == CssTypes.Shadow)
        {
            return new VariableResult($"{use.Prefix}[{VariableClass.WithoutSpaces(value.Text)}]{FixedShadow}");
        }

        if (value.Type == CssTypes.Color && root is "from" or "via" or "to" && IsDefaultColor(variable, out var name))
        {
            // The name also tells how the gradient mixes the color.
            return new VariableResult($"{root}-{name}");
        }

        if (value.Text.Equals("currentcolor", StringComparison.OrdinalIgnoreCase) && use.Accepts == CssTypes.Color)
        {
            return new VariableResult(root + "-current");
        }

        if (FindKeyword(root, value.Text) is { } keyword)
        {
            return new VariableResult(keyword);
        }

        return new VariableResult(root switch
        {
            // CSS takes a larger opacity for 1, and a smaller one for 0.
            "opacity" => $"opacity-[{ClampOpacity(value.Text)}]",

            "font" when value.Type == CssTypes.Fraction => $"font-[{RoundWeight(value.Text)}]",

            // The classes for an angle or a place take no plain 0 in brackets.
            _ when value.Type == CssTypes.Integer && double.Parse(value.Text, CultureInfo.InvariantCulture) == 0 && (use.Accepts & CssTypes.AnyNumber) == 0 &&
                (use.Accepts & (CssTypes.Angle | CssTypes.Length)) != CssTypes.Length => root is "from" or "via" or "to" ? root + "-0%" : root + "-0",

            // Such a ring is smaller than the element, which covers it.
            "ring" or "inset-ring" or "divide-x" or "divide-y" when value.Type == CssTypes.NegativeLength => root + "-0",

            _ => $"{use.Prefix}[{KeepHint(use, value.Text)}{VariableClass.WithoutSpaces(value.Text)}]",
        });
    }

    /// <summary>
    /// For a class with more than a variable in its brackets, such as shadow-[0_0_4px_var(--color-brand)], and for one with
    /// only a type hint.
    /// </summary>
    private static VariableResult ReplaceVariables(VariableClass item)
    {
        var isGradient = item.Root is "bg-linear" or "bg-radial" or "bg-conic" || item.Value.Contains("gradient(", StringComparison.Ordinal);
        var text = item.ReplaceVariables(name =>
        {
            ThemeVariables.Current.TryGetValue(name, out var found, out _, isGradient ? OklchOfDefault : null);
            return isGradient && IsDefaultColor(name, out _) ? ToOklch(found.Text) : found.Text;
        });

        return new VariableResult($"{(item.IsNegative ? "-" : string.Empty)}{item.Use.Prefix}[{KeepHint(item.Use, text)}{text.Trim('_')}]");
    }

    // The place of a color in a mask takes more percentages with a type hint than without one.
    private static string KeepHint(VariableUse use, string text) =>
        use.Places != CssTypes.None && use.Gradient is null && use.Accepts != CssTypes.Color && text.TrimEnd('_').EndsWith('%') && use.Prefix.StartsWith("mask-", StringComparison.Ordinal)
            ? MaskPositionHint[1..]
            : string.Empty;

    /// <summary>
    /// The class for a keyword that the classes do not take in brackets.
    /// </summary>
    private static string? FindKeyword(string root, string text) => (root, text.ToLowerInvariant()) switch
    {
        ("zoom", "normal") => "zoom-100",
        ("cursor", var cursor) => "cursor-" + cursor,
        ("tracking", "normal") => "tracking-[0px]",
        ("text", "xx-small") => "text-[9px]",
        ("text", "x-small") => "text-[10px]",
        ("text", "small") => "text-[13px]",
        ("text", "medium") => "text-[16px]",
        ("text", "large") => "text-[18px]",
        ("text", "x-large") => "text-[24px]",
        ("text", "xx-large") => "text-[32px]",
        ("text", "xxx-large") => "text-[48px]",
        ("text", "smaller") => "text-[83.3333%]",
        ("text", "larger") => "text-[120%]",
        ("text", "math") => "text-[100%]",
        ("font-stretch", var width) when width[0] is >= 'a' and <= 'z' => "font-stretch-" + width,
        ("bg" or "mask" or "rotate" or "scale" or "stroke" or "perspective" or "fill" or "max-w" or "max-h" or "max-inline" or "max-block" or "text-shadow", "none") => root + "-none",
        ("bg" or "mask" or "bg-size" or "mask-size" or "basis" or "grid-cols" or "grid-rows" or "auto-cols" or "auto-rows", _) => null,
        (_, "auto") => root + "-auto",
        (_, "min-content") => root + "-min",
        (_, "max-content") => root + "-max",
        (_, "fit-content") => root + "-fit",
        ("border" or "outline", "thin") => root + "-[1px]",
        ("border" or "outline", "medium") => root + "-[3px]",
        ("border" or "outline", "thick") => root + "-[5px]",
        ({ } side, "thin" or "medium" or "thick") when side.StartsWith("border-", StringComparison.Ordinal) =>
            $"{side}-[{(text[1] is 'e' or 'E' ? 3 : text.Length == 4 ? 1 : 5)}px]",
        _ => null,
    };

    // CSS has 100 to 900 for the words that depend on the weight around the element, which is 400 for most text.
    private static string? FindFontWeight(string text) => text.ToLowerInvariant() switch
    {
        "normal" => "font-[400]",
        "bold" or "bolder" => "font-[700]",
        "lighter" => "font-[100]",
        _ => null,
    };

    // Avalonia only has whole font weights.
    private static string RoundWeight(string weight) => CssMath.Write(Math.Max(1, Math.Round(double.Parse(weight, CultureInfo.InvariantCulture))));

    private static string ClampOpacity(string opacity)
    {
        var isPercentage = opacity.EndsWith('%');
        var number = double.Parse(isPercentage ? opacity[..^1] : opacity, CultureInfo.InvariantCulture);
        return number < 0 ? "0" : number > (isPercentage ? 100 : 1) ? "1" : opacity;
    }

    /// <summary>
    /// Whether a variable is one of Tailwind's default colors, which are written as oklch(). Black and white are not.
    /// </summary>
    private static bool IsDefaultColor(string variable, [NotNullWhen(true)] out string? name)
    {
        var isColor = TryStripPrefix(variable, "--color-", out name) && name is not ("black" or "white");
        return isColor && ThemeVariables.Current.Colors.TryGetValue(name, out var color) &&
            TailwindColorPalette.Defaults.TryGetValue(name, out var original) && original == color;
    }

    // Browsers mix the colors of a gradient in another way when they are written as oklch().
    private static string ToOklch(string hexColor)
    {
        var (lightness, chroma, hue) = ColorSpaces.ToOklch(Color.Parse(hexColor));
        return FormattableString.Invariant($"oklch({lightness:0.########} {chroma:0.########} {hue:0.######})");
    }

    private static string? OklchOfDefault(string variable) =>
        IsDefaultColor(variable, out var name) ? ToOklch(ThemeVariables.Current.Colors[name].ToString()) : null;

    private static bool IsShadowSize(string utility)
    {
        var state = new ShadowState();
        var effect = new ShadowLayers();
        return (TryApplyShadowToken(utility, state) && (state.Shadow.Size ?? state.InsetShadow.Size) is not null) ||
            ((TryApplyTextShadowToken(utility, effect) || TryApplyDropShadowToken(utility, effect)) && effect.Size is not null);
    }
}
