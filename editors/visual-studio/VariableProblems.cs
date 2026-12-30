using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// Finds classes that cannot use their theme variable. The build reports the same. The VS Code extension has the same logic
/// in variableClass.ts; problem-results.json in class-list tests both.
/// </summary>
internal static class VariableProblems
{
    /// <summary>
    /// Finds the classes of every tw:Tw.Class in an AXAML file whose variable the theme does not have or that has a wrong value.
    /// </summary>
    /// <param name="axaml">The text of the file.</param>
    /// <param name="theme">The theme of the app.</param>
    /// <param name="isWritten">Whether there is a tw:Tw.Theme with text. If not, the theme can be in C#.</param>
    public static IEnumerable<(string Message, int Start, int Length)> Find(string axaml, ThemeVariables theme, bool isWritten)
    {
        foreach (var (_, value) in ClassSorter.FindClassLists(axaml))
        {
            foreach (var (raw, start) in ClassSorter.SplitClasses(value.Value))
            {
                var item = new ParsedClass(raw, theme);
                var (state, problem) = VariableClass.Check(item.Utility, theme);

                // Nobody knows here which variables a theme in C# has. Only Tailwind's own have a known type.
                if (problem is not null && (isWritten || state != VariableState.Missing))
                {
                    yield return (VariableClass.Describe(item.Name, problem), value.Index + start, raw.Length);
                }
            }
        }
    }
}
