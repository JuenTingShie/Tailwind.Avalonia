using Avalonia.Controls;
using Avalonia.Layout;

namespace TailwindCSS.Avalonia.PlatformTests.Layout;

/// <summary>
/// Lays grids out in a window and checks the tracks and lines that follow the size and the definitions of the grid.
/// </summary>
public class TwGridLayoutTests
{
    private static double[] WidthsOf(Grid grid) => grid.ColumnDefinitions.Select(static column => column.ActualWidth).ToArray();

    [Theory]
    [InlineData("grid-cols-[25%_1fr]", 100, 300)]
    [InlineData("grid-cols-[1fr_12.5%]", 350, 50)]
    [InlineData("grid-cols-[minmax(50%,1fr)_3fr]", 200, 200)]
    [InlineData("grid-cols-[minmax(10px,25%)_1fr]", 100, 300)]
    [InlineData("grid-cols-[fit-content(10%)_1fr]", 40, 360)]
    [InlineData("grid-cols-[0%_1fr]", 0, 400)]
    [InlineData("grid-cols-[0px_1fr]", 0, 400)]
    [InlineData("grid-cols-[10%_1fr]", 40, 360)]
    public void Percentages_Are_A_Part_Of_The_Grid(string classes, double first, double second) => HeadlessPlatformFixture.Run(() =>
    {
        var grid = new Grid { Children = { new Border { Width = 60 } } };
        Tw.SetClass(grid, classes);

        var window = LayoutWindow.Show(new Border { Width = 400, Height = 200, Child = grid });

        Assert.Equal([first, second], WidthsOf(grid));
        window.Close();
    });

    [Fact]
    public void Percentages_Follow_The_Grid_And_Keep_Its_Own_Definitions() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = new Grid { RowDefinitions = new RowDefinitions("7,*") };
        var parent = new Border { Width = 400, Height = 200, Child = grid };
        Tw.SetClass(grid, "grid-rows-[25%_1fr]");
        var window = LayoutWindow.Show(parent);
        Assert.Equal(50, grid.RowDefinitions[0].ActualHeight);

        parent.Height = 400;
        LayoutWindow.Settle(window);
        Assert.Equal(100, grid.RowDefinitions[0].ActualHeight);

        Tw.SetClass(grid, null);
        Assert.Equal([7d, 1d], grid.RowDefinitions.Select(static row => row.Height.Value));
        window.Close();
    });

    // The grid itself does not notice that a cell is in a track of another kind.
    [Fact]
    public void Another_Kind_Of_Track_Measures_The_Cells_Again() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = new Grid { Children = { new Border { Width = 60 } } };
        Tw.SetClass(grid, "grid-cols-[auto_1fr]");
        var window = LayoutWindow.Show(new Border { Width = 400, Child = grid });
        Assert.Equal([60, 340], WidthsOf(grid));

        Tw.SetClass(grid, "grid-cols-[40px_1fr]");
        LayoutWindow.Settle(window);
        Assert.Equal([40, 360], WidthsOf(grid));

        Tw.SetClass(grid, "grid-cols-[auto_1fr]");
        LayoutWindow.Settle(window);
        Assert.Equal([60, 340], WidthsOf(grid));
        window.Close();
    });

    [Fact]
    public void A_Percentage_Of_An_Unlimited_Height_Is_Automatic() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = new Grid { Children = { new Border { Height = 30 } } };
        Tw.SetClass(grid, "grid-rows-[25%]");

        var window = LayoutWindow.Show(new ScrollViewer { Content = new StackPanel { Children = { grid } } });

        Assert.Equal((GridLength.Auto, 30), (grid.RowDefinitions[0].Height, grid.RowDefinitions[0].ActualHeight));
        window.Close();
    });

    [Fact]
    public void A_Grid_Sized_By_Its_Content_Is_Stable() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Left, Children = { new Border { Width = 60 } } };
        Tw.SetClass(grid, "grid-cols-[25%_auto]");
        var window = LayoutWindow.Show(new Border { Width = 400, Child = grid });
        LayoutWindow.Settle(window);
        LayoutWindow.Settle(window);

        Assert.Equal(100, grid.ColumnDefinitions[0].ActualWidth);
        window.Close();
    });

    [Fact]
    public void A_Line_From_The_End_Follows_The_Tracks_Of_The_Grid() => HeadlessPlatformFixture.Run(() =>
    {
        var child = new Border();
        Tw.SetClass(child, "col-start-2 -col-end-1");
        var grid = new Grid { Children = { child } };
        Tw.SetClass(grid, "grid-cols-3");
        var window = LayoutWindow.Show(grid);
        Assert.Equal((1, 2), (Grid.GetColumn(child), Grid.GetColumnSpan(child)));

        Tw.SetClass(grid, "grid-cols-6");
        LayoutWindow.Settle(window);
        Assert.Equal((1, 5), (Grid.GetColumn(child), Grid.GetColumnSpan(child)));
        window.Close();
    });

    [Fact]
    public void A_Variant_For_Both_Ends_Replaces_The_Single_Ends() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button();
        Tw.SetClass(button, "col-start-3 disabled:col-span-2 dark:col-1");
        Assert.Equal((2, 1), (Grid.GetColumn(button), Grid.GetColumnSpan(button)));

        var window = LayoutWindow.Show(new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), Children = { button } });
        button.IsEnabled = false;

        // grid-column: span 2 / span 2 leaves grid-column-start alone: Tailwind emits col-start-* after it.
        Assert.Equal(2, Grid.GetColumnSpan(button));
        window.Close();
    });

    [Fact]
    public void Resized_Columns_Keep_Their_Width_When_The_Grid_Or_The_Breakpoint_Changes() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = new Grid();
        Tw.SetClass(grid, "grid-cols-1 md:grid-cols-[25%_1fr_10%]");
        var parent = new Border { Width = 400, Child = grid };
        var window = LayoutWindow.Show(parent);
        window.Width = 1000;
        LayoutWindow.Settle(window);
        Assert.Equal([100, 260, 40], WidthsOf(grid));

        // As a GridSplitter does.
        grid.ColumnDefinitions[0].Width = new GridLength(150);
        grid.ColumnDefinitions[1].MinWidth = 20;
        parent.Width = 800;
        LayoutWindow.Settle(window);
        Assert.Equal([150, 570, 80], WidthsOf(grid));

        Tw.SetClass(grid, "grid-cols-1 md:grid-cols-[25%_1fr_10%] p-0");
        window.Width = 500;
        LayoutWindow.Settle(window);
        Assert.Single(grid.ColumnDefinitions);

        window.Width = 1000;
        LayoutWindow.Settle(window);
        Assert.Equal([150, 570, 80], WidthsOf(grid));
        Assert.Equal(20, grid.ColumnDefinitions[1].MinWidth);
        window.Close();
    });
}
