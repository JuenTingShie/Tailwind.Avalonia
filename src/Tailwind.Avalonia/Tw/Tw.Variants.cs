using Avalonia.Media;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The states a variant can ask for. A stacked variant (hover:focus:) asks for several at once.
    /// </summary>
    /// <remarks>
    /// The bits follow the order in which Tailwind v4.3 registers its variants (packages/tailwindcss/src/variants.ts).
    /// Tailwind sorts rules by this mask before anything else, so comparing two values as numbers tells which one wins.
    /// </remarks>
    [Flags]
    private enum Conditions
    {
        None = 0,
        First = 1 << 0,
        Last = 1 << 1,
        Odd = 1 << 2,
        Even = 1 << 3,
        Checked = 1 << 4,
        Hover = 1 << 5,
        Focus = 1 << 6,
        FocusVisible = 1 << 7,
        Active = 1 << 8,
        Disabled = 1 << 9,
        Dark = 1 << 10,
    }

    private const Conditions StructuralConditions = Conditions.First | Conditions.Last | Conditions.Odd | Conditions.Even;

    private static readonly (string Prefix, Conditions Condition)[] VariantPrefixes =
    [
        ("first:", Conditions.First),
        ("last:", Conditions.Last),
        ("odd:", Conditions.Odd),
        ("even:", Conditions.Even),
        ("checked:", Conditions.Checked),
        ("hover:", Conditions.Hover),
        ("focus:", Conditions.Focus),
        ("focus-visible:", Conditions.FocusVisible),
        ("active:", Conditions.Active),
        ("disabled:", Conditions.Disabled),
        ("dark:", Conditions.Dark),
    ];

    private static readonly (string PseudoClass, Conditions Condition)[] PseudoClassConditions =
    [
        (":checked", Conditions.Checked),
        (":pointerover", Conditions.Hover),
        (":focus", Conditions.Focus),
        (":focus-visible", Conditions.FocusVisible),
        (":pressed", Conditions.Active),
        (":disabled", Conditions.Disabled),
    ];

    /// <summary>
    /// One class: the token as written, the utility without its variants, and the states it needs.
    /// </summary>
    private readonly record struct ClassToken(string Raw, string Utility, Conditions Conditions);

    /// <summary>
    /// Splits a class list and sorts it into layers: classes without a variant first, then by variant order. Classes
    /// in the same layer keep the order in which they are written. Only sr-only and not-sr-only go first in theirs, as in
    /// Tailwind, so that padding, margin and size classes add to not-sr-only wherever they are written.
    /// </summary>
    private static ClassToken[] ParseClassList(string? classList)
    {
        if (string.IsNullOrWhiteSpace(classList))
        {
            return [];
        }

        var tokens = classList.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(ParseVariants).ToArray();

        return Array.TrueForAll(tokens, static token => token.Conditions == Conditions.None && !IsScreenReaderToken(token))
            ? tokens
            : tokens.OrderBy(static token => token.Conditions).ThenByDescending(IsScreenReaderToken).ToArray();
    }

    private static bool IsScreenReaderToken(ClassToken token) => token.Utility is SrOnly or NotSrOnly;

    private static ClassToken ParseVariants(string token)
    {
        var utility = token;
        var conditions = Conditions.None;

        while (TryStripVariant(utility, out var condition, out var rest))
        {
            conditions |= condition;
            utility = rest;
        }

        return new ClassToken(token, utility, conditions);
    }

    private static bool TryStripVariant(string token, out Conditions condition, out string rest)
    {
        foreach (var (prefix, candidate) in VariantPrefixes)
        {
            if (TryStripPrefix(token, prefix, out rest))
            {
                condition = candidate;
                return true;
            }
        }

        condition = Conditions.None;
        rest = string.Empty;
        return false;
    }

    private static bool TryParsePseudoElementBrush(string token, out string propertyName, out IBrush brush)
    {
        propertyName = string.Empty;
        brush = null!;

        var isPlaceholder = token.StartsWith("placeholder:", StringComparison.Ordinal);
        var isSelection = token.StartsWith("selection:", StringComparison.Ordinal);

        if (!isPlaceholder && !isSelection)
        {
            return false;
        }

        var remainder = token[(token.IndexOf(':') + 1)..];

        if (!TryParseBrushUtility(remainder, out var utility))
        {
            return false;
        }

        var property = (isPlaceholder, utility.Target) switch
        {
            (true, BrushTarget.Foreground) => "PlaceholderForeground",
            (false, BrushTarget.Background) => "SelectionBrush",
            (false, BrushTarget.Foreground) => "SelectionForegroundBrush",
            _ => null,
        };

        if (property is null)
        {
            return false;
        }

        propertyName = property;
        brush = utility.Brush;
        return true;
    }
}
