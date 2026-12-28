using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using TailwindCSS.Avalonia.Sample.Docs;

namespace TailwindCSS.Avalonia.Sample.Tests;

/// <summary>
/// Checks the order and alignment of the parts <see cref="DocsPage"/> puts on every page.
/// </summary>
public class SamplePageLayoutTests
{
    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Reference_Comes_First_And_Notes_Last(string section, string page)
    {
        SampleHeadless.Run(() =>
        {
            var view = SamplePageTests.OpenShared(section, page).View;
            var firstExample = view.GetVisualDescendants().OfType<DocsSection>().Min(example => Top(example, view));
            var lastExample = view.GetVisualDescendants().OfType<DocsSection>().Max(example => Top(example, view));
            var table = view.GetVisualDescendants().OfType<DocsUtilityTable>().SingleOrDefault();
            var notes = view.GetVisualDescendants().OfType<Control>()
                .Where(control => control is DocsNote && control.FindAncestorOfType<DocsSection>() is null)
                .Select(control => Top(control, view))
                .ToList();

            Assert.True(table is null || Top(table, view) < firstExample);
            Assert.All(notes, top => Assert.True(top > lastExample));
        });
    }

    [Theory]
    [InlineData(1280, 900, 1)]
    [InlineData(390, 844, 3)]
    public void Page_Title_Has_Room_For_Letters_Below_The_Baseline(double width, double height, double scaling)
    {
        SampleHeadless.Run(() =>
        {
            var shell = new SampleShell();
            var window = new Window { Width = width, Height = height, Content = shell };
            window.Show();
            window.SetRenderScaling(scaling);
            var view = shell.Navigate("Spacing", "Padding");
            var docsPage = view.GetVisualDescendants().OfType<DocsPage>().First();

            foreach (var text in new[] { "Padding", "Padding, typography and grouping of every page in a long title that wraps to a second line" })
            {
                docsPage.Title = text;
                window.UpdateLayout();
                var title = view.GetVisualDescendants().OfType<TextBlock>().First(t => t.Classes.Contains("docs-pageTitle"));

                foreach (var line in title.TextLayout.TextLines)
                {
                    var metrics = line.TextRuns.OfType<ShapedTextRun>().First().TextMetrics;
                    Assert.True(line.Height >= metrics.Descent - metrics.Ascent, $"\"{text}\": a line is {line.Height:0.0} high but the font needs {metrics.Descent - metrics.Ascent:0.0}");
                }
            }

            window.Close();
        });
    }

    [Theory]
    [InlineData("Spacing", "Padding")]
    [InlineData("Transforms", "Transform")]
    [InlineData("Layout", "Display")]
    public void Utility_Table_Lines_Up_Its_Columns(string section, string page)
    {
        SampleHeadless.Run(() =>
        {
            var view = SamplePageTests.Open(section, page);
            var table = view.GetVisualDescendants().OfType<DocsUtilityTable>().First();

            foreach (var expand in new[] { false, true })
            {
                if (expand)
                {
                    table.CollapsedRowCount = int.MaxValue;
                    TopLevel.GetTopLevel(view)!.UpdateLayout();
                }

                var starts = table.GetVisualDescendants().OfType<TextBlock>()
                    .Where(t => t.Classes.Contains("docs-tableStyle") || t is { Text: "Styles" })
                    .Select(t => Math.Round(t.TranslatePoint(default, table)!.Value.X))
                    .ToList();

                Assert.True(starts.Count > 1);
                Assert.Single(starts.Distinct());
            }
        });
    }

    private static double Top(Visual control, Visual page) => control.TranslatePoint(default, page)!.Value.Y;
}
