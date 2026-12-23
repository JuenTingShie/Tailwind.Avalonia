using Avalonia.Media;

namespace Tailwind.Avalonia;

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
        Odd,
        Even,
        Checked,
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
        /// A state of an element around this one that has the class group.
        /// </summary>
        Group,

        /// <summary>
        /// A state of an earlier sibling that has the class peer.
        /// </summary>
        Peer,

        /// <summary>
        /// A state of the element itself.
        /// </summary>
        Element,
        MaxWidth,
        MinWidth,
        Dark,
    }

    /// <summary>
    /// One thing a variant asks for: a state of this or a related element, a width of the window or a dark theme. A named
    /// group or peer (group-hover/item) has the class it looks for as its marker (group/item).
    /// </summary>
    private readonly record struct Condition(
        ConditionKind Kind, ElementCondition State = default, double Width = 0, string Marker = "")
        : IComparable<Condition>
    {
        /// <summary>
        /// Whether this is a media query in CSS and not a pseudo-class.
        /// </summary>
        public bool IsMedia => Kind is ConditionKind.MaxWidth or ConditionKind.MinWidth or ConditionKind.Dark;

        public int CompareTo(Condition other)
        {
            if (Kind != other.Kind)
            {
                return Kind.CompareTo(other.Kind);
            }

            // The narrower range wins: md: over sm:, and max-sm: over max-md:.
            return Kind switch
            {
                ConditionKind.MaxWidth => other.Width.CompareTo(Width),
                ConditionKind.MinWidth => Width.CompareTo(other.Width),
                _ when State != other.State => State.CompareTo(other.State),
                _ => string.CompareOrdinal(Marker, other.Marker),
            };
        }
    }

    /// <summary>
    /// The variants and the important modifier of a class. Classes in the same layer override each other in the order in
    /// which they are written, and every class of a later layer overrides those of an earlier one.
    /// </summary>
    private sealed class ClassLayer : IComparable<ClassLayer>, IEquatable<ClassLayer>
    {
        public static readonly ClassLayer Base = new([], false);

        /// <summary>
        /// Without duplicates, and the last one of Tailwind's order first.
        /// </summary>
        private readonly Condition[] _conditions;

        /// <summary>
        /// The number of pseudo-classes in the selector. A media query adds nothing to it, so hover:p-8 wins over md:p-6
        /// and dark:p-6.
        /// </summary>
        private readonly int _specificity;

        public ClassLayer(IEnumerable<Condition> conditions, bool isImportant)
        {
            _conditions = conditions.Distinct().OrderDescending().ToArray();
            _specificity = _conditions.Count(static condition => !condition.IsMedia);
            IsImportant = isImportant;
        }

        public IReadOnlyList<Condition> Conditions => _conditions;

        public bool IsImportant { get; }

        public bool HoldsIn(IReadOnlySet<Condition> active) => Array.TrueForAll(_conditions, active.Contains);

        /// <summary>
        /// Orders layers as a browser orders the rules that Tailwind writes for them: by specificity, and then by their
        /// place in the style sheet. There Tailwind compares the last variant of each rule first and the next ones when
        /// those are the same.
        /// </summary>
        public int CompareTo(ClassLayer? other)
        {
            if (other is null)
            {
                return 1;
            }

            if (IsImportant != other.IsImportant)
            {
                return IsImportant.CompareTo(other.IsImportant);
            }

            return _specificity != other._specificity
                ? _specificity.CompareTo(other._specificity)
                : _conditions.AsSpan().SequenceCompareTo(other._conditions);
        }

        public bool Equals(ClassLayer? other) => CompareTo(other) == 0;

        public override bool Equals(object? obj) => Equals(obj as ClassLayer);

        public override int GetHashCode() => HashCode.Combine(IsImportant, _conditions.Length);
    }

    private static readonly Dictionary<string, ElementCondition> StateVariants = new(StringComparer.Ordinal)
    {
        ["first"] = ElementCondition.First,
        ["last"] = ElementCondition.Last,
        ["odd"] = ElementCondition.Odd,
        ["even"] = ElementCondition.Even,
        ["checked"] = ElementCondition.Checked,
        ["focus-within"] = ElementCondition.FocusWithin,
        ["hover"] = ElementCondition.Hover,
        ["focus"] = ElementCondition.Focus,
        ["focus-visible"] = ElementCondition.FocusVisible,
        ["active"] = ElementCondition.Active,
        ["enabled"] = ElementCondition.Enabled,
        ["disabled"] = ElementCondition.Disabled,
    };

    /// <summary>
    /// Tailwind's default breakpoints (40rem to 96rem) in pixels.
    /// </summary>
    private static readonly Dictionary<string, double> Breakpoints = new(StringComparer.Ordinal)
    {
        ["sm"] = 640,
        ["md"] = 768,
        ["lg"] = 1024,
        ["xl"] = 1280,
        ["2xl"] = 1536,
    };

    /// <summary>
    /// One class: the token as written, the utility without its variants and important modifier, and the layer it is in.
    /// </summary>
    private readonly record struct ClassToken(string Raw, string Utility, ClassLayer Layer);

    /// <summary>
    /// Splits a class list and sorts it into layers: classes without a variant first, then by variant order, then the
    /// important ones. Classes in the same layer keep the order in which they are written. Only sr-only and not-sr-only
    /// go first in theirs, as in Tailwind, so that padding, margin and size classes add to not-sr-only wherever they are
    /// written.
    /// </summary>
    private static ClassToken[] ParseClassList(string? classList)
    {
        if (string.IsNullOrWhiteSpace(classList))
        {
            return [];
        }

        var tokens = classList.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Where(static token => !IsMarker(token))
            .Select(ParseToken)
            .ToArray();

        return Array.TrueForAll(tokens, static token => token.Layer == ClassLayer.Base && !IsScreenReaderToken(token))
            ? tokens
            : tokens.OrderBy(static token => token.Layer).ThenByDescending(IsScreenReaderToken).ToArray();
    }

    private static bool IsScreenReaderToken(ClassToken token) => token.Utility is SrOnly or NotSrOnly;

    private static ClassToken ParseToken(string token)
    {
        var utility = token;
        var conditions = new List<Condition>();

        while (TryStripVariant(utility, out var condition, out var rest))
        {
            conditions.Add(condition);
            utility = rest;
        }

        var isImportant = utility is [_, .., '!'];

        if (isImportant)
        {
            utility = utility[..^1];
        }

        return new ClassToken(
            token, utility, conditions.Count == 0 && !isImportant ? ClassLayer.Base : new ClassLayer(conditions, isImportant));
    }

    private static bool TryStripVariant(string token, out Condition condition, out string rest)
    {
        var end = FindVariantEnd(token);

        if (end > 0 && end < token.Length - 1 && TryParseVariant(token[..end], out condition))
        {
            rest = token[(end + 1)..];
            return true;
        }

        condition = default;
        rest = string.Empty;
        return false;
    }

    // The colon in bg-[url(avares://...)] does not end a variant.
    private static int FindVariantEnd(string token)
    {
        var depth = 0;

        for (var index = 0; index < token.Length; index++)
        {
            switch (token[index])
            {
                case '[':
                    depth++;
                    break;

                case ']':
                    depth--;
                    break;

                case ':' when depth == 0:
                    return index;
            }
        }

        return -1;
    }

    private static bool TryParseVariant(string name, out Condition condition)
    {
        if (StateVariants.TryGetValue(name, out var state))
        {
            condition = new Condition(ConditionKind.Element, state);
            return true;
        }

        if (name == "dark")
        {
            condition = new Condition(ConditionKind.Dark);
            return true;
        }

        if (TryParseRelation(name, GroupMarker, ConditionKind.Group, out condition) ||
            TryParseRelation(name, PeerMarker, ConditionKind.Peer, out condition))
        {
            return true;
        }

        var isMax = TryStripPrefix(name, "max-", out var value);
        var isRange = isMax || TryStripPrefix(name, "min-", out value);
        var isKnown = Breakpoints.TryGetValue(isRange ? value : name, out var width) ||
            (isRange && TryParseArbitraryBreakpoint(value, out width));

        condition = new Condition(isMax ? ConditionKind.MaxWidth : ConditionKind.MinWidth, Width: width);
        return isKnown;
    }

    // As in CSS, a width without a unit is not valid.
    private static bool TryParseArbitraryBreakpoint(string value, out double width) =>
        TryParseArbitraryDouble(value, out width) && !char.IsAsciiDigit(value[^2]);

    private static bool TryParsePseudoElementBrush(string token, out string propertyName, out ColorUtility color)
    {
        propertyName = string.Empty;
        color = default;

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
        color = utility.Color;

        // A placeholder is inside the text box, so its parent has the text color. The parent of a selection is the
        // selection of the element around it, which Avalonia does not have.
        if (color.IsInherit && isPlaceholder)
        {
            color = ColorUtility.Current;
        }

        return !color.IsInherit;
    }
}
