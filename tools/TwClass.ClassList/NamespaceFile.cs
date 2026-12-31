using System.Text;
using TwClass.Theme;

namespace TwClass.ClassList;

/// <summary>
/// Writes the table of ThemeNamespace.cs for the VS Code extension.
/// </summary>
internal static class NamespaceFile
{
    public static string Build()
    {
        var text = new StringBuilder("""
            // Written by tools/TwClass.ClassList from src/TwClass/Theme/ThemeNamespace.cs, which explains it. Do not change it by hand.

            /** The variables with one start, or one variable. */
            export interface ThemeNamespace {
              prefix: string;
              kind: string;
              /** The start of a class that takes the variables. */
              root?: string;
              hint?: string;
              /** The end of the names, for a variable that belongs to another one. */
              suffix?: string;
              /** Whether Tailwind's documentation does not list it. */
              isOther?: boolean;
            }

            export const themeNamespaces: ThemeNamespace[] = [

            """.ReplaceLineEndings("\n"));

        AddNamespaces(ThemeNamespace.All);
        text.Append("];\n\n/** The variables that belong to another one, by their end: --text-huge--line-height. */\nexport const themeParts: ThemeNamespace[] = [\n");
        AddNamespaces(ThemeNamespace.Parts);
        text.Append("];\n\n/** The namespaces that each class takes, with the hint for a variable in parentheses. The first one counts. */\n")
            .Append("export const classNamespaces: Readonly<Record<string, readonly (readonly [prefix: string, hint: string])[]>> = {\n");

        foreach (var root in VariableUses.Known.Keys.Where(static name => !name.Contains(':')))
        {
            if (ThemeClass.NamespacesOf(root) is { Count: > 0 } found)
            {
                text.Append($"  {Quote(root)}: [{string.Join(", ", found.Select(static item => $"[{Quote(item.Prefix)}, {Quote(item.Hint.TrimEnd(':'))}]"))}],\n");
            }
        }

        text.Append("};\n\n/** The names that are other classes, by the start that they share. */\nexport const otherClassNames: Readonly<Record<string, readonly string[]>> = {\n");

        foreach (var (root, names) in ThemeClass.OtherNames)
        {
            text.Append($"  {Quote(root)}: [{string.Join(", ", names.Select(Quote))}],\n");
        }

        text.Append("};\n\n/** What to write in a theme and what it is for, in the order in which it is suggested. */\n")
            .Append("export const themeSuggestions: readonly (readonly [name: string, detail: string])[] = [\n");

        foreach (var (name, description) in ThemeNamespace.Suggestions)
        {
            text.Append($"  [{Quote(name)}, {Quote(description)}],\n");
        }

        return text.Append("];\n").ToString();

        void AddNamespaces(IEnumerable<ThemeNamespace> items)
        {
            foreach (var item in items)
            {
                text.Append($"  {{ prefix: {Quote(item.Prefix)}, kind: {Quote(item.Kind)}")
                    .Append(item.Root is null ? string.Empty : $", root: {Quote(item.Root)}")
                    .Append(item.Hint.Length == 0 ? string.Empty : $", hint: {Quote(item.Hint)}")
                    .Append(item.Suffix.Length == 0 ? string.Empty : $", suffix: {Quote(item.Suffix)}")
                    .Append(item.IsOther ? ", isOther: true" : string.Empty)
                    .Append(" },\n");
            }
        }

        static string Quote(string text) => $"'{text.Replace("'", "\\'", StringComparison.Ordinal)}'";
    }
}
