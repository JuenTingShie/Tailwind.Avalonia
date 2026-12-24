using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Tailwind.Avalonia.Sample.Docs;

namespace Tailwind.Avalonia.Sample.Tests;

/// <summary>
/// Checks the order and alignment of the parts <see cref="DocsPage"/> puts on every page.
/// </summary>
public class SamplePageLayoutTests
{
    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Examples_Come_Before_The_Reference(string section, string page)
    {
        SampleHeadless.Run(() =>
        {
            var view = SamplePageTests.OpenShared(section, page).View;
            var firstExample = view.GetVisualDescendants().OfType<DocsSection>().Min(example => Top(example, view));
            var lastExample = view.GetVisualDescendants().OfType<DocsSection>().Max(example => Top(example, view));
            var reference = view.GetVisualDescendants().OfType<Control>()
                .Where(control => control is DocsUtilityTable || (control is DocsNote && control.FindAncestorOfType<DocsSection>() is null))
                .Select(control => Top(control, view))
                .ToList();

            Assert.All(reference, top => Assert.True(top > lastExample));
            Assert.True(firstExample < 900, $"the first example starts at {firstExample:0}");
        });
    }

    private static double Top(Visual control, Visual page) => control.TranslatePoint(default, page)!.Value.Y;
}
