using Avalonia.LogicalTree;
using TailwindCSS.Avalonia.Sample.Docs;

namespace TailwindCSS.Avalonia.Sample.Tests;

public class SampleClassSearchTests
{
    [Theory]
    [InlineData("p-4", "Padding")]
    [InlineData("p-", "Padding")]
    [InlineData("P-4", "Padding")]
    [InlineData("px-[12px]", "Padding")]
    [InlineData("-mt-4", "Margin")]
    [InlineData("w-1/2", "Width")]
    [InlineData("text-2xl", "Font size")]
    [InlineData("text-red-500", "Colors")]
    [InlineData("border-t-2", "Width")]
    [InlineData("items-center", "Items alignment")]
    [InlineData("overflow-x-hidden", "Overflow")]
    [InlineData("cursor-nesw-resize", "Cursor")]
    [InlineData("bg-linear-45", "Gradients")]
    [InlineData("bg-linear-to-br", "Gradients")]
    [InlineData("text-sm/6", "Font size")]
    [InlineData("dark:bg-black", "Dark mode")]
    [InlineData("hover:bg-sky-700", "Pseudo-class variants")]
    public void A_Class_Finds_Its_Page_First(string query, string title)
    {
        var pages = SampleClassIndex.Find(query);

        Assert.Equal(title, SampleCatalog.Pages.First(page => pages.Contains(page.TypeName)).Title);
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData("nonsense:p-4")]
    [InlineData(":")]
    public void Other_Text_Finds_Nothing(string query) => Assert.Empty(SampleClassIndex.Find(query));

    [Theory]
    [InlineData("Foreground", "Colors")]
    [InlineData("text color", "Colors")]
    [InlineData("font bold", "Font weight")]
    [InlineData("button", "Pseudo-class variants")]
    [InlineData("rounded corners", "Card")]
    public void Words_Find_Pages_About_Them(string query, string title)
    {
        var pages = SampleClassIndex.FindWords(query);

        Assert.Contains(title, SampleCatalog.Pages.Where(page => pages.Contains(page.TypeName)).Select(page => page.Title));
        Assert.True(pages.Count < SampleCatalog.Pages.Count / 2, $"{pages.Count} pages");
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData("button nonsense")]
    [InlineData(":")]
    public void Unknown_Words_Find_Nothing(string query) => Assert.Empty(SampleClassIndex.FindWords(query));

    [Theory]
    [InlineData("px-<n> / py-<n>", "py-<n>")]
    [InlineData("items-start / end / center", "items-center")]
    [InlineData("overflow-x-auto / -scroll", "overflow-x-scroll")]
    [InlineData("bg-linear-to-t / tr", "bg-linear-to-tr")]
    [InlineData("transition / transition-all", "transition-all")]
    public void A_Row_With_Several_Classes_Is_Split(string row, string expected) =>
        Assert.Contains(expected, SampleClassIndex.SplitRow(row));

    // The index reads the AXAML sources, so this notices a page that is not embedded or rows it cannot read.
    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Every_Row_On_A_Page_Can_Be_Found(string section, string page)
    {
        var rows = new List<string>();

        SampleHeadless.Run(() => rows.AddRange(SamplePageTests.OpenShared(section, page).View.GetLogicalDescendants()
            .OfType<DocsUtilityTable>()
            .SelectMany(table => table.Rows)
            .SelectMany(row => row.ClassName.Split(" / "))));

        var typeName = SampleCatalog.Pages.Single(p => p.Section == section && p.Title == page).TypeName;

        Assert.All(rows, row => Assert.Contains(typeName, SampleClassIndex.Find(row)));
    }
}
