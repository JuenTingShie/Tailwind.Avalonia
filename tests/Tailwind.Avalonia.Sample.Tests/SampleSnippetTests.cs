using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Tailwind.Avalonia.Sample.Docs;

namespace Tailwind.Avalonia.Sample.Tests;

/// <summary>
/// Code copied from a page must work on its own.
/// </summary>
public class SampleSnippetTests
{
    private const string Namespaces =
        "xmlns='https://github.com/avaloniaui' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' xmlns:tw='using:Tailwind.Avalonia'";

    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Snippets_Are_Valid_Axaml(string section, string page)
    {
        var problems = new List<string>();

        SampleHeadless.Run(() =>
        {
            foreach (var example in SamplePageTests.OpenShared(section, page).View.GetLogicalDescendants().OfType<DocsExample>())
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
}
