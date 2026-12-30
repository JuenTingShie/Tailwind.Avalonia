using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The start of what a class becomes when the theme has taken its variable away: no class at all.
    /// </summary>
    private const string RemovedClass = "? ";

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
            return slash < 0 ? null : ResolveStepAfterSlash(utility[..slash], modifier[1..]);
        }

        var theme = ThemeVariables.Current;
        return theme.IsRemoved(found.Variable) ? new VariableResult(RemovedClass + utility)
            : !theme.IsChanged(found.Variable) ? null
            : found.Steps is { } steps ? ResolveStep(found.Root, steps)
            : new VariableResult($"{(found.IsNegative ? "-" : string.Empty)}{found.Root}-({found.Hint}{found.Variable}){modifier}");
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
            ? new VariableResult($"{use.Prefix}[{length.Text}]")
            : new VariableResult(
                use.Wrong,
                $"'{ThemeNamespace.SpacingUnit}' is {(unit.Text == "0" ? "0 without a unit" : unit.Type == CssTypes.Length ? $"'{unit.Text}'" : unit.Description)}, which {use.Purpose} cannot be");
    }

    /// <summary>
    /// Finds the line height in text-sm/6, which is a step too.
    /// </summary>
    private static VariableResult? ResolveStepAfterSlash(string name, string modifier)
    {
        if (modifier.Length == 0 || !name.StartsWith("text-", StringComparison.Ordinal) ||
            !ThemeVariables.Current.IsChanged(ThemeNamespace.SpacingUnit) || !ThemeClass.IsStep(modifier, out var steps) ||
            ResolveValue(name) is not { } size || !TryParseFontSizeUtility(size.Utility, out _))
        {
            return null;
        }

        var height = ResolveStep("leading", steps);
        var result = height.Problem is null ? ResolveValue(height.Utility)!.Value : height;
        return new VariableResult(
            size.Utility + (TryStripPrefix(result.Utility, "leading-", out var value) ? "/" + value : InheritedModifier),
            size.Problem ?? result.Problem);
    }
}
