using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// A variant as Tailwind compares it. Variants that are equal have the same place, such as md and min-md. The VS Code
/// extension has the same logic in variantOrder.ts.
/// </summary>
internal sealed class Variant : IComparable<Variant>
{
    /// <summary>
    /// Variants that take a size. @min-md is the same as @md.
    /// </summary>
    private static readonly Regex SizePattern = new(@"\A(?<start>max-|min-|@max-|@min-|@)(?<size>.+)\z", RegexOptions.CultureInvariant);

    private static readonly Regex LengthPattern = new(@"\A(?<number>[0-9]+|[0-9]*\.[0-9]+)(?<unit>px|rem|em)?\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex WholeNumber = new(@"\A[0-9]+\z", RegexOptions.CultureInvariant);

    /// <summary>
    /// The place and the kind of each variant of variant-order.json.
    /// </summary>
    private static readonly Lazy<Dictionary<string, (int Place, string Kind)>> Known = new(static () =>
        JArray.Parse(ClassOrder.ReadResource("variant-order.json"))
            .Select(static (entry, place) => (Name: (string)entry[0]!, Kind: (string)entry[1]!, Place: place))
            .ToDictionary(static item => item.Name, static item => (item.Place, item.Kind), StringComparer.Ordinal));

    private readonly int _place;

    /// <summary>
    /// The size of a breakpoint or container in pixels, turned around for max-*, where the widest comes first.
    /// </summary>
    private readonly double _size;

    /// <summary>
    /// The variant that group-*, not-* and others take.
    /// </summary>
    private readonly Variant? _inner;

    /// <summary>
    /// What data-*, aria-* and others take, or the selector.
    /// </summary>
    private readonly string? _value;

    private readonly bool _isArbitrary;

    /// <summary>
    /// The name of a group or peer, such as item in group-hover/item.
    /// </summary>
    private readonly string? _modifier;

    private Variant(int place, double size = 0, Variant? inner = null, string? value = null, bool isArbitrary = false, string? modifier = null)
    {
        _place = place;
        _size = size;
        _inner = inner;
        _value = value;
        _isArbitrary = isArbitrary;
        _modifier = modifier;
    }

    /// <summary>
    /// Reads a variant without its colon, or gives null when Tailwind and the theme do not have it.
    /// </summary>
    public static Variant? Parse(string name, ThemeVariables theme)
    {
        // A selector such as [&:hover] comes after all others.
        if (IsBracketed(name))
        {
            return new Variant(Known.Value.Count, value: ToSelector(name), isArbitrary: true);
        }

        if (Known.Value.TryGetValue(name, out var known) && known.Kind == "static")
        {
            return new Variant(known.Place);
        }

        if (theme.Breakpoints.TryGetValue(name, out var breakpoint))
        {
            return new Variant(Known.Value["min"].Place, breakpoint);
        }

        var slash = ClassOrder.IndexOfModifier(name);
        var plain = slash < 0 ? name : name.Substring(0, slash);
        var modifier = slash < 0 ? null : name.Substring(slash + 1);
        var sized = SizePattern.Match(plain);

        if (sized.Success)
        {
            return ParseSized(sized.Groups["start"].Value, sized.Groups["size"].Value, modifier, theme);
        }

        // nth-last-of-type-3 starts with nth-last- too, so the longest name counts. A value can have dashes itself: data-[a-b=c].
        var bracket = plain.IndexOf("-[", StringComparison.Ordinal);

        for (var dash = bracket < 0 ? plain.LastIndexOf('-') : bracket; dash > 0; dash = plain.LastIndexOf('-', dash - 1))
        {
            if (!Known.Value.TryGetValue(plain.Substring(0, dash), out var root))
            {
                continue;
            }

            var value = plain.Substring(dash + 1);

            if (root.Kind == "compound")
            {
                return Parse(value, theme) is { } inner ? new Variant(root.Place, inner: inner, modifier: modifier) : null;
            }

            if (root.Kind == "functional" && value.Length > 0 && modifier is null)
            {
                var isArbitrary = IsBracketed(value);
                var isValid = isArbitrary || !plain.StartsWith("nth-", StringComparison.Ordinal) || WholeNumber.IsMatch(value);
                return isValid ? new Variant(root.Place, value: isArbitrary ? Unwrap(value) : value, isArbitrary: isArbitrary) : null;
            }
        }

        return null;
    }

    public int CompareTo(Variant? other)
    {
        if (other is null)
        {
            return 1;
        }

        if (_place != other._place)
        {
            return _place.CompareTo(other._place);
        }

        if (_inner is not null)
        {
            var order = _inner.CompareTo(other._inner);
            return order != 0 ? order : string.CompareOrdinal(_modifier, other._modifier);
        }

        return _size != other._size ? _size.CompareTo(other._size)
            : _isArbitrary != other._isArbitrary ? _isArbitrary.CompareTo(other._isArbitrary)
            : string.CompareOrdinal(_value, other._value);
    }

    private static Variant? ParseSized(string start, string name, string? modifier, ThemeVariables theme)
    {
        var isContainer = start[0] == '@';
        var root = start is "@" or "@min-" ? "@" : start.TrimEnd('-');
        double size;

        if (IsBracketed(name))
        {
            if (ToPixels(Unwrap(name)) is not { } pixels)
            {
                return null;
            }

            size = pixels;
        }
        else if (!(isContainer ? theme.Containers : theme.Breakpoints).TryGetValue(name, out size))
        {
            return null;
        }

        return modifier is not null && !isContainer
            ? null
            : new Variant(Known.Value[root].Place, root.EndsWith("max", StringComparison.Ordinal) ? -size : size);
    }

    private static bool IsBracketed(string text) => text.Length > 2 && text[0] == '[' && text[text.Length - 1] == ']';

    private static string Unwrap(string text) => text.Substring(1, text.Length - 2);

    /// <summary>
    /// Tailwind sorts selectors as it writes them into the style sheet.
    /// </summary>
    private static string ToSelector(string variant)
    {
        var selector = Unwrap(variant).Replace('_', ' ').Trim();
        return selector.StartsWith("@", StringComparison.Ordinal) || selector.Contains("&") ? selector : $"&:is({selector})";
    }

    /// <summary>
    /// Null for a size that says nothing here, such as 50vw.
    /// </summary>
    private static double? ToPixels(string text)
    {
        var length = LengthPattern.Match(text);

        if (!length.Success)
        {
            return null;
        }

        var unit = length.Groups["unit"].Value;
        var isPixels = unit.Length == 0 || unit.Equals("px", StringComparison.OrdinalIgnoreCase);
        return double.Parse(length.Groups["number"].Value, CultureInfo.InvariantCulture) * (isPixels ? 1 : 16);
    }
}
