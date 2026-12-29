using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// Finds classes that have no effect. The VS Code extension has the same logic in overriddenClasses.ts;
/// overridden-cases.json in class-list tests both.
/// </summary>
internal static class OverriddenClasses
{
    /// <summary>
    /// Finds the classes of every tw:Tw.Class in an AXAML file that have no effect, because others with the same variants set
    /// all of their properties: p-2 in "p-4 p-2". In "p-4 pt-2" both count.
    /// </summary>
    public static IEnumerable<(string Message, int Start, int Length)> Find(string axaml, ThemeVariables theme, ClassList list)
    {
        foreach (var (_, value) in ClassSorter.FindClassLists(axaml))
        {
            var classes = ClassSorter.SplitClasses(value.Value)
                .Select(item => (Class: new ParsedClass(item.Raw, theme), Start: value.Index + item.Start))
                .Where(item => item.Class.Pattern is not null && list.Names.Contains(item.Class.Utility))
                .ToArray();

            // The class that wins for each property. Other variants can apply at other times or to other elements.
            var winners = new Dictionary<string, ParsedClass>(StringComparer.Ordinal);

            foreach (var (item, _) in classes)
            {
                foreach (var property in PropertiesOf(item))
                {
                    if (!winners.TryGetValue(property, out var winner) || CompareStrength(item, winner) > 0)
                    {
                        winners[property] = item;
                    }
                }
            }

            foreach (var (item, start) in classes)
            {
                var others = PropertiesOf(item).Select(property => winners[property].Name).Distinct().ToArray();

                // A class that is written twice wins with one of the two, and sorting takes the other one away.
                if (others.Length > 0 && !others.Contains(item.Name))
                {
                    var names = string.Join(" and ", others.Select(static name => $"'{name}'"));
                    yield return ($"'{item.Name}' has no effect, because {names} {(others.Length == 1 ? "sets" : "set")} the same.", start, item.Raw.Length);
                }
            }
        }
    }

    private static IEnumerable<string> PropertiesOf(ParsedClass item) =>
        ClassOrder.PropertiesOf(item.Utility, item.Pattern!).Select(property => item.Prefix + property);

    private static int CompareStrength(ParsedClass left, ParsedClass right) =>
        left.IsImportant != right.IsImportant ? left.IsImportant.CompareTo(right.IsImportant) : left.CompareTo(right);
}
