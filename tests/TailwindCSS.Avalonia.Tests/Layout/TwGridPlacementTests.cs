using Avalonia.Controls;

namespace TailwindCSS.Avalonia.Tests.Layout;

/// <summary>
/// Checks which track and span the grid line classes give a child of a grid with four columns and rows.
/// </summary>
public class TwGridPlacementTests
{
    private static Border ChildOf(Grid grid, string classes)
    {
        var child = new Border();
        grid.Children.Add(child);
        Tw.SetClass(child, classes);
        return child;
    }

    private static Grid FourByFour()
    {
        var grid = new Grid();
        Tw.SetClass(grid, "grid-cols-4 grid-rows-4");
        return grid;
    }

    [Theory]
    [InlineData("{0}-3", 2, 1)]
    [InlineData("-{0}-2", 3, 1)]
    [InlineData("{0}-start-2", 1, 1)]
    [InlineData("{0}-start-[2]", 1, 1)]
    [InlineData("-{0}-start-2", 3, 1)]
    [InlineData("-{0}-start-[2]", 3, 1)]
    [InlineData("{0}-start-[-2]", 3, 1)]
    [InlineData("{0}-end-3", 1, 1)]
    [InlineData("-{0}-end-1", 3, 1)]
    [InlineData("{0}-start-2 {0}-end-4", 1, 2)]
    [InlineData("{0}-start-2 -{0}-end-1", 1, 3)]
    [InlineData("{0}-start-4 {0}-end-2", 1, 2)]
    [InlineData("{0}-start-2 {0}-end-2", 1, 1)]
    [InlineData("{0}-span-2 {0}-end-4", 1, 2)]
    [InlineData("{0}-end-4 {0}-span-2", 1, 2)]
    [InlineData("{0}-span-[3]", 0, 3)]
    [InlineData("{0}-start-2 {0}-span-2", 1, 2)]
    [InlineData("{0}-start-2 {0}-end-[span_2]", 1, 2)]
    [InlineData("{0}-start-2 {0}-end-4 {0}-end-auto", 1, 1)]
    [InlineData("{0}-start-2 {0}-3", 1, 1)]
    [InlineData("{0}-[2/4]", 1, 2)]
    [InlineData("{0}-[2/-1]", 1, 3)]
    [InlineData("{0}-[2_/_span_2]", 1, 2)]
    [InlineData("{0}-[span_2/4]", 1, 2)]
    [InlineData("{0}-[span_3]", 0, 3)]
    [InlineData("{0}-[auto/span_3]", 0, 3)]
    [InlineData("{0}-[2]", 1, 1)]
    [InlineData("{0}-span-full {0}-end-3", 0, 2)]
    [InlineData("-{0}-start-9", 0, 1)]
    [InlineData("{0}-end-1", 0, 1)]
    [InlineData("{0}-auto", 0, 1)]
    [InlineData("{0}-[auto]", 0, 1)]
    [InlineData("{0}-start-2 {0}-auto", 1, 1)]
    [InlineData("{0}-span-2 {0}-start-auto", 0, 2)]
    [InlineData("{0}-start-3 {0}-start-auto", 0, 1)]
    [InlineData("{0}-span-full {0}-start-2", 1, 3)]
    public void Lines_Become_A_Track_And_A_Span(string classes, int track, int span)
    {
        var column = ChildOf(FourByFour(), string.Format(classes, "col"));
        var row = ChildOf(FourByFour(), string.Format(classes, "row"));

        Assert.Equal((track, span), (Grid.GetColumn(column), Grid.GetColumnSpan(column)));
        Assert.Equal((track, span), (Grid.GetRow(row), Grid.GetRowSpan(row)));
        Assert.Equal((0, 1), (Grid.GetRow(column), Grid.GetRowSpan(column)));
    }

    [Theory]
    [InlineData("col-0")]
    [InlineData("col-end-0")]
    [InlineData("col-start-1001")]
    [InlineData("col-[]")]
    [InlineData("col-[2/3/4]")]
    [InlineData("col-[2/]")]
    [InlineData("col-[header]")]
    [InlineData("col-[2")]
    [InlineData("col-[span_0]")]
    [InlineData("col-[span_-2]")]
    [InlineData("-col-[2/3]")]
    [InlineData("-col-[-2]")]
    [InlineData("-col-[span_2]")]
    [InlineData("-col-span-2")]
    [InlineData("-col-end-auto")]
    [InlineData("-col-auto")]
    [InlineData("-col-start-auto")]
    [InlineData("col-start-auto")]
    [InlineData("col-span-[full]")]
    [InlineData("col-3.5")]
    public void Invalid_Lines_Change_Nothing(string classes)
    {
        var child = new Border();
        Grid.SetColumn(child, 2);
        Grid.SetColumnSpan(child, 2);

        Tw.SetClass(child, classes);

        Assert.Equal((2, 2), (Grid.GetColumn(child), Grid.GetColumnSpan(child)));
    }

    [Fact]
    public void A_Span_Alone_Leaves_The_Track_To_The_Element()
    {
        var child = new Border();
        Grid.SetColumn(child, 1);

        Tw.SetClass(child, "col-span-full");
        Assert.Equal(1, Grid.GetColumn(child));

        Tw.SetClass(child, null);
        Assert.Equal((1, 1), (Grid.GetColumn(child), Grid.GetColumnSpan(child)));
    }
}
