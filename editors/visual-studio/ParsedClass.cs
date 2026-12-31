using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// A class of a tw:Tw.Class.
/// </summary>
internal sealed class ParsedClass : IComparable<ParsedClass>
{
    /// <summary>
    /// The last one of Tailwind's order first. Written twice, a variant counts once.
    /// </summary>
    private readonly List<Variant> _variants = [];

    public ParsedClass(string raw, ThemeVariables theme)
    {
        Raw = raw;
        Name = raw.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&apos;", "'").Replace("&amp;", "&");

        var parts = ClassContext.SplitVariants(Name);
        var last = parts[parts.Count - 1];
        var variants = parts.Take(parts.Count - 1).Select(variant => Variant.Parse(variant, theme)).ToArray();

        // The important modifier (p-4!) does not change the place.
        IsImportant = last.Length > 1 && last.EndsWith("!", StringComparison.Ordinal);
        Prefix = Name.Substring(0, Name.Length - last.Length);
        Utility = IsImportant ? last.Substring(0, last.Length - 1) : last;

        // The theme decides what a font or a font size sets, and which names are shadows or widths. That decides their place.
        var order = variants.Contains(null) ? null : ThemeClass.FindOrder(Utility, ClassOrder.IndexOfModifier(Utility), theme);
        Pattern = variants.Contains(null) ? null : ClassOrder.FindPattern(Utility) ?? (order is null ? null : ClassOrder.FindPattern(order.Value.Like));
        var like = order is null || Pattern is null ? Pattern : ClassOrder.FindPattern(order.Value.Like) ?? order.Value.Like;
        Place = like is null ? null : (ClassOrder.PlaceOf(like) * ThemeClass.PlacesPerLine) + (order?.Place ?? ThemeClass.UsualPlace);
        Properties = like is null ? [] : order?.Properties ?? ClassOrder.PropertiesOf(order is null ? Utility : like, like);

        foreach (var variant in variants.OfType<Variant>().OrderByDescending(static variant => variant))
        {
            if (_variants.Count == 0 || _variants[_variants.Count - 1].CompareTo(variant) != 0)
            {
                _variants.Add(variant);
            }
        }
    }

    /// <summary>
    /// The class as it is written in the file, with entities such as &amp;amp;.
    /// </summary>
    public string Raw { get; }

    public string Name { get; }

    /// <summary>
    /// The variants as they are written, with their colons.
    /// </summary>
    public string Prefix { get; }

    /// <summary>
    /// The name without its variants and the important modifier.
    /// </summary>
    public string Utility { get; }

    public bool IsImportant { get; }

    /// <summary>
    /// The pattern of class-order.txt, or null for an unknown class.
    /// </summary>
    public string? Pattern { get; }

    /// <summary>
    /// The place in Tailwind's style sheet, or null for an unknown class.
    /// </summary>
    public int? Place { get; }

    /// <summary>
    /// The CSS properties that the class sets.
    /// </summary>
    public IReadOnlyList<string> Properties { get; }

    public bool HasVariants => _variants.Count > 0;

    public int CompareTo(ParsedClass other)
    {
        var order = CompareVariants(other);
        order = order != 0 ? order : Place.GetValueOrDefault().CompareTo(other.Place.GetValueOrDefault());
        return order != 0 ? order : ClassOrder.CompareNames(Name, other.Name);
    }

    /// <summary>
    /// Compares the last variants first, and the next ones when those are the same.
    /// </summary>
    public int CompareVariants(ParsedClass other) =>
        _variants.Zip(other._variants, static (one, two) => one.CompareTo(two)).FirstOrDefault(static order => order != 0) is var order and not 0
            ? order
            : _variants.Count - other._variants.Count;
}
