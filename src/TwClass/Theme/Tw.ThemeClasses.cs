using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The start of what a class becomes when the theme has taken its variable away: no class at all.
    /// </summary>
    private const string RemovedClass = "? ";

    /// <summary>
    /// Between a font size or a font and the classes for the variables that belong to it.
    /// </summary>
    private const char PartSeparator = '\n';

    /// <summary>
    /// The start of the part of a font that has its variations, which no class has.
    /// </summary>
    private const string VariationsStart = "variations ";

    /// <summary>
    /// Finds what a class without a variable means in a theme that changes more than colors and plain lengths: rounded-card
    /// becomes rounded-(--radius-card). Null for a class that stays as it is.
    /// </summary>
    private static VariableResult? ResolveThemeClass(string utility)
    {
        var slash = ClassOrder.IndexOfModifier(utility);
        var modifier = slash < 0 ? string.Empty : utility[slash..];

        // Only a color has an opacity. In w-1/2, the slash belongs to the value.
        if (ThemeClass.Find(slash < 0 ? utility : utility[..slash], ThemeVariables.Current, isColor: slash >= 0) is not { } found)
        {
            return slash < 0 ? null : ResolveSizeWithLineHeight(utility[..slash], modifier[1..]);
        }

        var theme = ThemeVariables.Current;
        return theme.IsRemoved(found.Variable) ? new VariableResult(RemovedClass + utility)
            : found is { Root: "text", Hint: "length:" } ? ResolveFontSize(found)
            : found.Hint == "family-name:" ? ResolveFont(utility, found)
            : !theme.IsChanged(found.Variable) && !found.IsColorInsteadOfRemoved(theme) ? null
            : found.Steps is { } steps ? ResolveStep(found.Root, steps)
            : found.Use.Accepts == CssTypes.Shadow ? ResolveShadow(found, modifier)
            : new VariableResult($"{(found.IsNegative ? "-" : string.Empty)}{found.Root}-({found.Hint}{found.Variable}){modifier}");
    }

    /// <summary>
    /// Finds a font size with the line height, letter spacing and font weight that belong to it. Null when the theme changes
    /// none of them.
    /// </summary>
    private static VariableResult? ResolveFontSize(ThemeClass found) =>
        found.IsChanged(ThemeVariables.Current) ? AddParts(ResolveValue($"text-(length:{found.Variable})")!.Value, found.Variable) : null;

    /// <summary>
    /// Finds a font with the features and variations that belong to it. Null when it is one of the default theme.
    /// </summary>
    private static VariableResult? ResolveFont(string utility, ThemeClass found)
    {
        var theme = ThemeVariables.Current;
        return !found.IsChanged(theme) ? null
            : AddParts(theme.IsChanged(found.Variable) ? ResolveValue($"font-(family-name:{found.Variable})")!.Value : new VariableResult(utility), found.Variable);
    }

    /// <summary>
    /// Finds a shadow of the theme. Unlike in shadow-(--name), Tailwind sees the colors in it, so that a color class and an
    /// opacity change them.
    /// </summary>
    private static VariableResult ResolveShadow(ThemeClass found, string modifier)
    {
        var theme = ThemeVariables.Current;

        if (theme.IsWrong(found.Variable) || !theme.TryGetValue(found.Variable, out var value, out _))
        {
            return ResolveValue($"{found.Root}-({found.Variable})")!.Value;
        }

        if (value.Type != CssTypes.Shadow)
        {
            return new VariableResult(found.Root + "-none");
        }

        var result = new VariableResult($"{found.Root}-[{VariableClass.WithoutSpaces(value.Text)}]{ThemeShadow}{theme.FixedLayersOf(found.Variable)}");
        return modifier.Length == 0 ? result : ResolveModifier(result, modifier[1..]) ?? new VariableResult(result.Utility + modifier);
    }

    /// <summary>
    /// Adds the classes for the variables that belong to one. The theme has already reported what is wrong with those.
    /// </summary>
    private static VariableResult AddParts(VariableResult main, string variable)
    {
        var theme = ThemeVariables.Current;
        var utilities = new List<string> { main.Utility };

        foreach (var part in ThemeNamespace.PartsOf(variable))
        {
            var name = variable + part.Suffix;

            if (!theme.Contains(name))
            {
                continue;
            }

            if (part.Root is not null)
            {
                utilities.Add(ResolveValue($"{part.Root}-({name})")!.Value.Utility);
            }
            else if (!theme.IsWrong(name) && theme.TryGetValue(name, out var variations, out _))
            {
                utilities.Add(VariationsStart + variations.Text);
            }
        }

        return main with { Utility = string.Join(PartSeparator, utilities) };
    }

    /// <summary>
    /// Finds what a number means when --spacing is not a plain length: p-4 is p-[4em] when it is 1em.
    /// </summary>
    private static VariableResult ResolveStep(string root, double steps)
    {
        var use = VariableUses.Find(root, string.Empty)!;

        // Tailwind writes 0px for 0 and the variable itself for 1.
        if (steps is 0 or 1)
        {
            return new VariableResult(steps == 0 ? $"{use.Prefix}[0px]" : $"{root}-({ThemeNamespace.SpacingUnit})");
        }

        if (!ThemeVariables.Current.TryGetValue(ThemeNamespace.SpacingUnit, out var unit, out var problem))
        {
            return new VariableResult(use.Missing, problem);
        }

        return ThemeClass.Multiply(use, unit, steps) is { } length
            ? new VariableResult($"{use.Prefix}[{KeepHint(use, length.Text)}{VariableClass.WithoutSpaces(length.Text)}]")
            : new VariableResult(
                use.Wrong,
                $"'{ThemeNamespace.SpacingUnit}' is {(unit.Text == "0" ? "0 without a unit" : unit.Type == CssTypes.Length ? $"'{unit.Text}'" : unit.Description)}, which {use.Purpose} cannot be");
    }

    /// <summary>
    /// Finds a font size with a line height after the slash: a --leading-* variable or a step. Null when the theme changes
    /// neither. As in Tailwind, the variables that belong to the size do not count then.
    /// </summary>
    private static VariableResult? ResolveSizeWithLineHeight(string name, string modifier)
    {
        var theme = ThemeVariables.Current;

        if (modifier.Length == 0 || !name.StartsWith("text-", StringComparison.Ordinal))
        {
            return null;
        }

        var size = ThemeClass.Find(name, theme)?.Variable;
        var height = ThemeClass.Find("leading-" + modifier, theme) is { } found && (found.Steps is not null || found.Variable.StartsWith(ThemeNamespace.Leading, StringComparison.Ordinal)) ? found : (ThemeClass?)null;

        if ((size is not null && theme.IsRemoved(size)) || (height is { } line && theme.IsRemoved(line.Variable)))
        {
            return new VariableResult($"{RemovedClass}{name}/{modifier}");
        }

        var isSizeChanged = size is not null && theme.IsChanged(size);

        if (height is not { } known || !theme.IsChanged(known.Variable))
        {
            return isSizeChanged ? new VariableResult($"text-(length:{size})/{modifier}") : null;
        }

        if ((isSizeChanged ? ResolveValue($"text-(length:{size})") : ResolveValue(name)) is not { } main || !TryParseFontSizeUtility(main.Utility, out _))
        {
            return null;
        }

        var result = known.Steps is { } steps ? ResolveStep(known.Root, steps) : new VariableResult($"leading-({known.Variable})");
        result = result.Problem is null ? ResolveValue(result.Utility)!.Value : result;
        return new VariableResult(
            main.Utility + (TryStripPrefix(result.Utility, "leading-", out var value) ? "/" + value : InheritedModifier),
            main.Problem ?? result.Problem);
    }
}
