using System.Collections.Frozen;
using TwClass.Core;
using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The place of a class in the style sheet that Tailwind writes, which decides which of two classes wins. The order in
    /// which the classes are written does not count.
    /// </summary>
    internal static class ClassOrder
    {
        private const string ResourceName = "TwClass.class-order.txt";

        /// <summary>
        /// The patterns of class-order.txt with the number of their line. editors/class-list/order.mjs writes the file and
        /// explains the patterns.
        /// </summary>
        private static readonly FrozenDictionary<string, int> Places = ReadPlaces();

        private static readonly FrozenDictionary<string, int>.AlternateLookup<ReadOnlySpan<char>> Lookup =
            Places.GetAlternateLookup<ReadOnlySpan<char>>();

        /// <summary>
        /// Finds the place of a utility without variants. A utility that Tailwind does not know comes first.
        /// </summary>
        public static int PlaceOf(string utility) =>
            ThemeVariables.Current is { ChangesText: true } or { ChangesShadows: true } or { HasOtherNamespaces: true } && ThemeClass.FindOrder(utility, IndexOfModifier(utility), ThemeVariables.Current) is var (like, place, _)
                ? (FindLine(like) * ThemeClass.PlacesPerLine) + place
                : (FindLine(utility) * ThemeClass.PlacesPerLine) + ThemeClass.UsualPlace;

        private static int FindLine(string utility)
        {
            var name = utility.AsSpan(utility.StartsWith('-') ? 1 : 0);
            var slash = IndexOfModifier(name);

            return slash > 0 && TryFind(name[..slash], "/", out var place) ? place
                : slash > 0 && TryFind(name[..slash], string.Empty, out place) ? place
                : TryFind(name, string.Empty, out place) ? place
                : -1;
        }

        /// <summary>
        /// Compares the names of two classes in the same place as Tailwind does: numbers by their value, so that p-10 comes
        /// after p-4.
        /// </summary>
        public static int CompareNames(string left, string right)
        {
            var (leftIndex, rightIndex) = (0, 0);

            while (leftIndex < left.Length && rightIndex < right.Length)
            {
                if (char.IsAsciiDigit(left[leftIndex]) && char.IsAsciiDigit(right[rightIndex]))
                {
                    var leftDigits = TakeDigits(left, ref leftIndex);
                    var rightDigits = TakeDigits(right, ref rightIndex);
                    var leftNumber = leftDigits.TrimStart('0');
                    var rightNumber = rightDigits.TrimStart('0');

                    var order = leftNumber.Length != rightNumber.Length
                        ? leftNumber.Length.CompareTo(rightNumber.Length)
                        : leftNumber.SequenceCompareTo(rightNumber);

                    // 0123 and 123 are the same number.
                    order = order != 0 ? order : leftDigits.SequenceCompareTo(rightDigits);

                    if (order != 0)
                    {
                        return order;
                    }
                }
                else if (left[leftIndex] != right[rightIndex])
                {
                    return left[leftIndex].CompareTo(right[rightIndex]);
                }
                else
                {
                    leftIndex++;
                    rightIndex++;
                }
            }

            return left.Length.CompareTo(right.Length);
        }

        private static ReadOnlySpan<char> TakeDigits(string text, ref int index)
        {
            var start = index;

            while (index < text.Length && char.IsAsciiDigit(text[index]))
            {
                index++;
            }

            return text.AsSpan(start, index - start);
        }

        /// <summary>
        /// Finds the slash in front of a modifier, or -1. The one in bg-[url(a/b.png)] is not one.
        /// </summary>
        public static int IndexOfModifier(ReadOnlySpan<char> name) => Brackets.IndexOutside(name, '/');

        private static bool TryFind(ReadOnlySpan<char> name, string suffix, out int place)
        {
            if (TryFindPattern(name, string.Empty, suffix, out place))
            {
                return true;
            }

            if (TryFindVariable(ref name, suffix, out place))
            {
                return true;
            }

            var bracket = name.IndexOf("-[", StringComparison.Ordinal);

            if (bracket > 0 && name.EndsWith("]", StringComparison.Ordinal))
            {
                var prefix = name[..(bracket + 1)];

                if (TryFindPattern(prefix, KindOf(name[(bracket + 1)..]), suffix, out place) ||
                    TryFindPattern(prefix, "*", suffix, out place))
                {
                    return true;
                }

                name = name[..bracket];
            }

            for (var dash = name.LastIndexOf('-'); dash > 0; dash = name[..dash].LastIndexOf('-'))
            {
                var prefix = name[..(dash + 1)];

                if ((dash + 1 < name.Length && char.IsAsciiDigit(name[dash + 1]) && TryFindPattern(prefix, "0", suffix, out place)) ||
                    TryFindPattern(prefix, "*", suffix, out place))
                {
                    return true;
                }
            }

            return false;
        }

        // bg-(--name), bg-[var(--name)] and both with a type hint, which decides the place. When there is no pattern for them,
        // the value is cut off, because the wider patterns are for them too.
        private static bool TryFindVariable(ref ReadOnlySpan<char> name, string suffix, out int place)
        {
            place = -1;

            if (name.Length == 0 || name[^1] is not (')' or ']'))
            {
                return false;
            }

            var start = name.IndexOf("-(", StringComparison.Ordinal);

            if (start <= 0)
            {
                start = name.IndexOf("-[", StringComparison.Ordinal);
            }

            if (start <= 0)
            {
                return false;
            }

            var prefix = name[..(start + 1)];
            var content = name[(start + 2)..^1];
            var isVariable = name[start + 1] == '(' || content.StartsWith("var(", StringComparison.Ordinal);

            if (!isVariable && !content.Contains(':'))
            {
                return false;
            }

            var hint = VariableClass.FindHint(content.ToString());

            if (!isVariable && hint is null)
            {
                return false;
            }

            name = name[..start];
            return (hint is not null && TryFindPattern(prefix, $"({hint})", suffix, out place)) ||
                TryFindPattern(prefix, "(*)", suffix, out place) ||
                TryFindPattern(prefix, "*", suffix, out place);
        }

        private static string KindOf(ReadOnlySpan<char> value)
        {
            if (TryParseArbitraryColor(value.ToString(), out _))
            {
                return "[#]";
            }

            var content = value[1..^1].TrimStart("+-.");
            return content.Length > 0 && char.IsAsciiDigit(content[0]) ? "[0]" : "[*]";
        }

        private static bool TryFindPattern(ReadOnlySpan<char> prefix, string kind, string suffix, out int place) =>
            kind.Length + suffix.Length == 0
                ? Lookup.TryGetValue(prefix, out place)
                : Lookup.TryGetValue(string.Concat(prefix, kind, suffix), out place);

        private static FrozenDictionary<string, int> ReadPlaces()
        {
            using var stream = typeof(Tw).Assembly.GetManifestResourceStream(ResourceName)!;
            using var reader = new StreamReader(stream);
            var places = new Dictionary<string, int>(StringComparer.Ordinal);

            for (var line = 0; reader.ReadLine() is { } patterns; line++)
            {
                foreach (var pattern in patterns.Split(' '))
                {
                    places.Add(pattern, line);
                }
            }

            return places.ToFrozenDictionary(StringComparer.Ordinal);
        }
    }
}
