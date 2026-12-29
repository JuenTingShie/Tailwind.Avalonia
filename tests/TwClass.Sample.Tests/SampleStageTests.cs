using Avalonia.Controls;
using Avalonia.VisualTree;
using TwClass.Sample.Docs;

namespace TwClass.Sample.Tests;

/// <summary>
/// Checks the examples as the web site shows them: each on its own, without the page around it.
/// </summary>
public class SampleStageTests
{
    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Every_Example_Can_Be_Shown_On_Its_Own(string section, string page)
    {
        SampleHeadless.Run(() =>
        {
            var count = DocsBlocks.Live(DocsBlocks.PageOf(Create(section, page))).Count;

            foreach (var width in new[] { 898, 356 })
            {
                for (var number = 0; number < count; number++)
                {
                    var (window, stage, height) = Show(section, page, number, width);

                    Assert.True(height > 0, $"example {number} has no height at {width}");
                    Assert.Equal(width, stage.GetVisualChildren().OfType<Control>().Single().Bounds.Width);
                    window.Close();
                }
            }
        });
    }

    [Fact]
    public void Every_Example_Of_A_Page_Is_Live()
    {
        SampleHeadless.Run(() =>
        {
            foreach (var page in SampleCatalog.Pages)
            {
                var docs = DocsBlocks.PageOf(SamplePageTests.OpenShared(page.Section, page.Title).View);
                var shown = docs.GetVisualDescendants().OfType<DocsExample>().Where(static example => example.Content is not null);

                Assert.Equal(shown, DocsBlocks.Live(docs).OfType<DocsExample>());
            }
        });
    }

    [Fact]
    public void Styles_Of_The_Page_Reach_The_Example()
    {
        SampleHeadless.Run(() =>
        {
            var view = Create("Layout", "object-position");
            Assert.NotEmpty(view.Styles);

            var stage = new DocsStage(view, DocsBlocks.Live(DocsBlocks.PageOf(view))[0]);

            Assert.NotEmpty(stage.Styles);
            Assert.Empty(view.Styles);
        });
    }

    [Theory]
    [InlineData("md:p-8", true)]
    [InlineData("p-4 dark:lg:p-8", true)]
    [InlineData("max-sm:hidden", true)]
    [InlineData("3xl:p-8", true)]
    [InlineData("min-[700px]:p-8", true)]
    [InlineData("portrait:p-8", true)]
    [InlineData("h-[20vh]", true)]
    [InlineData("w-dvw", true)]
    [InlineData("container", true)]
    [InlineData("p-4 hover:p-8", false)]
    [InlineData("@container @md:p-8", false)]
    [InlineData("max-w-md rounded-lg", false)]
    public void Finds_Classes_That_Look_At_The_Window(string classes, bool expected)
    {
        SampleHeadless.Run(() =>
        {
            var child = new Border();
            Tw.SetClass(child, classes);

            Assert.Equal(expected, DocsBlocks.UsesWindow(new Panel { Children = { child } }));
        });
    }

    private static Control Create(string section, string page) =>
        SampleCatalog.Pages.Single(candidate => candidate.Section == section && candidate.Title == page).Create();

    private static (Window Window, DocsStage Stage, int Height) Show(string section, string page, int number, double width)
    {
        var height = 0;
        var view = Create(section, page);
        var stage = new DocsStage(view, DocsBlocks.Live(DocsBlocks.PageOf(view))[number])
        {
            StageWidth = width,
            HeightChanged = reported => height = reported,
        };
        var window = new Window { Width = 1280, Height = 900, Content = stage };
        window.Show();
        window.UpdateLayout();
        return (window, stage, height);
    }
}
