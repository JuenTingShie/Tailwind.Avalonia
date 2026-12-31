using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Media;
using TwClass.Colors;
using TwClass.Theme;

namespace TwClass.VisualStudio;

internal sealed partial class ClassList
{
    private const string Initial = "initial";

    /// <summary>
    /// The classes that show a variable of each kind. The class list has them for every value of the default theme.
    /// </summary>
    private const string SampleColor = "red-500";
    private const string SampleHex = "fb2c36";
    private const string SampleSpacing = "4";
    private const string SampleContainer = "md";
    private const string SampleRadius = "md";

    /// <summary>
    /// The start of the classes that show another variable, and where its names begin.
    /// </summary>
    private static readonly (Regex Prefix, string Namespace)[] OtherNamespaces =
    [
        (new(@"\Arounded-(?:[a-z]{1,2}-)?\z", RegexOptions.CultureInvariant), ThemeNamespace.Radius),
        (new(@"\A(?:backdrop-)?blur-\z", RegexOptions.CultureInvariant), ThemeNamespace.Blur),
        (new(@"\Aperspective-\z", RegexOptions.CultureInvariant), ThemeNamespace.Perspective),
        (new(@"\Aaspect-\z", RegexOptions.CultureInvariant), ThemeNamespace.Aspect),
        (new(@"\Aease-\z", RegexOptions.CultureInvariant), ThemeNamespace.Ease),
        (new(@"\Atext-\z", RegexOptions.CultureInvariant), ThemeNamespace.Text),
        (new(@"\Afont-\z", RegexOptions.CultureInvariant), ThemeNamespace.FontWeight),
        (new(@"\Afont-\z", RegexOptions.CultureInvariant), ThemeNamespace.Font),
        (new(@"\A-?tracking-\z", RegexOptions.CultureInvariant), ThemeNamespace.Tracking),
        (new(@"\Aleading-\z", RegexOptions.CultureInvariant), ThemeNamespace.Leading),
        (new(@"\Ashadow-\z", RegexOptions.CultureInvariant), ThemeNamespace.Shadow),
        (new(@"\Ainset-shadow-\z", RegexOptions.CultureInvariant), ThemeNamespace.InsetShadow),
        (new(@"\Adrop-shadow-\z", RegexOptions.CultureInvariant), ThemeNamespace.DropShadow),
        (new(@"\Atext-shadow-\z", RegexOptions.CultureInvariant), ThemeNamespace.TextShadow),
        (new(@"\Aanimate-\z", RegexOptions.CultureInvariant), ThemeNamespace.Animate),
    ];

    private static readonly Regex Time = new(@"\A(?<number>[\d.]+)(?<unit>m?s)\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex SizeVariant = new(@"\A(?<prefix>(?:not-)?(?<container>@)?(?:(?:max|min)-)?)(?<name>[\w-]+)\z", RegexOptions.CultureInvariant);

    private static readonly Regex NumberPattern = new(@"(?<![\w.])[0-9]+(?:\.[0-9]+)?(?![\w.%])", RegexOptions.CultureInvariant);

    private static readonly (string Text, string Detail)[] Namespaces =
    [
        (ThemeNamespace.SpacingUnit, "What 1 stands for in p-1, w-1, gap-1, ..."),
        (ThemeNamespace.Breakpoint, "A window width for variants such as md:"),
        (ThemeNamespace.Color, "A color for bg-*, text-*, border-*, ..."),
        (ThemeNamespace.Container, "A size for @md:, w-md, max-w-md, ..."),
        (ThemeNamespace.Spacing, "A name for p-*, m-*, w-*, gap-*, ..."),
        (ThemeNamespace.Radius, "A radius for rounded-*, rounded-t-*, ..."),
        (ThemeNamespace.Blur, "A radius for blur-* and backdrop-blur-*"),
        (ThemeNamespace.Perspective, "A distance for perspective-*"),
        (ThemeNamespace.Aspect, "A ratio for aspect-*"),
        (ThemeNamespace.Ease, "An easing for ease-*"),
        (ThemeNamespace.Text, "A font size for text-*"),
        (ThemeNamespace.FontWeight, "A font weight for font-*"),
        (ThemeNamespace.Font, "A list of fonts for font-*"),
        (ThemeNamespace.Tracking, "A letter spacing for tracking-*"),
        (ThemeNamespace.Leading, "A line height for leading-* and text-sm/*"),
        (ThemeNamespace.Shadow, "A shadow for shadow-*"),
        (ThemeNamespace.InsetShadow, "A shadow for inset-shadow-*, with the word inset"),
        (ThemeNamespace.DropShadow, "A shadow for drop-shadow-*"),
        (ThemeNamespace.TextShadow, "A shadow for text-shadow-*"),
        (ThemeNamespace.Animate, "An animation for animate-*, with its @keyframes in the theme too"),
        (ThemeNamespace.DefaultRingWidth, "The width of ring"),
        (ThemeNamespace.DefaultRingColor, "The color of ring-* without a color class"),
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
        var otherPrefixes = _classes.Select(static item => item.Text.Substring(0, item.Text.LastIndexOf('-') + 1))
            .Distinct()
            .SelectMany(static prefix => OtherNamespaces.Where(item => item.Prefix.IsMatch(prefix)).Select(item => (Prefix: prefix, item.Namespace)))
            .ToArray();
        var (original, current) = (FindMilliseconds(defaults), FindMilliseconds(theme));
        var names = new HashSet<string>(theme.Names.Where(name => !ThemeVariables.IsOwnName(name) && !theme.IsWrong(name)), StringComparer.Ordinal);

        // A later class with the same name replaces an earlier one, in its place.
        var classes = new List<Suggestion?>(_classes.Length);
        var places = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var item in _classes)
        {
            if (ApplyTo(item) is { } themed)
            {
                Add(themed);
            }
        }

        AddNames(colorPrefixes, ThemeNamespace.Color, names);
        AddNames(containerPrefixes, ThemeNamespace.Container, names.OrderBy(name =>
            name.StartsWith(ThemeNamespace.Container, StringComparison.Ordinal) && theme.Containers.TryGetValue(name.Substring(ThemeNamespace.Container.Length), out var pixels) ? pixels : double.MaxValue));
        AddNames(spacingPrefixes, ThemeNamespace.Spacing, names);

        foreach (var (prefix, start) in otherPrefixes)
        {
            AddNames([prefix], start, names);
        }

        return new ClassList([.. classes.OfType<Suggestion>()], ApplyToVariants(theme, defaults), _colors, _theme);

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

        void AddNames(string[] prefixes, string start, IEnumerable<string> variables)
        {
            var added = variables.Where(name => ThemeNamespace.Find(name) is { Suffix.Length: 0 } found && found.Prefix == start && !HasDefault(name)).ToArray();

            foreach (var prefix in prefixes)
            {
                foreach (var variable in added)
                {
                    // As in Tailwind, one with an underscore is for a class with a dot.
                    var value = variable.Substring(start.Length);
                    var isShadow = start.EndsWith(ThemeNamespace.Shadow.Substring(1), StringComparison.Ordinal);
                    var text = prefix + (start == ThemeNamespace.Color || isShadow ? value : value.Replace('_', '.'));

                    // Another variable or class comes first: a color before a font size, a line height before a space, and a
                    // shadow before a color.
                    if ((start is ThemeNamespace.Text or ThemeNamespace.FontWeight && places.TryGetValue(text, out var other) && classes[other] is not null) ||
                        (start == ThemeNamespace.Spacing && prefix == "leading-" && theme.Contains(ThemeNamespace.Leading + value)) ||
                        (start == ThemeNamespace.Color && prefix.EndsWith("shadow-", StringComparison.Ordinal) && theme.Contains($"--{prefix}{value}")) ||
                        (isShadow && value is "none" or "inherit"))
                    {
                        continue;
                    }

                    if (CreateClass(prefix, text, variable) is { } item)
                    {
                        Add(item);
                    }
                    else if (places.TryGetValue(text, out var place))
                    {
                        // The class cannot have the value, and the variable counts before the class of the default theme.
                        classes[place] = null;
                    }
                }
            }
        }

        bool HasDefault(string variable) => defaults.TryGetValue(variable, out _, out _);

        // Null when the class cannot have the value that the theme has for its variable.
        Suggestion? CreateClass(string prefix, string name, string variable)
        {
            theme.TryGetValue(variable, out var value, out _);
            var start = ThemeNamespace.Find(variable)!.Prefix;
            var isColor = start == ThemeNamespace.Color;

            if (isColor && theme.Colors.TryGetValue(variable.Substring(ThemeNamespace.Color.Length), out var color))
            {
                var hex = Format(color);
                return new Suggestion(name, ReplaceColor(known[prefix + SampleColor].Detail, hex), hex);
            }

            var hint = isColor ? "color:"
                : start == ThemeNamespace.Text ? "length:"
                : start == ThemeNamespace.Font ? "family-name:"
                : string.Empty;

            if (Describe(prefix, variable, hint, null) is { } text)
            {
                // Masks do not know the color of the text. A shadow of the theme fits its classes, also with the word inset.
                return (ThemeNamespace.Find(variable) is not { IsShadow: true } && VariableClass.Check($"{prefix}({hint}{variable})", theme).State != VariableState.Valid) ||
                    (isColor && prefix.StartsWith("mask-", StringComparison.Ordinal))
                    ? null
                    : new Suggestion(name, text, null);
            }

            var (sample, original) = variable.StartsWith(ThemeNamespace.Spacing, StringComparison.Ordinal) ? (SampleSpacing, 16)
                : variable.StartsWith(ThemeNamespace.Container, StringComparison.Ordinal) ? (SampleContainer, samplePixels)
                : (SampleRadius, 6);
            var pixels = double.Parse(value.Text.Substring(0, value.Text.Length - "px".Length), CultureInfo.InvariantCulture);
            return new Suggestion(name, ReplaceNumber(known[prefix + sample].Detail, original, pixels), null);
        }

        string? Describe(string prefix, string variable, string hint, double? steps)
        {
            var isNegative = prefix[0] == '-';
            var start = isNegative ? 1 : 0;
            return new ThemeClass(prefix.Substring(start, prefix.Length - start - 1), isNegative, variable, hint, isNegative ? -steps : steps).Describe(theme);
        }

        // Null when the theme does not have the class any more.
        Suggestion? ApplyTo(Suggestion item)
        {
            if (item.Color is not null)
            {
                var prefix = Array.Find(colorPrefixes, start =>
                    item.Text.StartsWith(start, StringComparison.Ordinal) && defaults.Colors.ContainsKey(item.Text.Substring(start.Length)));
                return prefix is null ? item : ApplyVariable(prefix, ThemeNamespace.Color + item.Text.Substring(prefix.Length));
            }

            var end = item.Text.LastIndexOf('-') + 1;
            var (utility, value) = (item.Text.Substring(0, end), item.Text.Substring(end));

            if (stepPrefixes.Contains(utility) &&
                double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var steps))
            {
                return !names.Contains(ThemeNamespace.SpacingUnit) ? null
                    : steps == 0 || theme.SpacingUnit == defaults.SpacingUnit ? item
                    : theme.SpacingUnit is { } unit ? new Suggestion(item.Text, ReplaceNumber(item.Detail, steps * defaults.SpacingUnit!.Value, steps * unit), null)
                    : IsStepSupported(utility, steps) ? new Suggestion(item.Text, Describe(utility, ThemeNamespace.SpacingUnit, string.Empty, steps)!, null)
                    : null;
            }

            if (defaults.Containers.ContainsKey(value) && containerPrefixes.Contains(utility))
            {
                return ApplyVariable(utility, ThemeNamespace.Container + value);
            }

            if (item.Text == "ring" || (utility == "ring-" && value.All(char.IsDigit)))
            {
                return ApplyRing(item);
            }

            var other = Array.Find(otherPrefixes, start => item.Text.StartsWith(start.Prefix, StringComparison.Ordinal) &&
                start.Namespace + item.Text.Substring(start.Prefix.Length) is var name && HasDefault(name) && ThemeNamespace.Find(name)!.Prefix == start.Namespace);
            return other.Prefix is null ? ApplyDuration(item) : ApplyVariable(other.Prefix, other.Namespace + item.Text.Substring(other.Prefix.Length));

            Suggestion? ApplyVariable(string prefix, string variable)
            {
                defaults.TryGetValue(variable, out var original, out _);
                return !names.Contains(variable) ? null
                    : theme.TryGetValue(variable, out var current, out _) && current == original && !HasOtherParts(variable) ? item
                    : CreateClass(prefix, item.Text, variable);
            }
        }

        // A ring without a color class. The error list has a mistake in the two variables, which changes nothing here.
        Suggestion ApplyRing(Suggestion item)
        {
            var detail = item.Detail;

            if (item.Text == "ring" && names.Contains(ThemeNamespace.DefaultRingWidth))
            {
                if (Describe("ring-", ThemeNamespace.DefaultRingWidth, "length:", null) is { } text)
                {
                    return new Suggestion(item.Text, text, null);
                }

                theme.TryGetValue(ThemeNamespace.DefaultRingWidth, out var width, out _);
                var pixels = double.Parse(width.Text.Substring(0, width.Text.Length - "px".Length), CultureInfo.InvariantCulture);
                detail = pixels == 0 ? known["ring-0"].Detail : ReplaceNumber(detail, 1, pixels);
            }

            return names.Contains(ThemeNamespace.DefaultRingColor) && theme.TryGetValue(ThemeNamespace.DefaultRingColor, out var value, out _) && TailwindCssColorParser.TryParse(value.Text, out var color)
                ? new Suggestion(item.Text, detail.Replace(" Black", " " + Format(color)), null)
                : new Suggestion(item.Text, detail, null);
        }

        // The variables that belong to a font size or a font count too.
        bool HasOtherParts(string variable) => ThemeNamespace.PartsOf(variable).Any(part =>
            defaults.TryGetValue(variable + part.Suffix, out var original, out _) != theme.TryGetValue(variable + part.Suffix, out var current, out _) || current != original);

        bool IsStepSupported(string prefix, double steps)
        {
            var isNegative = prefix[0] == '-';
            var use = VariableUses.Find(prefix.Trim('-'), string.Empty)!;
            theme.TryGetValue(ThemeNamespace.SpacingUnit, out var unit, out _);
            return ThemeClass.Multiply(use, unit, isNegative ? -steps : steps) is { } length && (length.Type & use.Accepts) != 0;
        }

        // Transitions last as long as the theme says. A duration that is the same shows nothing.
        Suggestion ApplyDuration(Suggestion item)
        {
            var isDuration = item.Text.StartsWith("duration-", StringComparison.Ordinal);

            if (current == original || !(isDuration || item.Text == "transition" || item.Text.StartsWith("transition-", StringComparison.Ordinal)))
            {
                return item;
            }

            return !isDuration ? new Suggestion(item.Text, Replace(item.Detail, current), null)
                : !double.TryParse(item.Text.Substring("duration-".Length), NumberStyles.None, CultureInfo.InvariantCulture, out var own) ? item
                : new Suggestion(item.Text, own == current ? string.Empty : Replace(known["transition"].Detail, own) + " (with transition)", null);

            string Replace(string text, double value) => text.Replace($" {Format(original)}ms", $" {Format(value)}ms");
        }
    }

    /// <summary>
    /// The default duration of transitions. Without one, a transition ends at once.
    /// </summary>
    private static double FindMilliseconds(ThemeVariables theme)
    {
        theme.TryGetValue(ThemeNamespace.TransitionDuration, out var value, out _);
        var time = Time.Match(value.Text ?? string.Empty);
        return !time.Success ? 0
            : double.Parse(time.Groups["number"].Value, CultureInfo.InvariantCulture) * (time.Groups["unit"].Length == 1 ? 1000 : 1);
    }

    /// <summary>
    /// The variables that can stand at the caret in Tw.Theme, or the values of the variable there. The VS Code extension has
    /// the same logic in classList.ts, and class-list/theme-suggestions.json tests both.
    /// </summary>
    public IReadOnlyList<Suggestion> SuggestForTheme(ThemeContext context, ThemeVariables theme)
    {
        if (context.Name is not { } name)
        {
            return Namespaces.Select(static item => CreateName(item.Text, item.Detail, null))
                .Concat(_theme.Where(static variable => variable.Name != ThemeNamespace.SpacingUnit).Select(static variable => CreateName(variable.Name, variable.Text, variable.Color)))
                .Concat(Namespaces.Select(static item => item.Text).Where(static start => start.EndsWith("-", StringComparison.Ordinal)).Append("--")
                    .Select(static start => CreateName(start + "*", "Takes these variables of the default theme away", null)))
                .ToArray();
        }

        var initial = new Suggestion(Initial, "Takes the variable away", null);

        if (name.EndsWith("*", StringComparison.Ordinal))
        {
            return [initial];
        }

        var isColor = name.StartsWith(ThemeNamespace.Color, StringComparison.Ordinal) || name == ThemeNamespace.DefaultRingColor;
        var own = _theme.Where(variable => variable.Name == name)
            .Select(static variable => new Suggestion(variable.Text, "Value in Tailwind's default theme", variable.Color));
        var references = SortNames(theme.Names)
            .Where(other => other != name && ThemeVariables.IsSameKind(name, other) && !theme.IsWrong(other))
            .Select(other => (Name: other, Value: theme.TryGetValue(other, out var value, out _) ? value : default))
            .Where(other => ThemeVariables.CanBe(name, other.Value))
            .Select(static other => new Suggestion($"var({other.Name})", other.Value.Text, other.Value.Text.StartsWith("#", StringComparison.Ordinal) ? other.Value.Text : null));

        return own
            .Append(initial)
            .Concat(references)
            .Concat(isColor ? _colors : [])
            .ToArray();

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
            Color = name.StartsWith(ThemeNamespace.Color, StringComparison.Ordinal) ? value : null;
        }

        public string Name { get; }

        public string Text { get; }

        public string? Color { get; }
    }
}
