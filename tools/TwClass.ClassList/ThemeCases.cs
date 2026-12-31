using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia;
using TwClass.Colors;
using TwClass.Theme;

namespace TwClass.ClassList;

/// <summary>
/// Writes what the library makes of the themes in theme-cases.json. The editor extensions find mistakes and change the
/// class list with code of their own, and their tests compare it with this.
/// </summary>
internal sealed class ThemeCases(ClassListBuilder builder, ClassListResult list)
{
    /// <summary>
    /// A value of Tailwind's default theme for each namespace. A class or variant with a new name is tried wherever the
    /// value of its namespace works.
    /// </summary>
    private static readonly (string Token, string Namespace)[] Samples =
    [
        ("red-500", "--color-"), ("4", "--spacing-"), ("md", "--breakpoint-"), ("md", "--container-"), ("md", "--radius-"), ("md", "--blur-"),
        ("near", "--perspective-"), ("video", "--aspect-"), ("in", "--ease-"), ("spin", "--animate-"),
        ("sm", "--text-"), ("sans", "--font-"), ("bold", "--font-weight-"), ("wide", "--tracking-"), ("tight", "--leading-"),
        ("sm", "--shadow-"), ("sm", "--inset-shadow-"), ("sm", "--drop-shadow-"), ("sm", "--text-shadow-"),
    ];

    /// <summary>
    /// The variables of a theme as text: pixels, a color as #rrggbb, or else what CSS writes. Without those that have a value
    /// that their classes cannot have.
    /// </summary>
    public static Dictionary<string, string> Flatten(ThemeVariables theme)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);

        if (theme.SpacingUnit is { } unit)
        {
            values["--spacing"] = ToText(unit);
        }

        Add("--spacing-", theme.Spacings, ToText);
        Add("--breakpoint-", theme.Breakpoints, ToText);
        Add("--container-", theme.Containers, ToText);
        Add("--color-", theme.Colors, ValueText.ToHex);

        foreach (var name in theme.Names.Where(name => !ThemeVariables.IsOwnName(name) && !theme.IsWrong(name) && !values.ContainsKey(name)))
        {
            theme.TryGetValue(name, out var value, out _);
            values[name] = value.Type == CssTypes.Length && ThemeNamespace.Find(name)!.Kind == "a length" && value.Text.EndsWith("px", StringComparison.Ordinal)
                ? ToText(double.Parse(value.Text[..^2], CultureInfo.InvariantCulture))
                : ThemeNamespace.Find(name) is { IsColor: true } && TailwindCssColorParser.TryParse(value.Text, out var color) ? ValueText.ToHex(color)
                : value.Text;
        }

        return values;

        void Add<T>(string prefix, IReadOnlyDictionary<string, T> variables, Func<T, string> format)
        {
            foreach (var (name, value) in variables)
            {
                values[prefix + name] = format(value);
            }
        }

        static string ToText(double value) => Math.Round(value, 2).ToString(CultureInfo.InvariantCulture);
    }

    public string Build(IEnumerable<ThemeCase> cases) =>
        new StringBuilder().Append("[\n").AppendJoin(",\n", cases.Select(Describe)).Append("\n]\n").ToString();

    private string Describe(ThemeCase item)
    {
        var problems = new List<string>();
        var original = Flatten(ThemeVariables.Parse(null, static (_, _, _) => { }));
        var theme = Flatten(ThemeVariables.Parse(
            item.Text, (message, start, length) => problems.Add($"[{start}, {length}, {ClassListBuilder.Quote(message)}]")));

        var text = new StringBuilder()
            .Append("{ \"name\": ").Append(ClassListBuilder.Quote(item.Name))
            .Append(",\n\"text\": ").Append(ClassListBuilder.Quote(item.Text));
        AppendList("problems", problems);
        AppendList("changed", theme.Where(entry => original.GetValueOrDefault(entry.Key) != entry.Value)
            .Select(static entry => $"[{ClassListBuilder.Quote(entry.Key)}, {ClassListBuilder.Quote(entry.Value)}]"));
        AppendList("removed", original.Keys.Where(name => !theme.ContainsKey(name)).Select(ClassListBuilder.Quote));

        if (item.Classes is { } pattern)
        {
            var filter = new Regex(pattern, RegexOptions.CultureInvariant);
            var newNames = theme.Keys.Where(name => !original.ContainsKey(name)).ToArray();

            // The other namespaces have no variable in the default theme, so their classes follow from the table.
            var otherNames = newNames.Where(static name => ThemeNamespace.Find(name) is { IsOther: true }).SelectMany(name =>
                from root in VariableUses.Known.Keys
                from item in ThemeClass.NamespacesOf(root)
                where item.Prefix == ThemeNamespace.Find(name)!.Prefix
                from sign in new[] { string.Empty, "-" }
                where list.Classes.Keys.Any(other => other.StartsWith($"{sign}{root}-", StringComparison.Ordinal))
                select $"{sign}{root}-{(item.Prefix.EndsWith("shadow-", StringComparison.Ordinal) ? name[item.Prefix.Length..] : name[item.Prefix.Length..].Replace('_', '.'))}").ToArray();

            Tw.SetTheme(Application.Current!, item.Text);
            // The two variants that only take colors are not about the theme.
            var variants = list.Variants.Where(static entry => entry.Key is not ("selection" or "placeholder")).ToDictionary(StringComparer.Ordinal);
            AppendDifference("Variants", variants, builder.DescribeVariants);
            AppendDifference("Classes", list.Classes, builder.DescribeClasses);
            Tw.SetTheme(Application.Current!, null);

            void AppendDifference(string title, Dictionary<string, string> before, Func<IEnumerable<string>, Dictionary<string, string>> describe)
            {
                var names = before.Keys.Concat(before.Keys.SelectMany(WithNewNames)).Concat(title == "Classes" ? otherNames : []).Distinct().Where(name => filter.IsMatch(name)).ToArray();
                var after = describe(names);
                AppendList("changed" + title, after.Where(entry => before.GetValueOrDefault(entry.Key) != entry.Value).Select(static entry => entry.Value));
                AppendList("removed" + title, names.Where(name => before.ContainsKey(name) && !after.ContainsKey(name)).Select(ClassListBuilder.Quote));
            }

            IEnumerable<string> WithNewNames(string name) =>
                from sample in Samples
                let token = sample.Token
                where name.EndsWith(token, StringComparison.Ordinal) && (name.Length == token.Length || name[^(token.Length + 1)] is '-' or '@')
                from newName in newNames
                where ThemeNamespace.Find(newName) is { Suffix.Length: 0 } found && found.Prefix == sample.Namespace
                let value = newName[sample.Namespace.Length..]
                // As in Tailwind, a variable with an underscore is for a class with a dot. The editors suggest that one.
                select name[..^token.Length] + (sample.Namespace == "--color-" || sample.Namespace.EndsWith("shadow-", StringComparison.Ordinal) ? value : value.Replace('_', '.'));

            text.Append(",\n\"filter\": ").Append(ClassListBuilder.Quote(pattern));
        }

        return text.Append(" }").ToString();

        // One entry per line, so a change to one class is one changed line.
        void AppendList(string title, IEnumerable<string> lines)
        {
            var entries = lines.ToArray();
            text.Append($",\n\"{title}\": [");

            if (entries.Length > 0)
            {
                text.Append('\n').AppendJoin(",\n", entries).Append('\n');
            }

            text.Append(']');
        }
    }
}
