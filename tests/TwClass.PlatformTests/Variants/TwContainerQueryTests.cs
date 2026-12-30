using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace TwClass.PlatformTests.Variants;

/// <summary>
/// Container queries, in real windows.
/// </summary>
public class TwContainerQueryTests
{
    /// <summary>
    /// Shows an element in a container of the given width.
    /// </summary>
    private static void ShowIn(string container, double width, string classes, Action<Window, Border, Border> test) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var inside = With<Border>(classes);
            var outside = With<Border>(container);
            outside.Width = width;
            outside.Child = new StackPanel { Children = { inside } };
            var window = LayoutWindow.Show(new Canvas { Children = { outside } });

            try
            {
                test(window, outside, inside);
            }
            finally
            {
                window.Close();
            }
        });

    private static void Resize(Window window, Border container, double width)
    {
        container.Width = width;
        LayoutWindow.Settle(window);
    }

    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    [Theory]
    [InlineData("@container", ContainerSizing.Width, null)]
    [InlineData("@container/main", ContainerSizing.Width, "main")]
    [InlineData("@container-size", ContainerSizing.WidthAndHeight, null)]
    [InlineData("@container-size/main", ContainerSizing.WidthAndHeight, "main")]
    [InlineData("@container @container-normal", ContainerSizing.Normal, null)]
    [InlineData("@container/main @container-size", ContainerSizing.WidthAndHeight, "main")]
    [InlineData("@container/a.b", ContainerSizing.Width, "a.b")]
    [InlineData("@container/[é]", ContainerSizing.Width, "é")]
    [InlineData("@container/", ContainerSizing.Normal, null)]
    [InlineData("@container/é", ContainerSizing.Normal, null)]
    [InlineData("@container-size/a/b", ContainerSizing.Normal, null)]
    public void Container_Classes_Set_The_Properties_Of_Avalonia(string classes, ContainerSizing sizing, string? name) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var border = With<Border>(classes);
            Assert.Equal(sizing, Container.GetSizing(border));
            Assert.Equal(name, Container.GetName(border));
        });

    [Theory]
    [InlineData("@3xs", 256)]
    [InlineData("@2xs", 288)]
    [InlineData("@xs", 320)]
    [InlineData("@sm", 384)]
    [InlineData("@md", 448)]
    [InlineData("@lg", 512)]
    [InlineData("@xl", 576)]
    [InlineData("@2xl", 672)]
    [InlineData("@3xl", 768)]
    [InlineData("@4xl", 896)]
    [InlineData("@5xl", 1024)]
    [InlineData("@6xl", 1152)]
    [InlineData("@7xl", 1280)]
    [InlineData("@min-md", 448)]
    [InlineData("@[475px]", 475)]
    [InlineData("@min-[30rem]", 480)]
    [InlineData("not-@max-md", 448)]
    public void Applies_From_The_Width_Of_The_Container_Up(string variant, double width) =>
        ShowIn("@container", width - 1, $"p-1 {variant}:p-4", (window, container, inside) =>
        {
            Assert.Equal(new Thickness(4), inside.Padding);
            Resize(window, container, width);
            Assert.Equal(new Thickness(16), inside.Padding);
            Resize(window, container, width - 1);
            Assert.Equal(new Thickness(4), inside.Padding);
        });

    [Theory]
    [InlineData("@max-md", 448)]
    [InlineData("@max-[475px]", 475)]
    [InlineData("not-@md", 448)]
    public void Max_Applies_Below_The_Width_Of_The_Container(string variant, double width) =>
        ShowIn("@container", width, $"p-1 {variant}:p-4", (window, container, inside) =>
        {
            Assert.Equal(new Thickness(4), inside.Padding);
            Resize(window, container, width - 1);
            Assert.Equal(new Thickness(16), inside.Padding);
        });

    [Fact]
    public void Padding_And_Border_Of_The_Container_Do_Not_Count() =>
        ShowIn("@container p-5 border-4", 495, "p-1 @md:p-4", (window, container, inside) =>
        {
            Assert.Equal(new Thickness(4), inside.Padding);
            Resize(window, container, 496);
            Assert.Equal(new Thickness(16), inside.Padding);
        });

    [Theory]
    [InlineData("p-4")]
    [InlineData("@container-normal")]
    public void Nothing_Applies_Without_A_Container(string container) =>
        ShowIn(container, 700, "p-1 @md:p-4 @max-md:p-4 not-@md:p-4", (_, _, inside) => Assert.Equal(new Thickness(4), inside.Padding));

    [Theory]
    [InlineData("@md:p-4", 4)]
    [InlineData("@md/main:p-4", 16)]
    [InlineData("@md/other:p-4", 4)]
    [InlineData("not-@md/main:p-4", 4)]
    [InlineData("@max-md/main:p-4", 4)]
    [InlineData("not-@max-md/main:p-4", 16)]
    public void The_Nearest_Container_With_The_Name_Counts(string classes, double expected) => HeadlessPlatformFixture.Run(() =>
    {
        var inside = With<Border>("p-1 " + classes);
        var near = With<Border>("@container/near");
        near.Width = 200;
        near.Child = inside;
        var far = With<Border>("@container/main");
        far.Child = near;
        var window = LayoutWindow.Show(far);
        Assert.Equal(new Thickness(expected), inside.Padding);
        window.Close();
    });

    [Fact]
    public void A_Window_Is_A_Container_Only_When_It_Asks_For_It() => HeadlessPlatformFixture.Run(() =>
    {
        var inside = With<Border>("p-1 @md:p-4");
        var window = LayoutWindow.Show(inside);
        Assert.Equal(new Thickness(4), inside.Padding);
        Tw.SetClass(window, "@container");
        window.Width = 900;
        LayoutWindow.Settle(window);
        Assert.Equal(new Thickness(16), inside.Padding);
        window.Close();
    });

    // As in the CSS of Tailwind, wherever the classes are written.
    [Theory]
    [InlineData("@md:p-4 @sm:p-2", 16)]
    [InlineData("@max-lg:p-2 @max-2xl:p-4", 8)]
    [InlineData("@sm:p-4 md:p-2 @max-lg:p-2", 16)]
    [InlineData("@md:p-4 @md/main:p-2", 16)]
    [InlineData("@md/main:p-4 @md:p-2", 8)]
    [InlineData("landscape:p-4 @7xl:p-2 @md:p-2", 16)]
    [InlineData("@md:enabled:p-4 @lg:p-2", 16)]
    public void The_Later_Variant_Of_Tailwind_Wins(string classes, double expected) =>
        ShowIn("@container/main", 500, classes, (_, _, inside) => Assert.Equal(new Thickness(expected), inside.Padding));

    [Fact]
    public void Popup_Content_Is_In_The_Containers_Around_Its_Owner() => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();

        var content = With<Border>("p-1 @md:p-4 @2xl:p-8");
        var popup = new Popup { Child = content };
        var container = With<Panel>("@container");
        container.Width = 500;
        container.Children.Add(popup);
        popup.PlacementTarget = container;
        var window = LayoutWindow.Show(container);
        popup.IsOpen = true;
        LayoutWindow.Settle(window);
        Assert.Equal(new Thickness(16), content.Padding);
        popup.IsOpen = false;
        window.Close();
    });

    [Fact]
    public void Container_Queries_Of_Avalonia_Find_The_Container() =>
        ShowIn("@container/main", 300, "p-1", (window, container, inside) =>
        {
            var query = new ContainerQuery(static query => query.Width(StyleQueryComparisonOperator.GreaterThanOrEquals, 400), "main");
            query.Children.Add(new Style(static selector => selector.OfType<Border>()) { Setters = { new Setter(Visual.OpacityProperty, 0.5) } });
            window.Styles.Add(query);
            LayoutWindow.Settle(window);
            Assert.Equal(1, inside.Opacity);
            Resize(window, container, 500);
            Assert.Equal(0.5, inside.Opacity);
        });

    [Fact]
    public void An_Element_Is_Not_Its_Own_Container() =>
        ShowIn("w-full", 700, "@container p-1 @md:p-4", (_, _, inside) => Assert.Equal(new Thickness(4), inside.Padding));

    [Fact]
    public void Star_Looks_At_The_Container_From_The_Child() => HeadlessPlatformFixture.Run(() =>
    {
        var child = new Border();
        var panel = With<StackPanel>("@container *:p-1 @md:*:p-4");
        panel.Children.Add(child);
        var window = LayoutWindow.Show(panel);
        Assert.Equal(new Thickness(16), child.Padding);
        window.Close();
    });

    [Fact]
    public void Works_For_Containers_Set_In_Avalonia_And_For_Inlines() => HeadlessPlatformFixture.Run(() =>
    {
        var run = new Run("text");
        Tw.SetClass(run, "@md:font-bold");
        var container = new Border { Width = 500, Child = new TextBlock { Inlines = [run] } };
        Container.SetSizing(container, ContainerSizing.Width);
        var window = LayoutWindow.Show(container);
        Assert.Equal(FontWeight.Bold, run.FontWeight);
        Resize(window, container, 400);
        Assert.Equal(FontWeight.Normal, run.FontWeight);
        window.Close();
    });

    [Fact]
    public void Becoming_A_Container_Counts_At_Once() =>
        ShowIn("bg-red-500", 700, "p-1 @md:p-4", (window, container, inside) =>
        {
            Tw.SetClass(container, "@container");
            LayoutWindow.Settle(window);
            Assert.Equal(new Thickness(16), inside.Padding);
            Tw.SetClass(container, "@container/main");
            LayoutWindow.Settle(window);
            Assert.Equal(new Thickness(16), inside.Padding);
            Tw.SetClass(inside, "p-1 @md/main:p-4");
            Assert.Equal(new Thickness(16), inside.Padding);
        });

    // Its width would depend on the content, which can depend on the width.
    [Fact]
    public void A_Container_Without_A_Limit_Has_No_Width() => HeadlessPlatformFixture.Run(() =>
    {
        var inside = With<Border>("w-[500px] @md:w-10 @max-md:w-20");
        var container = With<Border>("@container");
        container.Child = inside;
        var window = LayoutWindow.Show(new StackPanel { Orientation = Orientation.Horizontal, Children = { container } });
        Assert.Equal(500, inside.Width);
        window.Close();
    });

    [Fact]
    public void The_First_Layout_Does_Not_Animate() =>
        ShowIn("@container", 700, "opacity-0 @md:opacity-100 transition duration-1000", (window, container, inside) =>
        {
            Assert.Equal(1, inside.Opacity);
            Resize(window, container, 300);
            Assert.NotEqual(0, inside.Opacity);
        });

    [Theory]
    [InlineData("w-[50cqw]", 200, double.NaN)]
    [InlineData("w-[50cqi]", 200, double.NaN)]
    [InlineData("h-[50cqh]", double.NaN, 100)]
    [InlineData("h-[50cqb]", double.NaN, 100)]
    [InlineData("h-[10cqw]", double.NaN, 40)]
    public void Units_Are_A_Part_Of_The_Container(string classes, double width, double height) =>
        ShowIn("@container-size h-[200px]", 400, classes, (window, container, inside) =>
        {
            Assert.Equal((width, height), (inside.Width, inside.Height));
            Resize(window, container, 600);
            Assert.Equal(double.IsNaN(width) ? width : 300, inside.Width);
        });

    // As in CSS, the height of a @container is not known, so the window counts.
    [Fact]
    public void Units_Use_The_Window_Without_A_Container() =>
        ShowIn("@container h-[200px]", 400, "h-[50cqh]", (_, _, inside) => Assert.Equal(300, inside.Height));
}
