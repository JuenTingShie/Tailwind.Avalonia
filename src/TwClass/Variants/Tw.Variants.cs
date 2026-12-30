using Avalonia;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The variants and the important modifier of a class. Classes in the same layer override each other in the order of
    /// Tailwind's style sheet (see <see cref="ClassOrder"/>), and every class of a later layer overrides those of an earlier
    /// one.
    /// </summary>
    private sealed class ClassLayer : IComparable<ClassLayer>, IEquatable<ClassLayer>
    {
        public static readonly ClassLayer Base = new([], false);

        /// <summary>
        /// Without duplicates, and the last one of Tailwind's order first.
        /// </summary>
        private readonly Condition[] _conditions;

        /// <summary>
        /// The weight of the selector. A media query adds nothing to it, so hover:p-8 wins over md:p-6 and dark:p-6.
        /// </summary>
        private readonly Specificity _specificity;

        public ClassLayer(IEnumerable<Condition> conditions, bool isImportant)
        {
            _conditions = conditions.Distinct().OrderDescending().ToArray();
            _specificity = _conditions.Aggregate(default(Specificity), static (sum, condition) => sum + condition.Specificity);
            IsImportant = isImportant;
        }

        public IReadOnlyList<Condition> Conditions => _conditions;

        public bool IsImportant { get; }

        /// <summary>
        /// Whether the class is for the children (*) or everything inside (**) of the element that has it.
        /// </summary>
        public bool IsForOthers => Array.Exists(
            _conditions, static condition => condition.Kind is ConditionKind.Children or ConditionKind.Descendants);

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

            if (_specificity != other._specificity)
            {
                return _specificity.CompareTo(other._specificity);
            }

            var order = _conditions.AsSpan().SequenceCompareTo(other._conditions);
            return order != 0 ? order : CompareContainers(other);
        }

        public bool Equals(ClassLayer? other) => CompareTo(other) == 0;

        public override bool Equals(object? obj) => Equals(obj as ClassLayer);

        public override int GetHashCode() => HashCode.Combine(IsImportant, _conditions.Length);

        // @md: wins over @md/main:, and otherwise the names are in alphabetical order.
        private int CompareContainers(ClassLayer other)
        {
            foreach (var (condition, counterpart) in _conditions.Zip(other._conditions))
            {
                var (name, otherName) = (condition.ContainerName, counterpart.ContainerName);

                if (name != otherName)
                {
                    return name.Length == 0 ? 1 : otherName.Length == 0 ? -1 : string.CompareOrdinal(name, otherName);
                }
            }

            return 0;
        }
    }

    /// <summary>
    /// One class: the token as written, the utility without its variants and important modifier, and the layer it is in.
    /// </summary>
    /// <remarks>
    /// The variables in the utility are replaced by their values. <see cref="WrittenUtility"/> still has them.
    /// </remarks>
    private readonly record struct ClassToken(string Raw, string Utility, ClassLayer Layer)
    {
        public string WrittenUtility { get; init; } = Utility;

        /// <summary>
        /// What is wrong with a variable of the class, or null.
        /// </summary>
        public string? VariableProblem { get; init; }
    }

    /// <summary>
    /// Splits a class list into classes, without the markers.
    /// </summary>
    /// <param name="classList">
    /// The class list as written.
    /// </param>
    /// <param name="owner">
    /// The element that has the class list.
    /// </param>
    private static ClassToken[] ParseClassList(string? classList, StyledElement? owner = null) =>
        string.IsNullOrWhiteSpace(classList)
            ? []
            : classList.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Where(static token => !IsMarker(token))
                .Select(token => ParseToken(token, owner))
                .ToArray();

    /// <summary>
    /// Sorts classes into layers: classes without a variant first, then by variant order, then the important ones.
    /// Classes in the same layer are in the order of Tailwind's style sheet, wherever they are written.
    /// </summary>
    private static ClassToken[] SortIntoLayers(ClassToken[] tokens)
    {
        if (tokens.Length > 1)
        {
            Array.Sort(tokens.Select(static token => new ClassPlace(token)).ToArray(), tokens);
        }

        return tokens;
    }

    /// <summary>
    /// What decides whether a class overrides another one.
    /// </summary>
    private readonly struct ClassPlace(ClassToken token) : IComparable<ClassPlace>
    {
        private readonly ClassLayer _layer = token.Layer;

        private readonly int _place = ClassOrder.PlaceOf(token.WrittenUtility);

        private readonly string _name = token.Raw;

        public int CompareTo(ClassPlace other)
        {
            var order = _layer.CompareTo(other._layer);
            order = order != 0 ? order : _place.CompareTo(other._place);
            return order != 0 ? order : ClassOrder.CompareNames(_name, other._name);
        }
    }

    private static ClassToken ParseToken(string token, StyledElement? owner)
    {
        var utility = token;
        var conditions = new List<Condition>();

        while (TryStripSelectorForOthers(utility, out var found, out var rest) || TryStripVariant(utility, out found, out rest))
        {
            if (!TryAdd(found))
            {
                break;
            }

            utility = rest;
        }

        var isImportant = utility is [_, .., '!'];

        if (isImportant)
        {
            utility = utility[..^1];
        }

        var resolved = ResolveVariables(utility);

        return new ClassToken(
            token, resolved.Utility, conditions.Count == 0 && !isImportant ? ClassLayer.Base : new ClassLayer(conditions, isImportant))
        {
            WrittenUtility = utility,
            VariableProblem = resolved.Problem,
        };

        bool TryAdd(Condition[] variant)
        {
            if (Array.Exists(variant, IsForOthers))
            {
                // Children of children (*:*:p-4) are not supported.
                if (conditions.Exists(IsForOthers))
                {
                    return false;
                }

                // What stands before the * is about the element that has the class, what stands after it about the children.
                var others = Array.FindIndex(variant, IsForOthers);
                conditions = [.. conditions.Concat(variant[..others]).Select(before => before.IsMedia ? before : before with { Source = owner })];
                variant = variant[others..];
            }

            conditions.AddRange(variant);
            return true;
        }

        static bool IsForOthers(Condition condition) => condition.Kind is ConditionKind.Children or ConditionKind.Descendants;
    }

    private static bool TryStripVariant(string token, out Condition[] conditions, out string rest)
    {
        var end = FindVariantEnd(token);

        if (end > 0 && end < token.Length - 1 && TryParseVariant(token[..end], out var condition))
        {
            conditions = [condition];
            rest = token[(end + 1)..];
            return true;
        }

        conditions = [];
        rest = string.Empty;
        return false;
    }

    // The colons in bg-[url(avares://...)] and text-(length:--name) do not end a variant.
    private static int FindVariantEnd(string token) => IndexOutsideBrackets(token, ':');

    private static int IndexOutsideBrackets(ReadOnlySpan<char> text, char character)
    {
        var first = text.IndexOfAny('[', '(', character);

        // Most classes have neither.
        if (first < 0 || text[first] == character)
        {
            return first;
        }

        var depth = 0;
        var isInParentheses = false;

        for (var index = first; index < text.Length; index++)
        {
            var current = text[index];

            if (current == character && depth == 0 && !isInParentheses)
            {
                return index;
            }

            // Only the brackets around a value count, not what is in it.
            isInParentheses = depth == 0 && (current == '(' || (isInParentheses && current != ')'));
            depth += isInParentheses ? 0 : current == '[' ? 1 : current == ']' ? -1 : 0;
        }

        return -1;
    }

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
