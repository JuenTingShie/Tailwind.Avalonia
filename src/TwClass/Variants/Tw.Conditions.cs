using System.Globalization;
using Avalonia;
using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// A state of one element, in the order in which Tailwind v4.3 registers its variants
    /// (packages/tailwindcss/src/variants.ts).
    /// </summary>
    private enum ElementCondition
    {
        First,
        Last,
        Only,
        Odd,
        Even,
        FirstOfType,
        LastOfType,
        OnlyOfType,
        Visited,
        Open,
        Default,
        Checked,
        Indeterminate,
        PlaceholderShown,
        Optional,
        Required,
        Valid,
        Invalid,
        InRange,
        OutOfRange,
        ReadOnly,
        Empty,
        FocusWithin,
        Hover,
        Focus,
        FocusVisible,
        Active,
        Enabled,
        Disabled,
    }

    /// <summary>
    /// What a variant looks at, in the order in which Tailwind registers its variants.
    /// </summary>
    private enum ConditionKind
    {
        /// <summary>
        /// Always holds. Marks a class that an element got from the * of its parent.
        /// </summary>
        Children,

        /// <summary>
        /// Always holds. Marks a class that an element got from the ** of an element around it.
        /// </summary>
        Descendants,

        /// <summary>
        /// The opposite of the inner condition.
        /// </summary>
        Not,

        /// <summary>
        /// The inner condition on an element around this one that has the class group.
        /// </summary>
        Group,

        /// <summary>
        /// The inner condition on an earlier sibling that has the class peer.
        /// </summary>
        Peer,

        /// <summary>
        /// A state of the element itself.
        /// </summary>
        Element,

        /// <summary>
        /// The inner condition on any element around this one.
        /// </summary>
        In,

        /// <summary>
        /// The inner condition on any element inside this one.
        /// </summary>
        Has,

        /// <summary>
        /// A state for assistive technology.
        /// </summary>
        Aria,

        /// <summary>
        /// A style class that stands for a data attribute.
        /// </summary>
        Data,
        Nth,
        NthLast,
        NthOfType,
        NthLastOfType,
        HighContrast,
        MaxWidth,
        MinWidth,
        ContainerMaxWidth,
        ContainerMinWidth,
        Portrait,
        Landscape,
        LeftToRight,
        RightToLeft,
        Dark,

        /// <summary>
        /// The element is not on screen yet.
        /// </summary>
        Starting,

        /// <summary>
        /// Everything that an arbitrary selector asks of one element.
        /// </summary>
        Selector,

        /// <summary>
        /// A style class, only inside a selector.
        /// </summary>
        StyleClass,

        /// <summary>
        /// A type of control, only inside a selector.
        /// </summary>
        Type,

        /// <summary>
        /// The Name of an element, only inside a selector.
        /// </summary>
        Name,
    }

    /// <summary>
    /// The weight of a selector in CSS, the heaviest part first.
    /// </summary>
    private readonly record struct Specificity(int Names, int Classes, int Types) : IComparable<Specificity>
    {
        public static Specificity operator +(Specificity left, Specificity right) =>
            new(left.Names + right.Names, left.Classes + right.Classes, left.Types + right.Types);

        public int CompareTo(Specificity other) =>
            (Names, Classes, Types).CompareTo((other.Names, other.Classes, other.Types));
    }

    /// <summary>
    /// One thing a variant asks for: a state of this or a related element, a size of the window or a dark theme.
    /// </summary>
    private sealed record Condition(ConditionKind Kind) : IComparable<Condition>
    {
        public ElementCondition State { get; init; }

        public double Width { get; init; }

        /// <summary>
        /// What to look for on the element: the class of a named group (group/item), a style class, a type or a name, also
        /// that of a container.
        /// For <see cref="ConditionKind.Has"/>, a > means only the direct children.
        /// </summary>
        public string Marker { get; init; } = string.Empty;

        /// <summary>
        /// The value as written (3 in nth-3, [2n+1] in nth-[2n+1]), which decides the order.
        /// </summary>
        public string Value { get; init; } = string.Empty;

        /// <summary>
        /// The positions that nth-* asks for: Step * n + Offset, for every n from 0.
        /// </summary>
        public int Step { get; init; }

        public int Offset { get; init; }

        /// <summary>
        /// What not-*, group-*, peer-*, in-* and has-* ask for.
        /// </summary>
        public Condition? Inner { get; init; }

        /// <summary>
        /// The parts of a <see cref="ConditionKind.Selector"/>. They follow from its <see cref="Value"/>.
        /// </summary>
        public Condition[] Parts { get; init; } = [];

        /// <summary>
        /// The element to look at when it is not the one that has the class: the parent, for hover in hover:*:p-4.
        /// </summary>
        public StyledElement? Source { get; init; }

        /// <summary>
        /// Whether this is a media query in CSS and not a pseudo-class.
        /// </summary>
        public bool IsMedia => Kind switch
        {
            ConditionKind.Not => Inner!.IsMedia,
            ConditionKind.HighContrast or ConditionKind.MaxWidth or ConditionKind.MinWidth or ConditionKind.ContainerMaxWidth or
                ConditionKind.ContainerMinWidth or ConditionKind.Portrait or ConditionKind.Landscape or ConditionKind.Dark or ConditionKind.Starting => true,
            _ => false,
        };

        /// <summary>
        /// Whether this is the width of a container. Its name is the <see cref="Marker"/>.
        /// </summary>
        public bool IsAboutContainer => Kind is ConditionKind.ContainerMaxWidth or ConditionKind.ContainerMinWidth;

        /// <summary>
        /// The name of the container that this is about, or empty.
        /// </summary>
        public string ContainerName => Inner?.ContainerName ?? (IsAboutContainer ? Marker : string.Empty);

        /// <summary>
        /// Whether this is something that happens to an element, such as hover. The others only select another set of base
        /// classes.
        /// </summary>
        public bool IsState => Kind switch
        {
            ConditionKind.Not => Inner!.IsState,
            ConditionKind.Children or ConditionKind.Descendants or ConditionKind.LeftToRight or ConditionKind.RightToLeft => false,
            _ => !IsMedia,
        };

        /// <summary>
        /// What the condition adds to the selector that Tailwind writes for it. Some are wrapped in :where(), which weighs
        /// nothing.
        /// </summary>
        public Specificity Specificity => Kind switch
        {
            ConditionKind.Not or ConditionKind.Group or ConditionKind.Peer or ConditionKind.Has => Inner!.Specificity,
            ConditionKind.Selector => Parts.Aggregate(default(Specificity), static (sum, part) => sum + part.Specificity),
            ConditionKind.Type => new Specificity(0, 0, 1),
            ConditionKind.Name => new Specificity(1, 0, 0),
            ConditionKind.In => default,
            _ => IsState ? new Specificity(0, 1, 0) : default,
        };

        public int CompareTo(Condition? other)
        {
            if (other is null)
            {
                return 1;
            }

            if (Kind != other.Kind)
            {
                return Kind.CompareTo(other.Kind);
            }

            // The narrower range wins: md: over sm:, and max-sm: over max-md:.
            var order = Kind switch
            {
                ConditionKind.MaxWidth or ConditionKind.ContainerMaxWidth => other.Width.CompareTo(Width),
                ConditionKind.MinWidth or ConditionKind.ContainerMinWidth => Width.CompareTo(other.Width),
                ConditionKind.Element => State.CompareTo(other.State),
                _ when Inner is not null => Inner.CompareTo(other.Inner),
                _ => CompareValues(Value, other.Value),
            };

            if (order != 0)
            {
                return order;
            }

            // The name of a container only counts when everything else in the class is the same.
            return IsAboutContainer ? 0 : string.CompareOrdinal(Marker, other.Marker);
        }

        public bool Equals(Condition? other) => other is not null && Source == other.Source && Marker == other.Marker && CompareTo(other) == 0 &&
            Inner == other.Inner;

        public override int GetHashCode() => HashCode.Combine(Kind, State, Width, Marker, Value, Inner, Source);

        // Values in brackets come after the others.
        private static int CompareValues(string value, string other)
        {
            var isArbitrary = value.StartsWith('[');
            return isArbitrary != other.StartsWith('[') ? isArbitrary.CompareTo(!isArbitrary) : string.CompareOrdinal(value, other);
        }
    }

    private static readonly Dictionary<string, ElementCondition> StateVariants = new(StringComparer.Ordinal)
    {
        ["first"] = ElementCondition.First,
        ["last"] = ElementCondition.Last,
        ["only"] = ElementCondition.Only,
        ["odd"] = ElementCondition.Odd,
        ["even"] = ElementCondition.Even,
        ["first-of-type"] = ElementCondition.FirstOfType,
        ["last-of-type"] = ElementCondition.LastOfType,
        ["only-of-type"] = ElementCondition.OnlyOfType,
        ["visited"] = ElementCondition.Visited,
        ["open"] = ElementCondition.Open,
        ["default"] = ElementCondition.Default,
        ["checked"] = ElementCondition.Checked,
        ["indeterminate"] = ElementCondition.Indeterminate,
        ["placeholder-shown"] = ElementCondition.PlaceholderShown,
        ["optional"] = ElementCondition.Optional,
        ["required"] = ElementCondition.Required,
        ["valid"] = ElementCondition.Valid,
        ["invalid"] = ElementCondition.Invalid,
        ["in-range"] = ElementCondition.InRange,
        ["out-of-range"] = ElementCondition.OutOfRange,
        ["read-only"] = ElementCondition.ReadOnly,
        ["empty"] = ElementCondition.Empty,
        ["focus-within"] = ElementCondition.FocusWithin,
        ["hover"] = ElementCondition.Hover,
        ["focus"] = ElementCondition.Focus,
        ["focus-visible"] = ElementCondition.FocusVisible,
        ["active"] = ElementCondition.Active,
        ["enabled"] = ElementCondition.Enabled,
        ["disabled"] = ElementCondition.Disabled,
    };

    /// <summary>
    /// Variants without a value that are not a state of an element.
    /// </summary>
    private static readonly Dictionary<string, ConditionKind> PlainVariants = new(StringComparer.Ordinal)
    {
        ["*"] = ConditionKind.Children,
        ["**"] = ConditionKind.Descendants,
        ["contrast-more"] = ConditionKind.HighContrast,
        ["portrait"] = ConditionKind.Portrait,
        ["landscape"] = ConditionKind.Landscape,
        ["ltr"] = ConditionKind.LeftToRight,
        ["rtl"] = ConditionKind.RightToLeft,
        ["dark"] = ConditionKind.Dark,
        ["starting"] = ConditionKind.Starting,
    };

    /// <summary>
    /// The longer prefixes first, because nth- is the start of the others.
    /// </summary>
    private static readonly (string Prefix, ConditionKind Kind)[] PositionVariants =
    [
        ("nth-last-of-type-", ConditionKind.NthLastOfType),
        ("nth-of-type-", ConditionKind.NthOfType),
        ("nth-last-", ConditionKind.NthLast),
        ("nth-", ConditionKind.Nth),
    ];

    /// <summary>
    /// The aria-* variants that something in Avalonia matches. For aria-busy there is nothing.
    /// </summary>
    private static readonly HashSet<string> AriaStates =
        new(StringComparer.Ordinal) { "checked", "disabled", "expanded", "hidden", "pressed", "readonly", "required", "selected" };

    private static bool TryParseVariant(string name, out Condition condition)
    {
        condition = null!;

        if (StateVariants.TryGetValue(name, out var state))
        {
            condition = new Condition(ConditionKind.Element) { State = state };
        }
        else if (PlainVariants.TryGetValue(name, out var kind))
        {
            condition = new Condition(kind);
        }
        else if (name is ['[', .., ']'])
        {
            return TryParseSelector(name, out condition);
        }
        else if (TryStripPrefix(name, "not-", out var rest))
        {
            return TryParseInner(rest, ConditionKind.Not, string.Empty, out condition);
        }
        else if (TryStripPrefix(name, "in-", out rest))
        {
            return TryParseInner(rest, ConditionKind.In, string.Empty, out condition);
        }
        else if (TryStripPrefix(name, "has-", out rest))
        {
            return TryStripPrefix(rest, "[>", out var child)
                ? TryParseInner("[" + child.TrimStart('_'), ConditionKind.Has, ">", out condition)
                : TryParseInner(rest, ConditionKind.Has, string.Empty, out condition);
        }
        else if (TryStripPrefix(name, GroupMarker + "-", out rest))
        {
            return TryParseNamedInner(rest, ConditionKind.Group, GroupMarker, out condition);
        }
        else if (TryStripPrefix(name, PeerMarker + "-", out rest))
        {
            return TryParseNamedInner(rest, ConditionKind.Peer, PeerMarker, out condition);
        }
        else if (name.StartsWith('@'))
        {
            return TryParseContainerSize(name[1..], out condition);
        }
        else if (TryStripPrefix(name, "aria-", out rest))
        {
            condition = new Condition(ConditionKind.Aria) { Value = rest };
            return AriaStates.Contains(rest);
        }
        else if (TryStripPrefix(name, "data-", out rest))
        {
            return TryParseData(rest, out condition);
        }
        else
        {
            return TryParsePosition(name, out condition) || TryParseBreakpoint(name, out condition);
        }

        return true;
    }

    /// <summary>
    /// Parses what follows not-, in-, has-, group- or peer-.
    /// </summary>
    private static bool TryParseInner(string name, ConditionKind kind, string marker, out Condition condition)
    {
        condition = null!;

        if (!TryParseVariant(name, out var inner))
        {
            return false;
        }

        // Tailwind has no not-not-hover: or group-not-hover: either, because its hover is a media query as well.
        var isSupported = kind == ConditionKind.Not
            ? inner.Kind is not (ConditionKind.Children or ConditionKind.Descendants or ConditionKind.Starting) && !IsNotHover(inner)
            : !inner.IsMedia && !IsNotHover(inner) && !LooksForMarker(inner) &&
                inner.Kind is not (ConditionKind.Children or ConditionKind.Descendants);

        condition = new Condition(kind) { Inner = inner, Marker = marker };
        return isSupported;
    }

    private static bool IsNotHover(Condition condition) =>
        condition.Kind == ConditionKind.Not
            ? EndsInHover(condition.Inner!)
            : condition.Inner is { } inner && IsNotHover(inner);

    private static bool EndsInHover(Condition condition) =>
        condition is { Kind: ConditionKind.Element, State: ElementCondition.Hover } ||
        (condition.Inner is { } inner && EndsInHover(inner));

    // A group of a group is not supported. Which elements have to look again when a marker changes would be hard to tell.
    private static bool LooksForMarker(Condition condition) =>
        condition.Kind is ConditionKind.Group or ConditionKind.Peer || (condition.Inner is { } inner && LooksForMarker(inner));

    /// <summary>
    /// Parses what follows group- or peer-, which can end in a name: hover/item, data-active/item.
    /// </summary>
    private static bool TryParseNamedInner(string text, ConditionKind kind, string marker, out Condition condition)
    {
        condition = null!;
        return TrySplitName(text, out var inner, out var name) &&
            TryParseInner(inner, kind, name.Length == 0 ? marker : marker + "/" + name, out condition);
    }

    /// <summary>
    /// Parses active in data-active, or [size=large] in data-[size=large]. The marker is the style class to look for.
    /// </summary>
    private static bool TryParseData(string value, out Condition condition)
    {
        var isArbitrary = TryUnwrapArbitrary(value, out var content);
        var parts = (isArbitrary ? content : value).Split('=', 2);
        var expected = parts.Length < 2 ? null : parts[1] is [('\'' or '"') and var quote, .., var end] && end == quote ? parts[1][1..^1] : parts[1];

        condition = new Condition(ConditionKind.Data)
        {
            Marker = "data-" + parts[0] + (expected is null ? string.Empty : "=" + expected),
            Value = value,
        };

        // A style class has no spaces, and the other ways to compare ([size^=l]) are not supported. Without brackets,
        // Tailwind only takes letters and digits of ASCII.
        return parts[0].Length > 0 && parts[0].All(character => IsLetterOrDigit(character, isArbitrary) || character is '-' or '_') &&
            (isArbitrary || parts.Length == 1) && expected is not "" && expected?.AsSpan().IndexOfAny('_', '[', ']') is null or < 0;
    }

    private static bool IsLetterOrDigit(char character, bool isAnyLanguage) =>
        isAnyLanguage ? char.IsLetterOrDigit(character) : char.IsAsciiLetterOrDigit(character);

    private static bool TryParsePosition(string name, out Condition condition)
    {
        condition = null!;

        foreach (var (prefix, kind) in PositionVariants)
        {
            if (TryStripPrefix(name, prefix, out var value))
            {
                var isArbitrary = TryUnwrapArbitrary(value, out var content);
                var isKnown = TryParseSteps(isArbitrary ? content : value, out var step, out var offset);
                condition = new Condition(kind) { Value = value, Step = step, Offset = offset };
                return isKnown && (isArbitrary || (step == 0 && offset.ToString(CultureInfo.InvariantCulture) == value && offset >= 0));
            }
        }

        return false;
    }

    /// <summary>
    /// Parses the positions of :nth-child(): 3, odd, even, 2n+1 or -n+3.
    /// </summary>
    private static bool TryParseSteps(string text, out int step, out int offset)
    {
        var steps = text.Replace("_", string.Empty).Replace(" ", string.Empty).ToLowerInvariant();
        (step, offset) = (2, steps == "odd" ? 1 : 0);

        if (steps is "odd" or "even")
        {
            return true;
        }

        var end = steps.IndexOf('n');
        step = 0;

        if (end >= 0)
        {
            var factor = steps[..end];

            if (factor is "" or "+" or "-")
            {
                step = factor == "-" ? -1 : 1;
            }
            else if (!TryParseInteger(factor, out step))
            {
                return false;
            }

            if (end == steps.Length - 1)
            {
                return true;
            }

            // 2n1 is missing a sign.
            if (steps[end + 1] is not ('+' or '-'))
            {
                return false;
            }
        }

        return TryParseInteger(steps[(end + 1)..], out offset);
    }

    private static bool TryParseInteger(string text, out int value) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

    /// <summary>
    /// Whether nth-* asks for this position, counted from 1.
    /// </summary>
    private static bool IsAt(Condition condition, int position)
    {
        var distance = position - condition.Offset;
        return condition.Step == 0 ? distance == 0 : distance % condition.Step == 0 && distance / condition.Step >= 0;
    }

    private static bool TryParseBreakpoint(string name, out Condition condition)
    {
        var isMax = TryStripPrefix(name, "max-", out var value);
        var isRange = isMax || TryStripPrefix(name, "min-", out value);
        var isKnown = ThemeVariables.Current.Breakpoints.TryGetValue(isRange ? value : name, out var width) ||
            (isRange && TryParseArbitraryDouble(value, out width));

        condition = new Condition(isMax ? ConditionKind.MaxWidth : ConditionKind.MinWidth) { Width = width };
        return isKnown;
    }

    /// <summary>
    /// Parses what follows the @: md, min-md, max-md, [475px], min-[475px], and all of them with a name (md/main).
    /// </summary>
    private static bool TryParseContainerSize(string text, out Condition condition)
    {
        condition = null!;

        if (!TrySplitName(text, out var size, out var container))
        {
            return false;
        }

        var isMax = TryStripPrefix(size, "max-", out var value);

        if (!isMax && !TryStripPrefix(size, "min-", out value))
        {
            value = size;
        }

        condition = new Condition(isMax ? ConditionKind.ContainerMaxWidth : ConditionKind.ContainerMinWidth)
        {
            Width = ThemeVariables.Current.Containers.TryGetValue(value, out var width) || TryParseArbitraryDouble(value, out width) ? width : 0,
            Marker = container,
        };
        return condition.Width > 0;
    }

    /// <summary>
    /// Splits the name of a group, peer or container from the rest: hover and item for hover/item. The name is empty when
    /// there is none.
    /// </summary>
    private static bool TrySplitName(string text, out string rest, out string name)
    {
        // A slash inside brackets belongs to the value.
        var nameStart = text.IndexOf('/', text.LastIndexOf(']') + 1);
        (rest, name) = nameStart < 0 ? (text, string.Empty) : (text[..nameStart], text[(nameStart + 1)..]);

        return nameStart < 0 || IsNamedValue(name);
    }

    /// <summary>
    /// Whether Tailwind takes the text as a name without brackets (IS_VALID_NAMED_VALUE in packages/tailwindcss/src/candidate.ts).
    /// </summary>
    private static bool IsNamedValue(string text) =>
        text.Length > 0 && text.All(static character => char.IsAsciiLetterOrDigit(character) || character is '_' or '.' or '%' or '-');
}
