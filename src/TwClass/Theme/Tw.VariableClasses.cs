using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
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
    /// The line height after the slash of a font size that is the one of the parent.
    /// </summary>
    private const string InheritedModifier = "/ inherit";

    /// <summary>
    /// A class without its modifier, after its variables were looked up.
    /// </summary>
    /// <param name="Utility">The class that has the same result without a variable.</param>
    /// <param name="Problem">What is wrong with the variable, or null.</param>
    private readonly record struct VariableResult(string Utility, string? Problem = null);

    [GeneratedRegex(@"var\((?<name>--[A-Za-z0-9_-]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex VariableReference();

    [GeneratedRegex(@"(?<![a-z])(calc|min|max|clamp)\(", RegexOptions.CultureInvariant)]
    private static partial Regex CssCalculation();

    /// <summary>
    /// A type hint. The start of an address (avares://) is not one.
    /// </summary>
    [GeneratedRegex(@"\A(?<hint>[a-z-]+):(?!//)", RegexOptions.CultureInvariant)]
    private static partial Regex TypeHint();

    /// <summary>
    /// Rewrites a class with theme variables or a type hint into the class with the same result that has the value itself:
    /// text-(length:--text-lg) becomes text-[18px]. When a variable does not exist or has the wrong type, this is the class
    /// for what CSS does then (see <see cref="VariableUse"/>). A class that is something else stays as it is.
    /// </summary>
    private static VariableResult ResolveVariables(string utility)
    {
        var bracket = utility.AsSpan().IndexOfAny('[', '(');

        if (bracket < 0 || (!utility.Contains("--", StringComparison.Ordinal) && utility.IndexOf(':', bracket) < 0))
        {
            return new VariableResult(utility);
        }

        // These two are not variants here (see TryParsePseudoElementBrush).
        foreach (var variant in new[] { "placeholder:", "selection:" })
        {
            if (TryStripPrefix(utility, variant, out var rest))
            {
                var inner = ResolveVariables(rest);

                // There is no selection around the selected text that it could inherit a color from.
                var name = variant == "selection:" && inner is { Problem: not null, Utility: "text-inherit" } ? "text-current" : inner.Utility;
                return inner with { Utility = variant + name };
            }
        }

        var slash = ClassOrder.IndexOfModifier(utility);

        return (slash < 0 ? ResolveValue(utility) : ResolveModifier(utility[..slash], utility[(slash + 1)..])) ?? new VariableResult(utility);
    }

    private static VariableResult? ResolveModifier(string utility, string modifier)
    {
        if (ResolveValue(utility) is not { } result)
        {
            return null;
        }

        var isFontSize = TryParseFontSizeUtility(result.Utility, out _);

        // The colors of the shadow do not change, and what stands in for a wrong value has no opacity.
        if (result.Utility.EndsWith(FixedShadow, StringComparison.Ordinal) || (result.Problem is not null && !isFontSize))
        {
            return result;
        }

        if (!TryReadVariable(modifier, out var hint, out var variable))
        {
            return result with { Utility = $"{result.Utility}/{modifier}" };
        }

        // Tailwind has no type hints in a modifier.
        if (hint.Length > 0)
        {
            return null;
        }

        var isKnown = ThemeVariables.Current.TryGetValue(variable, out var value);
        var purpose = isFontSize ? "the line height" : "the opacity";
        var problem = isKnown ? $"'{variable}' is {value.Description}, which {purpose} cannot be" : $"the theme has no '{variable}'";

        if (isFontSize)
        {
            return (value.Type & (CssTypes.Length | CssTypes.Number)) != 0
                ? result with { Utility = $"{result.Utility}/[{value.Text}]" }
                : new VariableResult(result.Utility + InheritedModifier, result.Problem ?? problem);
        }

        if (VariableUses.FindRoot(result.Utility) is not { } root)
        {
            return null;
        }

        if (VariableUses.Find(root, string.Empty) is { Accepts: CssTypes.Shadow } shadow && IsShadowSize(result.Utility))
        {
            return (value.Type & CssTypes.Number) != 0
                ? result with { Utility = $"{result.Utility}/[{ClampToOne(value.Text)}]" }
                : new VariableResult(isKnown ? shadow.Wrong : shadow.Missing, problem);
        }

        // The opacity of a color has to be a percentage, which no theme variable is.
        return VariableUses.Find(root, "color") is { Accepts: CssTypes.Color } color && TryParseColorUtility(result.Utility[(root.Length + 1)..], out _)
            ? new VariableResult(isKnown ? color.Wrong : color.Missing, problem)
            : null;
    }

    private static VariableResult? ResolveValue(string utility)
    {
        var bracket = utility.IndexOf("-[", StringComparison.Ordinal);
        var parenthesis = utility.IndexOf("-(", StringComparison.Ordinal);
        var end = bracket < 0 || (parenthesis >= 0 && parenthesis < bracket) ? parenthesis : bracket;

        if (end <= 0)
        {
            return new VariableResult(utility);
        }

        var isNegative = utility.StartsWith('-');
        var root = utility[(isNegative ? 1 : 0)..end];
        var value = utility[(end + 1)..];
        var isVariable = TryReadVariable(value, out var hint, out var variable);

        if (!isVariable)
        {
            if (!TryUnwrapArbitrary(value, out value))
            {
                return null;
            }

            var found = TypeHint().Match(value);
            hint = found.Groups["hint"].Value;
            value = value[found.Length..];

            if (!found.Success && !value.Contains("var(", StringComparison.Ordinal))
            {
                return new VariableResult(utility);
            }
        }

        // As in Tailwind, a value that does not start with a variable can say itself what it is for.
        if (hint.Length == 0 && !isVariable && !value.StartsWith("var(", StringComparison.Ordinal))
        {
            hint = value.StartsWith("url(", StringComparison.Ordinal) || value.Contains("gradient(", StringComparison.Ordinal) ? "image"
                : StartsWithNumber(value) ? "length"
                : string.Empty;
        }

        if (VariableUses.Find(root, hint) is not { } use || (isNegative && !VariableUses.HasNegative(root)))
        {
            return null;
        }

        var result = isVariable ? ReadVariable(use, root, variable, isNegative) : ReplaceVariables(use, root, value);
        return isNegative && !isVariable && result is { Problem: null } positive ? positive with { Utility = "-" + positive.Utility } : result;
    }

    /// <summary>
    /// Reads (--name), (hint:--name) and the same in brackets with var().
    /// </summary>
    private static bool TryReadVariable(string value, out string hint, out string variable)
    {
        hint = variable = string.Empty;

        if (value is not (['(', _, .., ')'] or ['[', _, .., ']']))
        {
            return false;
        }

        var content = value[1..^1];

        if (TypeHint().Match(content) is { Success: true } found)
        {
            hint = found.Groups["hint"].Value;
            content = content[found.Length..];
        }

        var reference = VariableReference().Match(value[0] == '(' ? $"var({content})" : content);
        variable = reference.Groups["name"].Value;
        return reference.Success && reference.Length == content.Length + (value[0] == '(' ? "var()".Length : 0);
    }

    /// <summary>
    /// For a class whose whole value is a variable.
    /// </summary>
    private static VariableResult? ReadVariable(VariableUse use, string root, string variable, bool isNegative)
    {
        if (!ThemeVariables.Current.TryGetValue(variable, out var value))
        {
            return new VariableResult(use.Missing, $"the theme has no '{variable}'");
        }

        if ((value.Type & use.Unsupported) != 0)
        {
            return null;
        }

        // Two minus signs cancel each other out.
        if (isNegative && (value.Type & (CssTypes.AnyLength | CssTypes.Number)) != 0)
        {
            value = value with { Text = value.Text.StartsWith('-') ? value.Text[1..] : "-" + value.Text };
        }

        if ((value.Type & use.Accepts) == 0)
        {
            var advice = VariableUses.FindHint(root, value.Type) is { } other
                ? $". Write {root}-({(other.Hint.Length == 0 ? string.Empty : other.Hint + ":")}{variable}) for {other.Purpose}"
                : string.Empty;
            return new VariableResult(use.Wrong, $"'{variable}' is {value.Description}, which {use.Purpose} cannot be{advice}");
        }

        if (value.Type == CssTypes.Fonts)
        {
            // The class of the same list has the fonts that this library uses for it.
            return new VariableResult(variable.Contains("mono", StringComparison.Ordinal) ? "font-mono" : variable == "--font-serif" ? "font-serif" : "font-sans");
        }

        if (value.Type == CssTypes.Shadow)
        {
            var shadow = $"{use.Prefix}[{WithoutSpaces(value.Text)}]{FixedShadow}";

            // A text shadow, for example, has no spread, and Tailwind makes one filter of the variable.
            return CanParse(shadow) && !(root == "drop-shadow" && value.Text.Contains("), ", StringComparison.Ordinal))
                ? new VariableResult(shadow)
                : new VariableResult(use.Wrong, $"'{variable}' is a shadow of another kind, which cannot be used here");
        }

        if (value.Type == CssTypes.Color && root is "from" or "via" or "to" && IsDefaultColor(variable, out var name))
        {
            // The name also tells how the gradient mixes the color.
            return new VariableResult($"{root}-{name}");
        }

        return new VariableResult(root switch
        {
            // CSS takes a larger opacity for 1.
            "opacity" => $"opacity-[{ClampToOne(value.Text)}]",

            // Avalonia only has whole font weights.
            "font" when value.Type == CssTypes.Fraction =>
                $"font-[{Math.Max(1, Math.Round(double.Parse(value.Text, CultureInfo.InvariantCulture)))}]",

            // Such a ring is smaller than the element, which covers it.
            "ring" or "inset-ring" when value.Type == CssTypes.NegativeLength => root + "-0",

            _ => $"{use.Prefix}[{WithoutSpaces(value.Text)}]",
        });
    }

    /// <summary>
    /// For a class with more than a variable in its brackets, such as shadow-[0_0_4px_var(--color-brand)], and for one with
    /// only a type hint.
    /// </summary>
    private static VariableResult? ReplaceVariables(VariableUse use, string root, string value)
    {
        string? missing = null;
        var isGradient = root is "bg-linear" or "bg-radial" or "bg-conic" || value.Contains("gradient(", StringComparison.Ordinal);
        var text = VariableReference().Replace(value, match =>
        {
            var name = match.Groups["name"].Value;

            if (!ThemeVariables.Current.TryGetValue(name, out var found))
            {
                missing ??= name;
                return string.Empty;
            }

            return WithoutSpaces(isGradient && IsDefaultColor(name, out _) ? ToOklch(found.Text) : found.Text);
        });

        // var(--name,red) and calc() with a variable are not supported.
        if (text.Contains("--", StringComparison.Ordinal) || CssCalculation().IsMatch(text))
        {
            return null;
        }

        if (missing is not null)
        {
            return new VariableResult(use.Missing, $"the theme has no '{missing}'");
        }

        var utility = $"{use.Prefix}[{text}]";

        if (text != value)
        {
            return CanParse(utility) && Fits(use.Accepts, text)
                ? new VariableResult(utility)
                : new VariableResult(use.Wrong, $"'{text.Replace('_', ' ')}' is not a value that {use.Purpose} can have");
        }

        // A browser ignores a class without a variable whose value is wrong.
        return Fits(use.Accepts, text) ? new VariableResult(utility) : null;
    }

    /// <summary>
    /// Whether a value can have one of the types, as far as the classes would confuse them without a type hint.
    /// </summary>
    private static bool Fits(CssTypes types, string text)
    {
        var isColor = TryParseArbitraryColor($"[{text}]", out _);

        return types switch
        {
            CssTypes.Color => isColor,
            CssTypes.Fonts => !isColor && !StartsWithNumber(text),
            CssTypes.Number => StartsWithNumber(text),
            _ => !isColor,
        };
    }

    private static bool StartsWithNumber(string text) => text.TrimStart('+', '-', '.') is [>= '0' and <= '9', ..];

    private static string WithoutSpaces(string css) => css.Replace(", ", ",").Replace(' ', '_');

    private static string ClampToOne(string number) =>
        double.Parse(number, CultureInfo.InvariantCulture) > 1 ? "1" : number;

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

    private static bool IsShadowSize(string utility)
    {
        var state = new ShadowState();
        var effect = new ShadowLayers();
        return (TryApplyShadowToken(utility, state) && (state.Shadow.Size ?? state.InsetShadow.Size) is not null) ||
            ((TryApplyTextShadowToken(utility, effect) || TryApplyDropShadowToken(utility, effect)) && effect.Size is not null);
    }

    /// <summary>
    /// Whether a class with a list of values in brackets is supported.
    /// </summary>
    private static bool CanParse(string utility)
    {
        var mask = new MaskState();
        ImageFilter? filter = null;
        Perspective? perspective = null;

        return TryApplyShadowToken(utility, new ShadowState()) ||
            TryApplyTextShadowToken(utility, new ShadowLayers()) ||
            TryApplyDropShadowToken(utility, new ShadowLayers()) ||
            TryApplyMaskToken(utility, ref mask) ||
            TryApplyBackgroundToken(utility, new BackgroundState()) ||
            TryApplyTransformToken(utility, new TransformState()) ||
            TryApplyTransitionToken(utility, new TransitionState()) ||
            TryApplyFlexItemToken(utility, new FlexItemState()) ||
            TryApplyGridPlacementToken(utility, new GridPlacement(), new GridPlacement()) ||
            TryApplyLayoutToken(utility, new LayoutState()) ||
            TryApplyImageFilterToken(utility, ref filter) ||
            TryApplyPerspectiveToken(utility, ref perspective) ||
            TryApplyOutlineToken(utility, new OutlineState()) ||
            TryParseObjectPositionUtility(utility, out _) ||
            TryParseAspectRatio(utility, out _) ||
            TryParseSpacingUtility(utility, out _) ||
            TryParseBorderWidthUtility(utility, out _) ||
            TryParseSizingUtility(utility, out _) ||
            TryParseFontSizeUtility(utility, out _) ||
            TryParseKeywordUtility(utility, out _) ||
            TryParseBrushUtility(utility, out _);
    }
}
