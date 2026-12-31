using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using TwClass.Sample.Docs;
using TwClass.Theme;

namespace TwClass.Sample.Tests;

/// <summary>
/// Keeps the prose on each page honest: a class listed under "Not implemented" must really be rejected by the
/// parser, and every class in a page's utility table must really be accepted.
/// </summary>
public partial class SampleDocsAccuracyTests
{
    private const string CustomProperty = "<custom-property>";

    // Placeholder → a concrete value that is valid wherever the placeholder is used on a docs page.
    private static readonly (string Placeholder, string Value)[] Fillers =
    [
        ("[rgb(r,g,b)]", "[rgb(14,165,233)]"), ("[hsl(h,s%,l%)]", "[hsl(199,89%,48%)]"), ("[oklch(l%_c_h)]", "[oklch(68%_0.15_237)]"),
        ("animate-[<value>]", "animate-[spin_3s_linear_infinite]"),
        ("[<weight>]", "[600]"), ("[<fraction>]", "[.5]"), ("[<angle>]", "[0.25turn]"), ("[<n>]", "[5]"),
        ("[<value>]", "[12px]"), ("[<px>]", "[3px]"), ("[#<hex>]", "[#ff0080]"), ("[<time>]", "[200ms]"),
        ("[<deg>deg]", "[12deg]"), ("<number>", "4"), ("<n>", "3"), ("<color>", "sky-500"), ("<deg>", "45"),
        ("<opacity>", "50"), ("<ms>", "150"), ("<0-100>", "50"), ("<0|1|2|4|8>", "2"), ("<fraction>", "1/2"),
    ];

    // One variable of each type. A class that takes a variable takes at least one of them.
    private static readonly string[] Variables =
    [
        "--my-tilt", "--my-alpha", "--my-name", "--my-feature", "--my-functions", "--my-gradient", "--my-colors",
        "--color-sky-500", "--spacing", "--leading-loose", "--shadow-2xs", "--ease-in", "--animate-spin", "--default-transition-duration", "--font-mono",
    ];

    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Not_Implemented_Lists_Only_Name_Unsupported_Classes(string section, string page)
    {
        var supported = new List<string>();

        SampleHeadless.Run(() =>
        {
            var view = SamplePageTests.OpenShared(section, page).View;

            foreach (var note in view.GetLogicalDescendants().OfType<DocsNote>().Where(n => n.Classes.Contains("gap")))
            {
                foreach (var text in note.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.Classes.Contains("docs-tableClass")))
                {
                    foreach (var token in ConcreteTokens(text.Text ?? string.Empty))
                    {
                        if (IsSupported(token))
                        {
                            supported.Add(token);
                        }
                    }
                }
            }
        });

        Assert.True(supported.Count == 0, "Listed as not implemented but the parser accepts: " + string.Join(", ", supported));
    }

    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Utility_Table_Classes_Are_Supported(string section, string page)
    {
        var rejected = new List<string>();

        SampleHeadless.Run(() =>
        {
            var view = SamplePageTests.OpenShared(section, page).View;

            foreach (var table in view.GetLogicalDescendants().OfType<DocsUtilityTable>())
            {
                if (table.Rows.Count == 0)
                {
                    rejected.Add("a utility table has no rows");
                }

                foreach (var row in table.Rows)
                {
                    var token = Fill(row.ClassName);

                    if (token is not null && !IsSupported(token))
                    {
                        rejected.Add($"{row.ClassName} (probed as {token})");
                    }
                }
            }
        });

        Assert.True(rejected.Count == 0, "Utility table rows the parser rejects: " + string.Join(", ", rejected));
    }

    /// <summary>
    /// The theme of the sample with a variable of every other type, for the classes with a custom property.
    /// </summary>
    private static readonly Lazy<ThemeVariables> ThemeWithEveryType = new(static () => ThemeVariables.Parse(
        Tw.GetTheme(Application.Current!) +
            "--my-name: opacity; --my-feature: \"tnum\"; --my-functions: rotate(12deg) scale(80%); " +
            "--my-gradient: linear-gradient(black, transparent); --my-colors: 25deg, red, teal;",
        static (problem, _, _) => Assert.Fail(problem)));

    private static bool IsSupported(string token)
    {
        if (!token.Contains(CustomProperty, StringComparison.Ordinal))
        {
            return ParserProbe.IsRecognized(token);
        }

        // Not with Tw.SetTheme, which updates every page that another test opened.
        var original = ThemeVariables.Current;
        ThemeVariables.Current = ThemeWithEveryType.Value;

        try
        {
            return Variables.Any(variable => ParserProbe.IsRecognized(token.Replace(CustomProperty, variable, StringComparison.Ordinal)));
        }
        finally
        {
            ThemeVariables.Current = original;
        }
    }

    internal static string? Fill(string className)
    {
        var token = className;

        foreach (var (placeholder, value) in Fillers)
        {
            token = token.Replace(placeholder, value, StringComparison.Ordinal);
        }

        // Rows that still carry a placeholder or prose are documentation, not a single probe-able class.
        return token.Replace(CustomProperty, string.Empty).Contains('<') || token.Contains(' ') || token.Contains("...") || token.Contains('*') ? null : token;
    }

    internal static IEnumerable<string> ConcreteTokens(string text)
    {
        foreach (Match match in TokenPattern().Matches(text))
        {
            var token = match.Value;

            if (token.Contains("...") || token.Contains('*') || token.Replace(CustomProperty, string.Empty).Contains('<') || (token.StartsWith('-') && token.IndexOf('-', 1) < 0))
            {
                continue;
            }

            yield return token;
        }
    }

    // Anything that looks like one Tailwind class: an optional minus or @, optional variant prefixes, a dashed name, optional [arbitrary] or (variable) part.
    [GeneratedRegex(@"(?<![\w\[@-])[-@]?(?:[a-z0-9-]+:)*[a-z][a-z0-9.%/-]*(?:\[[^\]\s]*\]|\([a-z-]*:?<custom-property>\))?(?:/\d+)?")]
    private static partial Regex TokenPattern();
}
