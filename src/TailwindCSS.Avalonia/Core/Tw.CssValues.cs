using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// A list that equals another one with the same items, so that records with lists can be compared.
    /// </summary>
    private sealed class ValueList<T>(params T[] items) : IReadOnlyList<T>, IEquatable<ValueList<T>>
    {
        public int Count => items.Length;

        public T this[int index] => items[index];

        public bool Equals(ValueList<T>? other) => other is not null && items.AsSpan().SequenceEqual(other.ToArray());

        public override bool Equals(object? obj) => Equals(obj as ValueList<T>);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            Array.ForEach(items, hash.Add);
            return hash.ToHashCode();
        }

        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)items).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();
    }

    /// <summary>
    /// A CSS length or percentage: a fraction of a size that is only known after layout, plus pixels.
    /// </summary>
    private readonly record struct CssLength(double Fraction, double Pixels)
    {
        public double Resolve(double whole) => (Fraction * whole) + Pixels;
    }

    private readonly record struct CssPosition(CssLength X, CssLength Y);

    private delegate bool CssItemParser<T>(string text, [MaybeNullWhen(false)] out T item);

    /// <summary>
    /// Parses a value in brackets that has one or more items with commas between them.
    /// </summary>
    private static bool TryParseList<T>(string value, CssItemParser<T> parser, [NotNullWhen(true)] out ValueList<T>? list)
    {
        list = null;

        if (!TryUnwrapArbitrary(value, out var content))
        {
            return false;
        }

        var items = new List<T>();

        foreach (var part in SplitOutsideParentheses(content, ','))
        {
            if (!parser(part.Trim('_'), out var item))
            {
                return false;
            }

            items.Add(item);
        }

        list = new ValueList<T>([.. items]);
        return true;
    }

    /// <summary>
    /// Whether a utility has a colon or parenthesis outside brackets: an unknown variant or the shorthand for a custom
    /// property, neither of which is supported.
    /// </summary>
    private static bool HasUnsupportedSyntax(string token)
    {
        var bracket = token.IndexOf('[');
        return token.AsSpan(0, bracket < 0 ? token.Length : bracket).ContainsAny(':', '(');
    }
}
