using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using TwClass.Sample.Docs;

namespace TwClass.Sample.Tests;

/// <summary>
/// Code copied from a page must work on its own, and its text must be readable without installed fonts.
/// </summary>
public class SampleSnippetTests
{
    private const string Namespaces =
        "xmlns='https://github.com/avaloniaui' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' xmlns:tw='using:TwClass'";

    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Snippets_Are_Valid_Axaml(string section, string page)
    {
        var problems = new List<string>();

        SampleHeadless.Run(() =>
        {
            foreach (var example in SamplePageTests.OpenShared(section, page).View.GetLogicalDescendants().OfType<DocsExample>()
                .Where(static example => example.CodeLabel == "AXAML"))
            {
                foreach (var snippet in example.Snippets)
                {
                    foreach (var element in XElement.Parse($"<root {Namespaces}>{snippet}</root>").Descendants())
                    {
                        Check(element, problems);
                    }
                }
            }
        });

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static void Check(XElement element, List<string> problems)
    {
        var name = element.Name.LocalName;

        if (name.Contains('.'))
        {
            return;
        }

        if (name is nameof(Style) or nameof(Setter))
        {
            return;
        }

        var type = typeof(Control).Assembly.GetExportedTypes().FirstOrDefault(t => t.Name == name && t.IsAssignableTo(typeof(AvaloniaObject)));

        if (type is null)
        {
            problems.Add($"{name} is not an Avalonia element");
            return;
        }

        if (type == typeof(Image) && element.Attribute("Source") is null)
        {
            problems.Add($"{element} has no picture");
        }

        if ((type.IsAssignableTo(typeof(Decorator)) || type.IsAssignableTo(typeof(ContentControl))) && element.Elements().Count(e => !e.Name.LocalName.Contains('.')) > 1)
        {
            problems.Add($"{name} takes one child only: {element}");
        }
    }

    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Text_Has_Glyphs_In_The_Font_Of_The_Website(string section, string page)
    {
        var problems = new List<string>();

        SampleHeadless.Run(() =>
        {
            var inter = new Typeface("fonts:Inter#Inter").GlyphTypeface;

            foreach (var node in SamplePageTests.OpenShared(section, page).View.GetLogicalDescendants())
            {
                var text = node switch
                {
                    TextBlock block => block.Text,
                    Run run => run.Text,
                    TextBox box => box.Text + box.PlaceholderText,
                    ContentControl { Content: string content } => content,
                    _ => null,
                };

                foreach (var rune in (text ?? string.Empty).EnumerateRunes())
                {
                    if (rune.Value >= ' ' && !inter.CharacterToGlyphMap.ContainsGlyph(rune.Value))
                    {
                        problems.Add($"U+{rune.Value:X4} in \"{text}\"");
                    }
                }
            }
        });

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}
