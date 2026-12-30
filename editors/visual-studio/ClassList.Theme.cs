using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Media;
using TwClass.Theme;

namespace TwClass.VisualStudio;

internal sealed partial class ClassList
{
    private const string BreakpointPrefix = "--breakpoint-";
    private const string ColorPrefix = "--color-";
    private const string ContainerPrefix = "--container-";
    private const string SpacingPrefix = "--spacing-";
    private const string SpacingUnitName = "--spacing";
    private const string Initial = "initial";

    /// <summary>
    /// The classes that show a variable of each kind. The class list has them for every value of the default theme.
    /// </summary>
    private const string SampleColor = "red-500";
    private const string SampleHex = "fb2c36";
    private const string SampleSpacing = "4";
    private const string SampleContainer = "md";

    private static readonly Regex SizeVariant = new(@"\A(?<prefix>(?:not-)?(?<container>@)?(?:(?:max|min)-)?)(?<name>[\w-]+)\z", RegexOptions.CultureInvariant);

    private static readonly Regex NumberPattern = new(@"(?<![\w.])[0-9]+(?:\.[0-9]+)?(?![\w.%])", RegexOptions.CultureInvariant);

    private static readonly (string Text, string Detail)[] Namespaces =
    [
        (SpacingUnitName, "What 1 stands for in p-1, w-1, gap-1, ..."),
        (BreakpointPrefix, "A window width for variants such as md:"),
        (ColorPrefix, "A color for bg-*, text-*, border-*, ..."),
        (ContainerPrefix, "A size for @md:, w-md, max-w-md, ..."),
        (SpacingPrefix, "A name for p-*, m-*, w-*, gap-*, ..."),
    ];

    /// <summary>
    /// The class list for a theme: with its new names and values, and without what it takes away. The VS Code extension has
    /// the same logic in classList.ts. The library itself wrote what the tests expect.
    /// </summary>
    public ClassList Apply(ThemeVariables theme)
    {
        var defaults = ThemeVariables.Parse(null, static (_, _, _) => { });
        var known = _classes.ToDictionary(static item => item.Text, StringComparer.Ordinal);
        var colorPrefixes = PrefixesOf("-" + SampleColor);
        var spacingPrefixes = PrefixesOf("-px");
        // Masks such as mask-b-from-4 count in --spacing too, but take no names and show no length.
        var stepPrefixes = new HashSet<string>(spacingPrefixes.Concat(PrefixesOf("-2.5")), StringComparer.Ordinal);
        var samplePixels = defaults.Containers[SampleContainer];
        var containerPrefixes = PrefixesOf("-" + SampleContainer)
            .Where(prefix => known[prefix + SampleContainer].Detail.EndsWith("=" + Format(samplePixels), StringComparison.Ordinal))
            .ToArray();

        // A later class with the same name replaces an earlier one, in its place.
        var classes = new List<Suggestion>(_classes.Length);
        var places = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var item in _classes)
        {
            if (ApplyTo(item) is { } themed)
            {
                Add(themed);
            }
        }

        foreach (var prefix in colorPrefixes)
        {
            foreach (var color in theme.Colors.Where(color => !defaults.Colors.ContainsKey(color.Key)))
            {
                Add(CreateColor(prefix, color.Key, color.Value));
            }
        }

        foreach (var prefix in containerPrefixes)
        {
            foreach (var size in theme.Containers.Where(size => !defaults.Containers.ContainsKey(size.Key)).OrderBy(static size => size.Value))
            {
                Add(new Suggestion(prefix + size.Key, ReplaceNumber(known[prefix + SampleContainer].Detail, samplePixels, size.Value), null));
            }
        }

        foreach (var prefix in spacingPrefixes)
        {
            foreach (var space in theme.Spacings)
            {
                // As in Tailwind, one with an underscore is for a class with a dot.
                Add(new Suggestion(prefix + space.Key.Replace('_', '.'), ReplaceNumber(known[prefix + SampleSpacing].Detail, 16, space.Value), null));
            }
        }

        return new ClassList([.. classes], ApplyToVariants(theme, defaults), _colors, _theme);

        string[] PrefixesOf(string end) =>
            _classes.Where(item => item.Text.EndsWith(end, StringComparison.Ordinal)).Select(item => item.Text.Substring(0, item.Text.Length - end.Length + 1)).ToArray();

        void Add(Suggestion item)
        {
            if (places.TryGetValue(item.Text, out var place))
            {
                classes[place] = item;
            }
            else
            {
                places[item.Text] = classes.Count;
                classes.Add(item);
            }
        }

        Suggestion CreateColor(string prefix, string name, Color color)
        {
            var hex = Format(color);
            return new Suggestion(prefix + name, ReplaceColor(known[prefix + SampleColor].Detail, hex), hex);
        }

        // Null when the theme does not have the class any more.
        Suggestion? ApplyTo(Suggestion item)
        {
            if (item.Color is not null)
            {
                var prefix = Array.Find(colorPrefixes, start =>
                    item.Text.StartsWith(start, StringComparison.Ordinal) && defaults.Colors.ContainsKey(item.Text.Substring(start.Length)));

                if (prefix is null)
                {
                    return item;
                }

                var name = item.Text.Substring(prefix.Length);
                return !theme.Colors.TryGetValue(name, out var color) ? null
                    : color == defaults.Colors[name] ? item
                    : CreateColor(prefix, name, color);
            }

            var end = item.Text.LastIndexOf('-') + 1;
            var (utility, value) = (item.Text.Substring(0, end), item.Text.Substring(end));

            if (stepPrefixes.Contains(utility) &&
                double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var steps))
            {
                return theme.SpacingUnit is not { } unit ? null
                    : unit == defaults.SpacingUnit ? item
                    : new Suggestion(item.Text, ReplaceNumber(item.Detail, steps * defaults.SpacingUnit!.Value, steps * unit), null);
            }

            if (defaults.Containers.TryGetValue(value, out var original) && containerPrefixes.Contains(utility))
            {
                return theme.Containers.TryGetValue(value, out var pixels)
                    ? new Suggestion(item.Text, ReplaceNumber(item.Detail, original, pixels), null)
                    : null;
            }

            return item;
        }
    }

    /// <summary>
    /// The variables that can stand at the caret in Tw.Theme, or the values of the variable there.
    /// </summary>
    public IReadOnlyList<Suggestion> SuggestForTheme(ThemeContext context, ThemeVariables theme)
    {
        if (context.Name is not { } name)
        {
            return Namespaces.Select(static item => CreateName(item.Text, item.Detail, null))
                .Concat(_theme.Where(static variable => variable.Name != SpacingUnitName).Select(static variable => CreateName(variable.Name, variable.Text, variable.Color)))
                .Concat(Namespaces.Skip(1).Select(static item => item.Text).Append("--")
                    .Select(static start => CreateName(start + "*", "Takes these variables of the default theme away", null)))
                .ToArray();
        }

        var initial = new Suggestion(Initial, "Takes the variable away", null);

        if (name.EndsWith("*", StringComparison.Ordinal))
        {
            return [initial];
        }

        var isColor = name.StartsWith(ColorPrefix, StringComparison.Ordinal);
        var own = _theme.Where(variable => variable.Name == name)
            .Select(static variable => new Suggestion(variable.Text, "Value in Tailwind's default theme", variable.Color));
        var others = isColor
            ? theme.Colors.Select(static color => (Name: ColorPrefix + color.Key, Detail: Format(color.Value)))
            : (theme.SpacingUnit is { } unit ? new[] { (Name: SpacingUnitName, Detail: Format(unit) + "px") } : [])
                .Concat(ToLengths(BreakpointPrefix, theme.Breakpoints))
                .Concat(ToLengths(ContainerPrefix, theme.Containers))
                .Concat(ToLengths(SpacingPrefix, theme.Spacings));

        return own
            .Append(initial)
            .Concat(others.Where(other => other.Name != name).Select(other => new Suggestion($"var({other.Name})", other.Detail, isColor ? other.Detail : null)))
            .Concat(isColor ? _colors : [])
            .ToArray();

        static IEnumerable<(string Name, string Detail)> ToLengths(string prefix, IReadOnlyDictionary<string, double> variables) =>
            variables.Select(variable => (prefix + variable.Key, Format(variable.Value) + "px"));

        // The start of a name is still to be completed, and a whole one needs a value.
        static Suggestion CreateName(string text, string detail, string? color)
        {
            var isWhole = !text.EndsWith("-", StringComparison.Ordinal);
            return new Suggestion(isWhole ? text + ": " : text, detail, color, isOpen: isWhole);
        }
    }

    /// <summary>
    /// The variants with the breakpoints and container sizes of the theme, from small to large.
    /// </summary>
    private KeyValuePair<string, string[]?>[] ApplyToVariants(ThemeVariables theme, ThemeVariables defaults)
    {
        var variants = new List<KeyValuePair<string, string[]?>>(_variants.Length);
        var done = new HashSet<string>(StringComparer.Ordinal);

        foreach (var variant in _variants)
        {
            var match = SizeVariant.Match(variant.Key);
            var isContainer = match.Groups["container"].Success;

            if (!match.Success || !(isContainer ? defaults.Containers : defaults.Breakpoints).ContainsKey(match.Groups["name"].Value))
            {
                variants.Add(variant);
            }
            else if (done.Add(match.Groups["prefix"].Value))
            {
                variants.AddRange((isContainer ? theme.Containers : theme.Breakpoints)
                    .OrderBy(static size => size.Value)
                    .Select(size => new KeyValuePair<string, string[]?>(match.Groups["prefix"].Value + size.Key, null)));
            }
        }

        return [.. variants];
    }

    /// <summary>
    /// Avalonia writes the alpha first (#ffrrggbb) in a BoxShadow. A gradient ends in the same color without alpha, and
    /// shows only its first and last color here when the color is translucent.
    /// </summary>
    private static string ReplaceColor(string detail, string color)
    {
        var rgb = color.Substring(1, 6);
        var alpha = color.Length > 7 ? color.Substring(7) : "ff";

        return detail
            .Replace("#ff" + SampleHex, $"#{alpha}{rgb}")
            .Replace($"#{SampleHex}00", $"#{rgb}00")
            .Replace("#" + SampleHex, color);
    }

    private static string ReplaceNumber(string detail, double from, double to) =>
        from == 0 ? detail : NumberPattern.Replace(detail, match => match.Value == Format(from) ? Format(to) : match.Value);

    private static string Format(double value) => Math.Round(value, 2).ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Writes a color as #rrggbb or #rrggbbaa.
    /// </summary>
    public static string Format(Color color) =>
        $"#{color.R:x2}{color.G:x2}{color.B:x2}" + (color.A == byte.MaxValue ? string.Empty : color.A.ToString("x2", CultureInfo.InvariantCulture));

    /// <summary>
    /// A variable of the default theme: the value as CSS writes it, and in pixels or as #rrggbb.
    /// </summary>
    private sealed class DefaultVariable
    {
        public DefaultVariable(string name, string text, string value)
        {
            Name = name;
            Text = text;
            Color = name.StartsWith(ColorPrefix, StringComparison.Ordinal) ? value : null;
        }

        public string Name { get; }

        public string Text { get; }

        public string? Color { get; }
    }
}
