using Avalonia;
using Avalonia.Controls;

namespace TailwindCSS.Avalonia.Tests.Layout;

public class TwGridTrackListTests
{
    [Theory]
    [InlineData("[200px_1fr]", "200 0,1* 0")]
    [InlineData("[10rem_auto_2.5fr]", "160 0,Auto 0,2.5* 0")]
    [InlineData("[max-content_1fr]", "Auto 0,1* 0")]
    [InlineData("[0_1fr]", "0 0,1* 0")]
    [InlineData("[1fr]", "1* 0")]
    [InlineData("[200px_minmax(900px,_1fr)_100px]", "200 0,1* 900,100 0")]
    [InlineData("[200px_minmax(900px,1fr)_100px]", "200 0,1* 900,100 0")]
    [InlineData("[minmax(0,1fr)_minmax(auto,2fr)]", "1* 0,2* 0")]
    [InlineData("[minmax(5rem,auto)_1fr]", "Auto 80,1* 0")]
    [InlineData("[repeat(2,100px)_1fr]", "100 0,100 0,1* 0")]
    [InlineData("[repeat(2,_auto_minmax(50px,_1fr))]", "Auto 0,1* 50,Auto 0,1* 50")]
    [InlineData("3", "1* 0,1* 0,1* 0")]
    public void SetClass_Track_List_Creates_Columns_And_Rows(string value, string expected)
    {
        var grid = new Grid();

        Tw.SetClass(grid, $"grid-cols-{value} grid-rows-{value}");

        Assert.Equal(expected, Describe(grid.ColumnDefinitions.Select(column => (column.Width, column.MinWidth))));
        Assert.Equal(expected, Describe(grid.RowDefinitions.Select(row => (row.Height, row.MinHeight))));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("[_]")]
    [InlineData("[200px")]
    [InlineData("[-10px_1fr]")]
    [InlineData("[-1fr]")]
    [InlineData("[fr]")]
    [InlineData("[1.fr]")]
    [InlineData("[min-content_1fr]")]
    [InlineData("[fit-content(1fr)]")]
    [InlineData("[fit-content(100px,200px)]")]
    [InlineData("[fit-content()]")]
    [InlineData("[-50%_1fr]")]
    [InlineData("[%_1fr]")]
    [InlineData("[subgrid]")]
    [InlineData("[minmax(1fr,200px)]")]
    [InlineData("[minmax(100px,-300px)]")]
    [InlineData("[minmax(100px)]")]
    [InlineData("[minmax(100px,1fr,2fr)]")]
    [InlineData("[repeat(0,1fr)]")]
    [InlineData("[repeat(1001,1fr)]")]
    [InlineData("[repeat(600,1fr)_repeat(600,1fr)]")]
    [InlineData("[repeat(auto-fill,100px)]")]
    [InlineData("[repeat(2,repeat(2,1fr))]")]
    [InlineData("[repeat(2,)]")]
    [InlineData("[200px_1fr)]")]
    [InlineData("[minmax(100px,1fr]")]
    [InlineData("[200px,1fr]")]
    [InlineData("(--my-grid-cols)")]
    [InlineData("subgrid")]
    public void SetClass_Unsupported_Track_List_Keeps_The_Own_Definitions(string value)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("50"), RowDefinitions = new RowDefinitions("60") };

        Tw.SetClass(grid, $"grid-cols-{value} grid-rows-{value}");

        Assert.Equal("50 0", Describe(grid.ColumnDefinitions.Select(column => (column.Width, column.MinWidth))));
        Assert.Equal("60 0", Describe(grid.RowDefinitions.Select(row => (row.Height, row.MinHeight))));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("[none]")]
    public void SetClass_None_Takes_The_Tracks_Away_Until_It_Is_Removed(string value)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("50,*"), RowDefinitions = new RowDefinitions("60,*") };

        Tw.SetClass(grid, $"grid-cols-3 grid-cols-{value} grid-rows-{value}");
        Assert.Empty(grid.ColumnDefinitions);
        Assert.Empty(grid.RowDefinitions);

        Tw.SetClass(grid, null);
        Assert.Equal(2, grid.ColumnDefinitions.Count);
        Assert.Equal(2, grid.RowDefinitions.Count);
    }

    [Fact]
    public void SetClass_Equal_Track_Lists_Keep_The_Same_Definitions()
    {
        var grid = new Grid();
        Tw.SetClass(grid, "grid-cols-[1fr_1fr]");
        var columns = grid.ColumnDefinitions.ToArray();

        Tw.SetClass(grid, "p-4 grid-cols-2");

        Assert.Equal(columns, grid.ColumnDefinitions);
    }

    [Fact]
    public void Layout_Gives_Fixed_Tracks_Their_Size_And_Fr_Tracks_The_Rest()
    {
        var cells = new[] { new Border(), new Border(), new Border() };
        var grid = new Grid();
        grid.Children.AddRange(cells);
        Tw.SetClass(grid, "grid-cols-[200px_minmax(250px,1fr)_3fr]");

        for (var index = 0; index < cells.Length; index++)
        {
            Tw.SetClass(cells[index], $"col-start-{index + 1}");
        }

        grid.Measure(new Size(700, 100));
        grid.Arrange(new Rect(0, 0, 700, 100));

        Assert.Equal([200d, 250d, 250d], cells.Select(cell => cell.Bounds.Width));
    }

    private static double[] WidthsIn(double width, string classes, int count)
    {
        var grid = new Grid();
        Tw.SetClass(grid, classes);

        for (var index = 0; index < count; index++)
        {
            var cell = new Border { Child = new Border { Width = 60, Height = 10 } };
            Grid.SetColumn(cell, index);
            grid.Children.Add(cell);
        }

        grid.Measure(new Size(width, 100));
        grid.Arrange(new Rect(0, 0, width, 100));
        return grid.ColumnDefinitions.Select(static column => column.ActualWidth).ToArray();
    }

    [Theory]
    [InlineData("grid-cols-[minmax(100px,200px)_1fr]", 400, 200, 200)]
    [InlineData("grid-cols-[minmax(100px,200px)_1fr]", 300, 200, 100)]
    [InlineData("grid-cols-[minmax(100px,200px)_100fr]", 300, 200, 100)]
    [InlineData("grid-cols-[minmax(100px,200px)_200px]", 350, 150, 200)]
    [InlineData("grid-cols-[minmax(100px,200px)_200px]", 250, 100, 200)]
    [InlineData("grid-cols-[repeat(2,minmax(100px,200px))]", 300, 150, 150)]
    [InlineData("grid-cols-[repeat(2,minmax(100px,200px))]", 400, 200, 200)]
    [InlineData("grid-cols-[minmax(150px,100px)_1fr]", 400, 150, 250)]
    [InlineData("grid-cols-[fit-content(40px)_1fr]", 400, 40, 360)]
    [InlineData("grid-cols-[fit-content(200px)_1fr]", 400, 60, 340)]
    public void Layout_Limits_A_Track_To_Its_Largest_Size(string classes, double width, double first, double second) =>
        Assert.Equal([first, second], WidthsIn(width, classes, 2).Select(static size => Math.Round(size, 2)));

    private static string Describe(IEnumerable<(GridLength Size, double Min)> tracks) =>
        string.Join(',', tracks.Select(track => FormattableString.Invariant($"{track.Size} {track.Min}")));

    [Fact]
    public void Removing_The_Class_Keeps_Tracks_That_The_Application_Added()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("50,*"), RowDefinitions = new RowDefinitions("60") };
        Tw.SetClass(grid, "grid-cols-3 grid-rows-2");
        grid.ColumnDefinitions.Insert(0, new ColumnDefinition(new GridLength(7)));
        grid.RowDefinitions.Add(new RowDefinition(new GridLength(8)));

        Tw.SetClass(grid, "grid-cols-4 grid-rows-2");
        Assert.Equal("7,1*,1*,1*,1*", grid.ColumnDefinitions.ToString());

        Tw.SetClass(grid, null);
        Assert.Equal("7,50,1*", grid.ColumnDefinitions.ToString());
        Assert.Equal("60,8", grid.RowDefinitions.ToString());
    }

    [Fact]
    public void Removing_The_Class_Keeps_Definitions_That_Replaced_Its_Own()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("50,*"), RowDefinitions = new RowDefinitions("60") };
        Tw.SetClass(grid, "grid-cols-3 grid-rows-2");
        grid.ColumnDefinitions = new ColumnDefinitions("1,2");
        grid.RowDefinitions.Clear();
        grid.RowDefinitions.Add(new RowDefinition(new GridLength(9)));

        Tw.SetClass(grid, null);

        Assert.Equal("1,2", grid.ColumnDefinitions.ToString());
        Assert.Equal("9", grid.RowDefinitions.ToString());
    }
}
