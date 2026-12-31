using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace TwClass.PlatformTests.Layout;

/// <summary>
/// A Grid with grid classes gives its children a cell, as CSS does. The expected cells are those of Chrome.
/// </summary>
public class TwGridAutoPlacementTests
{
    private static Border Child(string classes = "")
    {
        var child = new Border { MinWidth = 10, MinHeight = 10 };
        Tw.SetClass(child, classes);
        return child;
    }

    private static Grid GridWith(string classes, params Control[] children)
    {
        var grid = new Grid();
        grid.Children.AddRange(children);
        Tw.SetClass(grid, classes);
        return grid;
    }

    /// <summary>
    /// The column and row of every child, counted from 0.
    /// </summary>
    private static string CellsOf(Grid grid) => string.Join(' ', grid.Children.Select(static child => $"{Grid.GetColumn(child)},{Grid.GetRow(child)}"));

    private static GridLength[] RowsOf(Grid grid) => grid.RowDefinitions.Select(static row => row.Height).ToArray();

    private static GridLength[] ColumnsOf(Grid grid) => grid.ColumnDefinitions.Select(static column => column.Width).ToArray();

    [Theory]
    [InlineData("grid-cols-3", "|||", "0,0 1,0 2,0 0,1")]
    [InlineData("grid-cols-3 grid-flow-row", "|||", "0,0 1,0 2,0 0,1")]
    [InlineData("grid-cols-none", "||", "0,0 0,1 0,2")]
    [InlineData("grid-rows-2", "||", "0,0 0,1 0,2")]
    [InlineData("grid-flow-col", "||", "0,0 1,0 2,0")]
    [InlineData("grid-rows-2 grid-flow-col", "||", "0,0 0,1 1,0")]
    [InlineData("grid-cols-3", "||||col-span-2|||col-span-2", "0,0 1,0 2,0 0,1 1,1 0,2 1,2 0,3")]
    [InlineData("grid-cols-3", "col-span-2|col-span-2|||", "0,0 0,1 2,1 0,2 1,2")]
    [InlineData("grid-cols-3 grid-flow-dense", "col-span-2|col-span-2|||", "0,0 0,1 2,0 2,1 0,2")]
    [InlineData("grid-cols-3 grid-flow-row-dense", "col-span-2|col-span-2|||", "0,0 0,1 2,0 2,1 0,2")]
    [InlineData("grid-rows-3 grid-flow-col-dense", "row-span-2|row-span-2|||", "0,0 1,0 0,2 1,2 2,0")]
    [InlineData("grid-cols-3 grid-flow-col grid-flow-row", "||", "0,0 1,0 2,0")]
    [InlineData("grid-cols-2", "col-2|", "1,0 0,1")]
    [InlineData("grid-cols-2", "|col-2", "0,0 1,0")]
    [InlineData("grid-cols-2", "|row-1", "1,0 0,0")]
    [InlineData("grid-cols-2", "|col-2 row-1", "0,0 1,0")]
    [InlineData("grid-cols-3", "row-span-2||||", "0,0 1,0 2,0 1,1 2,1")]
    [InlineData("grid-cols-3", "|col-span-full|", "0,0 0,1 0,2")]
    [InlineData("grid-cols-3 grid-rows-2", "|row-span-full|", "1,0 0,0 2,0")]
    [InlineData("grid-cols-2", "col-start-2 col-start-auto|", "0,0 1,0")]
    [InlineData("grid-cols-2", "col-2 col-auto|row-2 row-auto", "0,0 1,0")]
    [InlineData("grid-cols-3", "order-last||order-first", "2,0 1,0 0,0")]
    [InlineData("grid-cols-3", "|hidden|", "0,0 0,0 1,0")]
    [InlineData("grid-cols-3", "|absolute|", "0,0 0,0 1,0")]
    [InlineData("grid-cols-2 md:grid-cols-3", "||", "0,0 1,0 2,0")]
    [InlineData("grid-cols-4", "col-start-2 md:col-end-4|", "1,0 3,0")]
    [InlineData("grid-cols-4", "col-end-4 md:col-start-2|", "1,0 3,0")]
    [InlineData("grid-cols-4", "col-span-2 md:col-start-2|", "1,0 3,0")]
    [InlineData("gap-4", "||", "0,0 0,0 0,0")]
    public void Gives_Every_Child_A_Cell(string grid, string children, string cells) => HeadlessPlatformFixture.Run(() =>
    {
        var panel = GridWith(grid, children.Split('|').Select(Child).ToArray());
        var window = LayoutWindow.Show(panel);
        Assert.Equal(cells, CellsOf(panel));

        Tw.SetClass(panel, null);

        foreach (var child in panel.Children)
        {
            Tw.SetClass(child, null);
        }

        Assert.All(panel.Children, static child => Assert.False(child.IsSet(Grid.ColumnProperty) || child.IsSet(Grid.RowProperty)));
        Assert.Empty(panel.RowDefinitions);
        Assert.Empty(panel.ColumnDefinitions);
        window.Close();
    });

    [Theory]
    [InlineData("grid-cols-2", 2, "")]
    [InlineData("grid-cols-2", 3, "Auto,Auto")]
    [InlineData("grid-cols-2 grid-rows-1", 5, "*,Auto,Auto")]
    [InlineData("grid-cols-2 auto-rows-[40px]", 2, "40")]
    [InlineData("grid-cols-2 auto-rows-[40px]", 3, "40,40")]
    [InlineData("grid-cols-1 auto-rows-[40px_60px]", 3, "40,60,40")]
    [InlineData("grid-cols-1 auto-rows-[25%]", 2, "100,100")]
    [InlineData("grid-cols-2 auto-rows-fr", 3, "*,*")]
    [InlineData("grid-cols-2 auto-rows-min", 1, "Auto")]
    [InlineData("grid-cols-2 auto-rows-max", 1, "Auto")]
    [InlineData("grid-cols-2 auto-rows-2.5", 3, "10,10")]
    [InlineData("grid-cols-2 auto-rows-fr auto-rows-auto", 1, "*")]
    [InlineData("grid-cols-2 grid-rows-[50px] auto-rows-[minmax(10px,1fr)]", 3, "50,*")]
    public void Adds_The_Rows_That_Are_Missing(string classes, int children, string rows) => HeadlessPlatformFixture.Run(() =>
    {
        var grid = GridWith(classes, Enumerable.Range(0, children).Select(static _ => Child()).ToArray());
        var window = LayoutWindow.Show(new Border { Width = 200, Height = 400, Child = grid });

        Assert.Equal(new RowDefinitions(rows).Select(static row => row.Height), RowsOf(grid));
        window.Close();
    });

    [Theory]
    [InlineData("grid-flow-col", "Auto,Auto,Auto")]
    [InlineData("grid-flow-col auto-cols-max", "Auto,Auto,Auto")]
    [InlineData("grid-flow-col auto-cols-fr", "*,*,*")]
    [InlineData("grid-flow-col auto-cols-[25%]", "50,50,50")]
    [InlineData("grid-flow-col grid-cols-[1fr] auto-cols-[30px]", "*,30,30")]
    [InlineData("grid-flow-col auto-cols-10", "40,40,40")]
    [InlineData("grid-flow-col auto-cols-px", "Auto,Auto,Auto")]
    [InlineData("grid-flow-col auto-cols-min", "Auto,Auto,Auto")]
    [InlineData("grid-flow-col auto-cols-[repeat(2,30px)]", "Auto,Auto,Auto")]
    public void Adds_The_Columns_That_Are_Missing(string classes, string columns) => HeadlessPlatformFixture.Run(() =>
    {
        var grid = GridWith(classes, Child(), Child(), Child());
        var window = LayoutWindow.Show(new Border { Width = 200, Height = 400, Child = grid });

        Assert.Equal(new ColumnDefinitions(columns).Select(static column => column.Width), ColumnsOf(grid));
        window.Close();
    });

    [Fact]
    public void Follows_The_Children_When_The_Class_Comes_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var moving = Child();
        var grid = GridWith("grid-cols-2", Child(), Child(), moving);
        var other = GridWith("grid-cols-3", Child(), Child());
        var window = LayoutWindow.Show(new StackPanel { Children = { grid, other } });

        Tw.SetClass(grid, "gap-4");
        Tw.SetClass(grid, "grid-cols-2");
        Assert.Equal("0,0 1,0 0,1", CellsOf(grid));

        grid.Children.Remove(moving);
        other.Children.Add(moving);
        grid.Children.Insert(0, Child("col-span-2"));
        Assert.Equal("0,0 0,1 1,1", CellsOf(grid));
        Assert.Equal("0,0 1,0 2,0", CellsOf(other));
        window.Close();
    });

    [Fact]
    public void Follows_The_Children() => HeadlessPlatformFixture.Run(() =>
    {
        var (first, second, third) = (Child(), Child(), Child());
        var grid = GridWith("grid-cols-2", first, second);
        var window = LayoutWindow.Show(grid);

        grid.Children.Add(third);
        LayoutWindow.Settle(window);
        Assert.Equal(("0,0 1,0 0,1", 2), (CellsOf(grid), grid.RowDefinitions.Count));
        Assert.Equal(first.Bounds.Bottom, third.Bounds.Y);

        first.IsVisible = false;
        Assert.Equal(("0,0 0,0 1,0", 0), (CellsOf(grid), grid.RowDefinitions.Count));

        first.IsVisible = true;
        Tw.SetClass(second, "col-span-2");
        Assert.Equal(("0,0 0,1 0,2", 3), (CellsOf(grid), grid.RowDefinitions.Count));

        grid.Children.Remove(second);
        Assert.Equal(("0,0 1,0", 0), (CellsOf(grid), grid.RowDefinitions.Count));

        grid.Children.Remove(third);
        Assert.False(third.IsSet(Grid.ColumnProperty));

        grid.Children.Insert(0, second);
        Assert.Equal("0,0 0,1", CellsOf(grid));
        window.Close();
    });

    [Fact]
    public void Follows_A_Variant_And_Gives_The_Tracks_Of_The_Application_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = GridWith("grid-cols-1 md:grid-cols-2 md:grid-rows-[20px]", Child(), Child(), Child(), Child());
        var row = new RowDefinition(30, GridUnitType.Pixel);
        grid.RowDefinitions.Add(row);
        var window = LayoutWindow.Show(grid, width: 500);
        Assert.Equal("0,0 0,1 0,2 0,3", CellsOf(grid));
        Assert.Equal([new GridLength(30), GridLength.Auto, GridLength.Auto, GridLength.Auto], RowsOf(grid));

        window.Width = 900;
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 1,0 0,1 1,1", CellsOf(grid));
        Assert.Equal([new GridLength(20), GridLength.Auto], RowsOf(grid));

        window.Width = 500;
        LayoutWindow.Settle(window);
        Assert.Equal([new GridLength(30), GridLength.Auto, GridLength.Auto, GridLength.Auto], RowsOf(grid));

        Tw.SetClass(grid, null);
        Assert.Same(row, Assert.Single(grid.RowDefinitions));
        window.Close();
    });

    [Fact]
    public void Leaves_The_Place_That_The_Application_Sets_Alone() => HeadlessPlatformFixture.Run(() =>
    {
        var set = Child();
        Grid.SetColumn(set, 1);
        var bound = Child();
        var source = new Border { Tag = 1 };
        bound.Bind(Grid.ColumnProperty, source.GetObservable(Control.TagProperty, static tag => (int)tag!));
        var styled = Child();
        styled.Classes.Add("last");
        var grid = GridWith("grid-cols-3", Child(), set, bound, styled, Child());
        var window = new Window { Content = grid, Width = 800, Height = 600 };
        window.Styles.Add(new Style(static selector => selector.OfType<Border>().Class("last")) { Setters = { new Setter(Grid.ColumnProperty, 2) } });
        window.Show();
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 1,0 1,1 2,1 0,2", CellsOf(grid));

        source.Tag = 2;
        Assert.Equal("0,0 1,0 2,0 2,1 0,2", CellsOf(grid));

        set.ClearValue(Grid.ColumnProperty);
        Grid.SetColumn(grid.Children[0], 2);
        Assert.Equal("2,0 0,1 2,1 2,2 0,3", CellsOf(grid));

        Tw.SetClass(grid, null);
        Assert.Equal("2,0 0,0 2,0 2,0 0,0", CellsOf(grid));
        window.Close();
    });

    [Fact]
    public void A_Span_Of_The_Application_Ends_At_The_Last_Column() => HeadlessPlatformFixture.Run(() =>
    {
        var wide = Child();
        Grid.SetColumnSpan(wide, 99);
        var grid = GridWith("grid-cols-3", Child(), wide, Child());
        var window = LayoutWindow.Show(grid);

        Assert.Equal(("0,0 0,1 0,2", 3), (CellsOf(grid), grid.ColumnDefinitions.Count));
        window.Close();
    });

    [Fact]
    public void Lines_From_The_End_And_Full_Spans_Do_Not_Count_Added_Tracks() => HeadlessPlatformFixture.Run(() =>
    {
        var last = Child("row-start-1 -col-end-1");
        var full = Child("col-span-full");
        var grid = GridWith("grid-cols-2", last, full, Child("row-1 col-4"));
        var window = LayoutWindow.Show(grid);

        Assert.Equal(4, grid.ColumnDefinitions.Count);
        Assert.Equal(1, Grid.GetColumn(last));
        Assert.Equal((0, 1, 2), (Grid.GetColumn(full), Grid.GetRow(full), Grid.GetColumnSpan(full)));
        window.Close();
    });

    [Fact]
    public void An_Absolute_Child_Goes_Back_Into_The_Flow() => HeadlessPlatformFixture.Run(() =>
    {
        var child = Child();
        var grid = GridWith("grid-cols-3", Child(), child, Child());
        var window = LayoutWindow.Show(grid);

        Tw.SetClass(child, "absolute");
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 0,0 1,0", CellsOf(grid));
        Assert.True(Grid.GetColumnSpan(child) >= 3);

        Tw.SetClass(child, "static");
        LayoutWindow.Settle(window);
        Assert.Equal(("0,0 1,0 2,0", 1), (CellsOf(grid), Grid.GetColumnSpan(child)));
        window.Close();
    });

    [Fact]
    public void Works_In_The_Panel_Of_An_ItemsControl() => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        Grid? grid = null;
        var items = new ItemsControl
        {
            ItemsSource = new[] { "a", "b", "c" },
            ItemsPanel = new global::Avalonia.Controls.Templates.FuncTemplate<Panel?>(() => grid = GridWith("grid-cols-2")),
        };
        var window = LayoutWindow.Show(items);

        Assert.Equal("0,0 1,0 0,1", CellsOf(grid!));
        window.Close();
    });

    // The cells must be those of a grid that had the later classes from the start.
    [Theory]
    [InlineData("grid-cols-3", "col-span-full", "")]
    [InlineData("grid-cols-3", "col-span-full", "col-span-1")]
    [InlineData("grid-cols-3", "col-span-full", "col-span-2")]
    [InlineData("grid-cols-3", "col-span-full", "col-span-3")]
    [InlineData("grid-cols-3", "", "col-span-full")]
    [InlineData("grid-cols-3", "", "col-span-5")]
    [InlineData("grid-cols-3", "col-span-5", "")]
    [InlineData("grid-cols-3", "col-span-2 row-start-2", "col-start-2")]
    [InlineData("grid-cols-2", "", "col-start-2")]
    [InlineData("grid-cols-2 grid-flow-dense", "", "row-start-1")]
    [InlineData("grid-cols-1", "", "row-start-2")]
    [InlineData("grid-rows-3 grid-flow-col", "row-span-full", "")]
    [InlineData("grid-rows-3 grid-flow-col", "row-span-full", "row-span-2")]
    public void Follows_A_Span_That_Changes(string classes, string before, string after) => HeadlessPlatformFixture.Run(() =>
    {
        var child = Child(before);
        var grid = GridWith(classes, Child(), child, Child(), Child());
        var expected = GridWith(classes, Child(), Child(after), Child(), Child());
        var window = LayoutWindow.Show(new StackPanel { Children = { grid, expected } });

        Tw.SetClass(child, after);
        LayoutWindow.Settle(window);

        Assert.Equal(CellsOf(expected), CellsOf(grid));
        Assert.Equal(ColumnsOf(expected), ColumnsOf(grid));
        Assert.Equal(RowsOf(expected), RowsOf(grid));
        window.Close();
    });

    // Both spans are 2, but only the full one has to start in the first column.
    [Fact]
    public void Follows_A_Full_Span_That_Becomes_An_Equal_Number() => HeadlessPlatformFixture.Run(() =>
    {
        var child = Child("col-span-full");
        var grid = GridWith("grid-cols-2", Child("col-4 row-3"), Child(), child);
        var window = LayoutWindow.Show(grid);
        Assert.Equal("3,2 0,0 0,1", CellsOf(grid));

        Tw.SetClass(child, "col-span-2");
        LayoutWindow.Settle(window);
        Assert.Equal("3,2 0,0 1,0", CellsOf(grid));
        window.Close();
    });

    [Fact]
    public void Follows_A_Full_Span_That_Ends_At_A_Breakpoint() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = GridWith("grid-cols-3", Child(), Child("col-span-full md:col-span-1"), Child());
        var window = LayoutWindow.Show(grid, width: 500);
        Assert.Equal("0,0 0,1 0,2", CellsOf(grid));

        window.Width = 900;
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 1,0 2,0", CellsOf(grid));

        window.Width = 500;
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 0,1 0,2", CellsOf(grid));
        window.Close();
    });

    [Fact]
    public void Follows_Tracks_That_The_Application_Adds() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = GridWith("grid-cols-2", Child(), Child(), Child(), Child());
        var window = LayoutWindow.Show(grid);
        Assert.Equal("0,0 1,0 0,1 1,1", CellsOf(grid));

        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 1,0 2,0 0,1", CellsOf(grid));

        grid.ColumnDefinitions.RemoveAt(2);
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 1,0 0,1 1,1", CellsOf(grid));

        Tw.SetClass(grid, "grid-rows-2 grid-flow-col");
        LayoutWindow.Settle(window);
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 0,1 0,2 1,0", CellsOf(grid));
        window.Close();
    });

    // The rows for the children are always after the ones of the application.
    [Fact]
    public void Added_Rows_Stay_Last_When_The_Application_Changes_Its_Own() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = GridWith("grid-cols-2", Child(), Child(), Child(), Child(), Child());
        var window = LayoutWindow.Show(grid);
        Assert.Equal(["Auto", "Auto", "Auto"], Rows());

        grid.RowDefinitions.Add(new RowDefinition(new GridLength(30)));
        LayoutWindow.Settle(window);
        Assert.Equal(["30", "Auto", "Auto"], Rows());

        grid.RowDefinitions.Clear();
        LayoutWindow.Settle(window);
        Assert.Equal(["Auto", "Auto", "Auto"], Rows());

        grid.RowDefinitions = new RowDefinitions("10,20,30");
        LayoutWindow.Settle(window);
        Assert.Equal(["10", "20", "30"], Rows());

        grid.ColumnDefinitions = new ColumnDefinitions("*,*,*");
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 1,0 2,0 0,1 1,1", CellsOf(grid));
        Assert.Equal(["10", "20", "30"], Rows());

        grid.ColumnDefinitions.RemoveAt(0);
        LayoutWindow.Settle(window);
        Assert.Equal("0,0 1,0 0,1 1,1 0,2", CellsOf(grid));
        window.Close();

        string[] Rows() => [.. grid.RowDefinitions.Select(static row => row.Height.ToString())];
    });

    // Each child looked for the cells of all others at a breakpoint.
    [Fact]
    public void Many_Children_Pass_A_Breakpoint_Quickly() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = GridWith("grid-cols-4", [.. Enumerable.Range(0, 2000).Select(static _ => Child("md:col-span-2"))]);
        var window = LayoutWindow.Show(grid, width: 500);
        var watch = System.Diagnostics.Stopwatch.StartNew();

        window.Width = 900;
        LayoutWindow.Settle(window);

        Assert.True(watch.ElapsedMilliseconds < 1500, $"It took {watch.ElapsedMilliseconds} ms.");
        Assert.Equal((2, 999), (Grid.GetColumn(grid.Children[^1]), Grid.GetRow(grid.Children[^1])));
        window.Close();
    });

    [Fact]
    public void Many_Children_Follow_A_Container_Quickly() => HeadlessPlatformFixture.Run(() =>
    {
        var grid = GridWith("grid-cols-4", [.. Enumerable.Range(0, 2000).Select(static _ => Child("@md:col-span-2"))]);
        var container = new Border { Child = grid };
        Tw.SetClass(container, "@container");
        var window = LayoutWindow.Show(container, width: 300);
        var watch = System.Diagnostics.Stopwatch.StartNew();

        window.Width = 900;
        LayoutWindow.Settle(window);

        Assert.True(watch.ElapsedMilliseconds < 1500, $"It took {watch.ElapsedMilliseconds} ms.");
        Assert.Equal((2, 999), (Grid.GetColumn(grid.Children[^1]), Grid.GetRow(grid.Children[^1])));

        window.Width = 300;
        LayoutWindow.Settle(window);
        Assert.Equal((3, 499), (Grid.GetColumn(grid.Children[^1]), Grid.GetRow(grid.Children[^1])));
        window.Close();
    });
}
