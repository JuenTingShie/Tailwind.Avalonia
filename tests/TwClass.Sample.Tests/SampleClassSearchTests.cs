using Avalonia.LogicalTree;
using TwClass.Sample.Docs;

namespace TwClass.Sample.Tests;

public class SampleClassSearchTests
{
    [Theory]
    [InlineData("p-4", "padding")]
    [InlineData("p-", "padding")]
    [InlineData("P-4", "padding")]
    [InlineData("px-[12px]", "padding")]
    [InlineData("-mt-4", "margin")]
    [InlineData("w-1/2", "width")]
    [InlineData("text-2xl", "font-size")]
    [InlineData("text-red-500", "color")]
    [InlineData("border-t-2", "border-width")]
    [InlineData("items-center", "align-items")]
    [InlineData("overflow-x-hidden", "overflow")]
    [InlineData("cursor-nesw-resize", "cursor")]
    [InlineData("bg-linear-45", "background-image")]
    [InlineData("bg-linear-to-br", "background-image")]
    [InlineData("text-sm/6", "font-size")]
    [InlineData("dark:bg-black", "Dark mode")]
    [InlineData("hover:bg-sky-700", "Hover, focus, and other states")]
    [InlineData("blur-sm", "filter: blur()")]
    [InlineData("backdrop-blur-sm", "backdrop-filter: blur()")]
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
    [InlineData("Foreground", "color")]
    [InlineData("text color", "color")]
    [InlineData("font bold", "font-weight")]
    [InlineData("button", "Hover, focus, and other states")]
    [InlineData("rounded corners", "Card")]
    [InlineData("float-left", "float")]
    [InlineData("select-none", "user-select")]
    [InlineData("TWCLASS002", "Editor setup")]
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
