using System.Globalization;
using System.Text.RegularExpressions;
using TwClass.Colors;
using TwClass.Core;

namespace TwClass.Theme;

/// <summary>
/// What comes of a class with a theme variable.
/// </summary>
internal enum VariableState
{
    /// <summary>
    /// The class can use the variable.
    /// </summary>
    Valid,

    /// <summary>
    /// The class is ignored, because Tailwind or this library has no such class.
    /// </summary>
    Unsupported,

    /// <summary>
    /// The theme does not have the variable, or one that its value refers to.
    /// </summary>
    Missing,

    /// <summary>
    /// The value is not one that the class can have.
    /// </summary>
    Wrong,
}

/// <param name="State">What comes of the class.</param>
/// <param name="Problem">What is wrong with the variable, without a period. Null when it is valid or unsupported.</param>
internal readonly record struct VariableVerdict(VariableState State, string? Problem = null);

/// <summary>
/// A class whose value has a theme variable or a type hint, without variants and modifier: bg-(--name), bg-[var(--name)],
/// text-(length:--name) and shadow-[0_0_4px_var(--name)]. The library, the build check and the Visual Studio extension judge
/// variables with this code. The VS Code extension does the same in variableClass.ts; class-list/problem-cases.json tests all.
/// </summary>
internal sealed class VariableClass
{
    private VariableClass(string root, bool isNegative, VariableUse use, string value, string? variable)
    {
        Root = root;
        IsNegative = isNegative;
        Use = use;
        Value = value;
        Variable = variable;
    }

    /// <summary>
    /// The class up to the last dash before the value, without a minus sign: border-t.
    /// </summary>
    public string Root { get; }

    public bool IsNegative { get; }

    public VariableUse Use { get; }

    /// <summary>
    /// What stands in the brackets, without the type hint.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// The name of the variable when it is the whole value, or else null.
    /// </summary>
    public string? Variable { get; }

    /// <summary>
    /// Reads a class, or returns null when it is another one.
    /// </summary>
    /// <param name="utility">The class without variants and modifier.</param>
    /// <param name="isPlain">Whether it has no variable and no type hint at all.</param>
    public static VariableClass? Read(string utility, out bool isPlain)
    {
        var bracket = utility.IndexOf("-[", StringComparison.Ordinal);
        var parenthesis = utility.IndexOf("-(", StringComparison.Ordinal);
        var end = bracket < 0 || (parenthesis >= 0 && parenthesis < bracket) ? parenthesis : bracket;
        isPlain = end <= 0;

        if (isPlain)
        {
            return null;
        }

        var isNegative = utility.StartsWith('-');
        var root = utility[(isNegative ? 1 : 0)..end];
        var value = utility[(end + 1)..];
        var isVariable = TryReadVariable(value, out var hint, out var variable);

        if (!isVariable)
        {
            if (value.Length < 3 || value[0] != '[' || !value.EndsWith(']'))
            {
                return null;
            }

            value = value[1..^1];
            var found = Patterns.Hint.Match(value);
            hint = found.Groups["hint"].Value;
            value = value[found.Length..];
            isPlain = !found.Success && !value.Contains("var(", StringComparison.Ordinal);

            if (isPlain)
            {
                return null;
            }
        }

        // As in Tailwind, a value that does not start with a variable can say itself what it is for.
        if (hint.Length == 0 && !isVariable && !value.StartsWith("var(", StringComparison.Ordinal))
        {
            hint = value.StartsWith("url(", StringComparison.Ordinal) || value.Contains("gradient(", StringComparison.Ordinal) ? "image"
                : StartsWithNumber(value) ? "length"
                : CssMath.IsStart(value) ? HintOfCalculation(root)
                : string.Empty;
        }

        return VariableUses.Find(root, hint) is { } use && (!isNegative || VariableUses.HasNegative(root))
            ? new VariableClass(root, isNegative, use, value, isVariable ? variable : null)
            : null;
    }

    /// <summary>
    /// The type hint that Tailwind has for a calculation. For a picture, it takes one for a percentage first.
    /// </summary>
    public static string HintOfCalculation(string root) => root is "bg" or "mask" ? "percentage" : "length";

    /// <summary>
    /// Writes the calculations of a class as in CSS: p-[--spacing(4)] becomes p-[calc(4px_*_4)].
    /// </summary>
    public static string WithSpaces(string utility, ThemeVariables theme)
    {
        if (!utility.Contains('('))
        {
            return utility;
        }

        if (utility.Contains("--spacing(", StringComparison.Ordinal) && theme.TryGetValue(ThemeNamespace.SpacingUnit, out var unit, out _))
        {
            utility = CssMath.ReplaceSpacing(utility, unit.Text, "_");
        }

        return CssMath.AddSpaces(utility);
    }

    /// <summary>
    /// Reads (--name), (hint:--name) and the same in brackets with var().
    /// </summary>
    public static bool TryReadVariable(string value, out string hint, out string variable)
    {
        hint = variable = string.Empty;

        if (value.Length < 3 || (value[0], value[^1]) is not (('(', ')') or ('[', ']')))
        {
            return false;
        }

        var content = value[1..^1];
        var found = Patterns.Hint.Match(content);

        if (found.Success)
        {
            hint = found.Groups["hint"].Value;
            content = content[found.Length..];
        }

        content = value[0] == '(' ? $"var({content})" : content;
        var reference = Patterns.Reference.Match(content);
        variable = reference.Groups["name"].Value;
        return reference.Success && reference.Length == content.Length;
    }

    /// <summary>
    /// Finds the type hint at the start of a value, or returns null.
    /// </summary>
    public static string? FindHint(string value) => Patterns.Hint.Match(value) is { Success: true } found ? found.Groups["hint"].Value : null;

    /// <summary>
    /// Says what is wrong with the variables of a whole class without variants.
    /// </summary>
    /// <param name="utility">The class.</param>
    /// <param name="theme">The theme of the app.</param>
    public static VariableVerdict Check(string utility, ThemeVariables theme)
    {
        utility = WithSpaces(utility, theme);
        var slash = theme.ChangesOpacity || utility.Contains("--", StringComparison.Ordinal) ? Brackets.IndexOutside(utility, '/') : -1;

        if (slash < 0 && !utility.Contains("--", StringComparison.Ordinal))
        {
            return default;
        }

        var name = slash < 0 ? utility : utility[..slash];
        var item = Read(name, out var isPlain);

        if (item is null && !isPlain)
        {
            return new VariableVerdict(VariableState.Unsupported);
        }

        var verdict = item?.Check(theme) ?? default;

        if (slash < 0 || verdict.State == VariableState.Unsupported)
        {
            return verdict;
        }

        var target = item is null ? FindModifierTarget(name, theme) : item.ModifierTarget;

        // What stands in for a wrong value has no opacity, and the colors of a whole shadow from a variable do not change.
        if ((verdict.Problem is not null && target != ModifierTarget.LineHeight) || (verdict.Problem is null && target == ModifierTarget.Nothing))
        {
            return verdict;
        }

        var modifier = utility[(slash + 1)..];

        if (!TryReadVariable(modifier, out var hint, out var variable))
        {
            return verdict.Problem is null && target == ModifierTarget.ColorOpacity && theme.FindOpacity(modifier) is { } opacity
                ? CheckModifier(target, opacity, theme, out _)
                : verdict;
        }

        // Tailwind has no type hints in a modifier.
        if (hint.Length > 0 || target == ModifierTarget.None)
        {
            return new VariableVerdict(VariableState.Unsupported);
        }

        return verdict.Problem is null ? CheckModifier(target, variable, theme, out _) : verdict;
    }

    /// <summary>
    /// The class without its variants and the important modifier.
    /// </summary>
    public static string WithoutVariants(string name)
    {
        for (var colon = Brackets.IndexOutside(name, ':'); colon >= 0; colon = Brackets.IndexOutside(name, ':'))
        {
            name = name[(colon + 1)..];
        }

        return name.Length > 1 && name.EndsWith('!') ? name[..^1] : name;
    }

    /// <summary>
    /// The message for a class with a problem. The library logs the same.
    /// </summary>
    public static string Describe(string name, string problem) => $"Tw.Class cannot use the variable in '{name}': {problem}.";

    /// <summary>
    /// Says whether a modifier can have the value of a variable.
    /// </summary>
    public static VariableVerdict CheckModifier(ModifierTarget target, string variable, ThemeVariables theme, out CssValue value)
    {
        if (!theme.TryGetValue(variable, out value, out var missing))
        {
            return new VariableVerdict(VariableState.Missing, missing);
        }

        var isValid = target switch
        {
            ModifierTarget.LineHeight => VariableUses.Find("leading", string.Empty)!.Takes(value),
            ModifierTarget.ShadowOpacity => VariableUses.Find("opacity", string.Empty)!.Takes(value),

            // It has to be a percentage up to 100%. Tailwind writes the slash of a class into color-mix().
            _ => value.Type == CssTypes.Percentage && double.Parse(value.Text[..^1], CultureInfo.InvariantCulture) <= 100,
        };

        return isValid ? default : new VariableVerdict(
            VariableState.Wrong,
            $"'{variable}' is {(value.Type == CssTypes.Percentage ? value.Text : value.Description)}, which {(target == ModifierTarget.LineHeight ? "the line height" : "the opacity")} cannot be" +
                (target == ModifierTarget.ColorOpacity ? ". Use one from 0% to 100%" : string.Empty));
    }

    /// <summary>
    /// Says whether the class can have the value.
    /// </summary>
    public VariableVerdict Check(ThemeVariables theme)
    {
        if (Variable is not null)
        {
            return theme.TryGetValue(Variable, out var value, out var missing) ? CheckVariable(value) : new VariableVerdict(VariableState.Missing, missing);
        }

        string? problem = null;
        var text = ReplaceVariables(name =>
        {
            if (theme.TryGetValue(name, out var found, out var missing))
            {
                return found.Text;
            }

            problem ??= missing;
            return string.Empty;
        });

        // var(--name,red) is not supported, and neither is every calculation.
        if (text.Contains("--", StringComparison.Ordinal) || CssMath.IsOpen(text, Use.HasPercentages))
        {
            return new VariableVerdict(VariableState.Unsupported);
        }

        if (problem is not null)
        {
            return new VariableVerdict(VariableState.Missing, problem);
        }

        if (text == Value)
        {
            // A browser ignores a class without a variable whose value is wrong.
            return new VariableVerdict(Fits(text) ? VariableState.Valid : VariableState.Unsupported);
        }

        // Only the type counts, and the sizes do not change it.
        var css = CssMath.Fold(text.Replace('_', ' ').Trim(), CssMath.UsualSizes(Use.HasPercentages));

        if (CssMath.IsWhole(text))
        {
            var result = Use.Settle(CssValue.Read(text));
            return Use.Takes(result) ? default : new VariableVerdict(VariableState.Wrong, $"'{css}' is not a value that {Use.Purpose} can have");
        }

        if (Use.IsOtherList(CssValue.Read(css)) && !Use.IsStartOfGradient(css))
        {
            return new VariableVerdict(VariableState.Unsupported);
        }

        return Use.TakesText(css) ? default : new VariableVerdict(VariableState.Wrong, $"'{css}' is not a value that {Use.Purpose} can have");
    }

    /// <summary>
    /// Puts something else in the place of each var(--name) in the value.
    /// </summary>
    public string ReplaceVariables(Func<string, string> replace) =>
        Patterns.Reference.Replace(Value, match => WithoutSpaces(replace(match.Groups["name"].Value)));

    /// <summary>
    /// Writes a value as it stands in brackets.
    /// </summary>
    public static string WithoutSpaces(string css) => css.Replace(", ", ",").Replace(' ', '_');

    private VariableVerdict CheckVariable(CssValue value)
    {
        if (CssMath.IsOpen(value.Text, Use.HasPercentages))
        {
            return new VariableVerdict(VariableState.Unsupported);
        }

        value = Use.Settle(value);

        // CSS calculates with the value then, which only works for a single number, and 0 is no length there.
        var isTaken = IsNegative
            ? (value.Type & Use.Accepts) != 0 || ((value.Type & Use.Unsupported & (CssTypes.AnyLength | CssTypes.AnyPercentage)) != 0)
            : Use.Takes(value) || (value.Type & Use.Unsupported) != 0;

        if (!isTaken)
        {
            var advice = VariableUses.FindHint(Root, value.Type) is { } other
                ? $". Write {Root}-({(other.Hint.Length == 0 ? string.Empty : other.Hint + ":")}{Variable}) for {other.Purpose}"
                : string.Empty;

            // Some take only whole numbers, or not every one.
            var description = (value.Type & CssTypes.AnyNumber) != 0 && (Use.Accepts & CssTypes.AnyNumber) != 0 ? value.Text : value.Description;
            return new VariableVerdict(VariableState.Wrong, $"'{Variable}' is {description}, which {Use.Purpose} cannot be{advice}");
        }

        if ((value.Type & Use.Unsupported) != 0 || Use.IsOtherList(value))
        {
            return new VariableVerdict(VariableState.Unsupported);
        }

        // For inset-shadow, Tailwind writes the word inset in front of the variable, which cannot be there twice.
        var isOtherShadow = value.Type == CssTypes.Shadow && CssValue.ReadShadows(value.Text) is { } shadows &&
            (Root == "inset-shadow" ? shadows[0].IsInset : !CssValue.FitsShadow(Root, shadows));

        return isOtherShadow ? new VariableVerdict(VariableState.Wrong, $"'{Variable}' is a shadow of another kind, which cannot be used here") : default;
    }

    /// <summary>
    /// Whether a value can have one of the types, as far as the classes would confuse them without a type hint.
    /// </summary>
    private bool Fits(string text)
    {
        var isColor = TailwindCssColorParser.TryParse(text.Replace('_', ' ').Trim(), out _);

        return Use.Accepts switch
        {
            CssTypes.Color => isColor,
            CssTypes.Fonts => !isColor && !StartsWithNumber(text),
            CssTypes.Number => StartsWithNumber(text),
            _ => !isColor,
        };
    }

    private ModifierTarget ModifierTarget => Use.Accepts switch
    {
        CssTypes.Color => ModifierTarget.ColorOpacity,
        CssTypes.Shadow => Variable is null ? ModifierTarget.ShadowOpacity : ModifierTarget.Nothing,
        _ => Root == "text" ? ModifierTarget.LineHeight : ModifierTarget.None,
    };

    /// <summary>
    /// Finds what the modifier of a class without a variable is for: text-lg, shadow-md, bg-red-500 or bg-[#0af].
    /// </summary>
    private static ModifierTarget FindModifierTarget(string utility, ThemeVariables theme)
    {
        var bracket = utility.IndexOf("-[", StringComparison.Ordinal);
        var root = bracket > 0 ? utility[..bracket] : VariableUses.FindRoot(utility);

        if (root is null)
        {
            return ModifierTarget.None;
        }

        var name = utility[(root.Length + 1)..];
        var value = bracket > 0 && name.EndsWith(']') ? CssValue.Read(name[1..^1].Replace('_', ' ').Trim()) : default(CssValue?);

        return Has("length", "--text-") && root == "text" ? ModifierTarget.LineHeight
            : VariableUses.Find(root, string.Empty) is { Accepts: CssTypes.Shadow } && Has(string.Empty, $"--{root}-") ? ModifierTarget.ShadowOpacity
            : VariableUses.Find(root, "color") is { Accepts: CssTypes.Color } && (name is "transparent" or "current" or "inherit" || ThemeNamespace.All.Any(item => item.HintFor(root) == "color:" && item.IsFor(root) && Has("color", item.Prefix))) ? ModifierTarget.ColorOpacity
            : ModifierTarget.None;

        bool Has(string hint, string start) =>
            value is { } arbitrary ? VariableUses.Find(root, hint)?.Takes(arbitrary) == true : theme.TryGetValue(start + name, out _, out _);
    }

    private static bool StartsWithNumber(string text) => text.TrimStart('+', '-', '.') is { Length: > 0 } rest && rest[0] is >= '0' and <= '9';

    /// <summary>
    /// Only made when a class has a variable or a type hint.
    /// </summary>
    private static class Patterns
    {
        public static readonly Regex Reference = new(@"var\((?<name>--[A-Za-z0-9_\u0080-\uffff-]+)\)", RegexOptions.CultureInvariant);

        /// <summary>
        /// A type hint. The start of an address (avares://) is not one.
        /// </summary>
        public static readonly Regex Hint = new(@"\A(?<hint>[a-z-]+):(?!//)", RegexOptions.CultureInvariant);
    }
}

/// <summary>
/// What the modifier of a class is for.
/// </summary>
internal enum ModifierTarget
{
    /// <summary>
    /// There is no class with a modifier.
    /// </summary>
    None,

    /// <summary>
    /// The class can have one, but it changes nothing.
    /// </summary>
    Nothing,

    ColorOpacity,
    ShadowOpacity,
    LineHeight,
}
