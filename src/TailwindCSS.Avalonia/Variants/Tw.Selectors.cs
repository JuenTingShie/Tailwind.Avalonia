namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The pseudo-classes of CSS that have another name than their variant.
    /// </summary>
    private static readonly Dictionary<string, ElementCondition> PositionPseudoClasses = new(StringComparer.Ordinal)
    {
        ["first-child"] = ElementCondition.First,
        ["last-child"] = ElementCondition.Last,
        ["only-child"] = ElementCondition.Only,
    };

    private static readonly Dictionary<string, ConditionKind> PositionFunctions = new(StringComparer.Ordinal)
    {
        ["nth-child"] = ConditionKind.Nth,
        ["nth-last-child"] = ConditionKind.NthLast,
        ["nth-of-type"] = ConditionKind.NthOfType,
        ["nth-last-of-type"] = ConditionKind.NthLastOfType,
    };

    /// <summary>
    /// Parses a selector in brackets that asks something of one element: [&amp;.is-dragging], [&amp;:nth-child(3)], [Button]
    /// or [.a:not(.b)]. <see cref="TryStripSelectorForOthers"/> parses those about
    /// the elements inside.
    /// </summary>
    private static bool TryParseSelector(string text, out Condition condition)
    {
        condition = null!;

        if (!TryUnwrapArbitrary(text, out var selector) || !TryParseSelectorParts(selector, out var parts))
        {
            return false;
        }

        // Tailwind puts a selector without & into :is(), which also decides the order.
        var value = selector.StartsWith('&') ? selector : $"&:is({selector})";
        condition = new Condition(ConditionKind.Selector) { Value = value, Parts = parts };
        return true;
    }

    /// <summary>
    /// Strips a selector for the children ([&amp;>Button]) or everything inside ([&amp;_Button]) from a class. What stands
    /// behind the &amp; is about the element that has the class: [&amp;:hover_Button].
    /// </summary>
    /// <param name="token">
    /// The class.
    /// </param>
    /// <param name="conditions">
    /// What the selector asks for, in the order of the variants that say the same: group-hover:**:[Button]:.
    /// </param>
    /// <param name="rest">
    /// The class without the selector.
    /// </param>
    private static bool TryStripSelectorForOthers(string token, out Condition[] conditions, out string rest)
    {
        conditions = [];
        rest = string.Empty;
        var end = FindVariantEnd(token);

        if (end < 0 || end == token.Length - 1 || !TryUnwrapArbitrary(token[..end], out var selector) || !selector.StartsWith('&'))
        {
            return false;
        }

        var ownEnd = selector.AsSpan().IndexOfAny('_', '>');

        if (ownEnd < 0)
        {
            return false;
        }

        var related = selector[ownEnd..].TrimStart('_');
        var isChild = related.StartsWith('>');
        var other = isChild ? related[1..].TrimStart('_') : related;
        var kind = isChild ? ConditionKind.Children : ConditionKind.Descendants;
        Condition[] own = [];
        Condition[] parts = [];

        if ((ownEnd > 1 && !TryParseSelectorParts(selector[..ownEnd], out own)) ||
            (other != "*" && (other.StartsWith('&') || !TryParseSelectorParts(other, out parts))))
        {
            return false;
        }

        conditions =
        [
            .. own.Length == 0 ? [] : new[] { new Condition(ConditionKind.Selector) { Value = selector[..ownEnd], Parts = own } },
            new Condition(kind),
            new Condition(ConditionKind.Selector) { Value = selector, Parts = parts },
        ];
        rest = token[(end + 1)..];
        return true;
    }

    private static bool TryParseSelectorParts(string selector, out Condition[] parts)
    {
        var found = new List<Condition>();
        parts = [];
        var index = selector.StartsWith('&') ? 1 : 0;

        while (index < selector.Length)
        {
            var symbol = selector[index];
            var isType = found.Count == 0 && index == 0 && char.IsAsciiLetterUpper(symbol);
            var nameStart = isType ? index : index + 1;
            var end = nameStart;

            if (symbol == '[')
            {
                end = selector.IndexOf(']', index) + 1;

                if (end == 0 || !TryParseAttribute(selector[index..end], out var attribute))
                {
                    return false;
                }

                found.Add(attribute);
                index = end;
                continue;
            }

            while (end < selector.Length && (char.IsLetterOrDigit(selector[end]) || selector[end] == '-'))
            {
                end++;
            }

            var name = selector[nameStart..end];
            string? argument = null;

            if (symbol == ':' && end < selector.Length && selector[end] == '(')
            {
                var close = FindClosingParenthesis(selector, end);

                if (close < 0)
                {
                    return false;
                }

                argument = selector[(end + 1)..close];
                end = close + 1;
            }

            if (name.Length == 0 || ParseSelectorPart(isType ? null : symbol, name, argument) is not { } part)
            {
                return false;
            }

            found.Add(part);
            index = end;
        }

        parts = [.. found];
        return found.Count > 0;
    }

    private static Condition? ParseSelectorPart(char? symbol, string name, string? argument)
    {
        switch (symbol)
        {
            case null:
                return new Condition(ConditionKind.Type) { Value = name };

            case '.':
                return new Condition(ConditionKind.StyleClass) { Value = name };

            case '#':
                return new Condition(ConditionKind.Name) { Value = name };

            case ':' when argument is null:
                // A name that is not from CSS is a pseudo-class of Avalonia, such as :selected.
                return StateVariants.TryGetValue(name, out var state) || PositionPseudoClasses.TryGetValue(name, out state)
                    ? new Condition(ConditionKind.Element) { State = state }
                    : new Condition(ConditionKind.StyleClass) { Value = ":" + name };

            case ':' when name == "not":
                return TryParseSelectorParts(argument!, out var parts)
                    ? new Condition(ConditionKind.Not) { Inner = new Condition(ConditionKind.Selector) { Value = argument!, Parts = parts } }
                    : null;

            case ':' when PositionFunctions.TryGetValue(name, out var kind) && TryParseSteps(argument!, out var step, out var offset):
                return new Condition(kind) { Value = argument!, Step = step, Offset = offset };

            default:
                return null;
        }
    }

    // [data-active] and [aria-selected=true] are the attributes that something in Avalonia stands for.
    private static bool TryParseAttribute(string attribute, out Condition condition)
    {
        condition = null!;

        if (TryStripPrefix(attribute, "[data-", out var data))
        {
            return TryParseData("[" + data, out condition);
        }

        return TryStripPrefix(attribute, "[aria-", out var aria) &&
            aria.Replace("\"", string.Empty).Replace("'", string.Empty) is var state &&
            state.EndsWith("=true]", StringComparison.Ordinal) &&
            TryParseVariant("aria-" + state[..^"=true]".Length], out condition);
    }

    private static int FindClosingParenthesis(string text, int open)
    {
        var depth = 0;

        for (var index = open; index < text.Length; index++)
        {
            depth += text[index] switch
            {
                '(' => 1,
                ')' => -1,
                _ => 0,
            };

            if (depth == 0)
            {
                return index;
            }
        }

        return -1;
    }
}
