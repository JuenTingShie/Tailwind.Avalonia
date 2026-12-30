using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace TwClass.VisualStudio;

/// <summary>
/// The content of classes.json, written by tools/TwClass.ClassList.
/// </summary>
internal sealed partial class ClassList
{
    private static readonly Lazy<ClassList> EmbeddedList = new(static () =>
    {
        using var stream = typeof(ClassList).Assembly.GetManifestResourceStream("classes.json");
        using var reader = new StreamReader(stream!);
        return Parse(reader.ReadToEnd());
    });

    /// <summary>
    /// Variants that take any value, such as data-active, nth-3, [&amp;:hover], min-[600px] or @[475px]. They work with every class.
    /// </summary>
    private static readonly Regex FreeVariant = new(
        @"\A(?:\[.+\]|data-(?:[A-Za-z0-9_-]+|\[.+\])|nth-(?:last-)?(?:of-type-)?(?:[0-9]+|\[.+\])|(?:@|@?(?:min|max)-)\[[^\[\]]+\])\z",
        RegexOptions.CultureInvariant);

    /// <summary>
    /// Variants that take another variant, such as has- in group-has-checked.
    /// </summary>
    private static readonly Regex CompoundPrefix = new(@"\A(?:not|in|has|group|peer)-", RegexOptions.CultureInvariant);

    /// <summary>
    /// The name of a group, peer or container, such as /item in group-hover/item or @md/item, with the characters
    /// that Tailwind takes.
    /// </summary>
    private static readonly Regex RelativeName = new(
        @"(?<=\A(?:(?:not|in|has)-)*(?:(?:group|peer)-|@).+)/[a-zA-Z0-9_.%-]+\z", RegexOptions.CultureInvariant);

    private readonly Suggestion[] _classes;

    private readonly Lazy<KnownNames> _names;

    private readonly Lazy<Dictionary<string, string>> _classColors;

    /// <summary>
    /// Each variant with the class prefixes it works with, or null when it works with every class.
    /// </summary>
    private readonly KeyValuePair<string, string[]?>[] _variants;

    /// <summary>
    /// The CSS color names, with the color as #rrggbb.
    /// </summary>
    private readonly Suggestion[] _colors;

    /// <summary>
    /// Tailwind's default theme.
    /// </summary>
    private readonly DefaultVariable[] _theme;

    private ClassList(Suggestion[] classes, KeyValuePair<string, string[]?>[] variants, Suggestion[] colors, DefaultVariable[] theme)
    {
        _classes = classes;
        _names = new Lazy<KnownNames>(() => new KnownNames(classes));
        _classColors = new Lazy<Dictionary<string, string>>(() => classes
            .Where(static item => item.Color is not null)
            .ToDictionary(static item => item.Text, static item => item.Color!, StringComparer.Ordinal));
        _variants = variants;
        _colors = colors;
        _theme = theme;
    }

    /// <summary>
    /// The names of the classes, to look one up.
    /// </summary>
    public KnownNames Names => _names.Value;

    /// <summary>
    /// The color of each color class, as #rrggbb or #rrggbbaa.
    /// </summary>
    public IReadOnlyDictionary<string, string> Colors => _classColors.Value;

    /// <summary>
    /// The list inside this extension.
    /// </summary>
    public static ClassList Embedded => EmbeddedList.Value;

    public static ClassList Parse(string json)
    {
        var root = JObject.Parse(json);
        var classes = root["classes"]!
            .Select(static entry => new Suggestion(
                (string)entry[0]!, (string)entry[1]!, entry.Count() > 2 ? (string?)entry[2] : null))
            .ToArray();
        var variants = root["variants"]!
            .Select(static entry => new KeyValuePair<string, string[]?>(
                (string)entry[0]!, entry.Count() > 1 ? entry[1]!.Select(static prefix => (string)prefix!).ToArray() : null))
            .ToArray();

        var colors = root["colors"]!.Select(static entry => new Suggestion((string)entry[0]!, (string)entry[1]!, (string)entry[1]!)).ToArray();
        var theme = root["theme"]!
            .Select(static entry => new DefaultVariable((string)entry[0]!, (string)entry[1]!, (string)entry[2]!))
            .ToArray();

        return new ClassList(classes, variants, colors, theme);
    }

    /// <summary>
    /// The classes and variants that can follow the given variants, in the order of Tailwind. The VS Code extension has the
    /// same logic in classList.ts, and class-list/class-suggestions.json tests both.
    /// </summary>
    public IReadOnlyList<Suggestion> Suggest(IReadOnlyList<string> usedVariants)
    {
        // text-sm shares its prefix with text-red-500, but these variants only take colors.
        if (FindPrefixes(usedVariants) is { } prefixes)
        {
            return _classes
                .Where(item => item.Color is not null && prefixes.Any(prefix => item.Text.StartsWith(prefix, StringComparison.Ordinal)))
                .ToArray();
        }

        return _variants
            .Where(variant => !usedVariants.Contains(variant.Key))
            .Select(static variant => new Suggestion(variant.Key + ":", DescribeVariant(variant.Value), color: null, isVariant: true))
            .Concat(_classes)
            .ToArray();
    }

    /// <summary>
    /// The starts of the classes that work after the variants, or null when every class does.
    /// </summary>
    private string[]? FindPrefixes(IReadOnlyList<string> usedVariants)
    {
        string[]? prefixes = null;

        foreach (var name in usedVariants)
        {
            var unnamed = RelativeName.Replace(name, string.Empty);
            var index = IndexOfVariant(unnamed);

            // Nothing works after an unknown variant, and a variant like placeholder: comes last.
            if ((index < 0 && !IsUnlistedVariant(unnamed)) || prefixes is not null)
            {
                return [];
            }

            prefixes = index < 0 ? null : _variants[index].Value;
        }

        return prefixes;
    }

    private int IndexOfVariant(string name) => Array.FindIndex(_variants, variant => variant.Key == name);

    /// <summary>
    /// Whether this is a variant with a free value (has-[Button]) or a longer combination of listed ones
    /// (group-has-checked).
    /// </summary>
    private bool IsUnlistedVariant(string name)
    {
        if (FreeVariant.IsMatch(name))
        {
            return true;
        }

        var inner = CompoundPrefix.Replace(name, string.Empty);

        // The list has every simple combination that works except those with aria-*, so in-md is not one.
        var canCombine = CompoundPrefix.IsMatch(inner) || inner.StartsWith("aria-", StringComparison.Ordinal);
        return inner != name && (IsUnlistedVariant(inner) || (canCombine && IndexOfVariant(inner) >= 0));
    }

    private static string DescribeVariant(string[]? prefixes) =>
        prefixes is null ? "Variant" : "Variant for " + string.Join(", ", prefixes.Select(static prefix => prefix + "<color>"));
}
