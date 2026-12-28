using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace TailwindCSS.Avalonia.PlatformTests.Borders;

/// <summary>
/// Percentages of a corner radius, which depend on the size of the element.
/// </summary>
public class TwCornerRadiusTests
{
    private static Border Box(string classes, double width, double height)
    {
        var box = new Border
        {
            Width = width,
            Height = height,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        Tw.SetClass(box, classes);
        return box;
    }

    // CSS takes a percentage of the width and one of the height. Avalonia has one radius for both.
    [Theory]
    [InlineData("rounded-[50%]", 100, 100, 50, 50, 50, 50)]
    [InlineData("rounded-[50%]", 200, 100, 50, 50, 50, 50)]
    [InlineData("rounded-[12.5%]", 80, 200, 10, 10, 10, 10)]
    [InlineData("rounded-t-[10%]", 100, 100, 10, 10, 0, 0)]
    [InlineData("rounded-ss-[10%] rounded-ee-[20%]", 100, 100, 10, 0, 20, 0)]
    [InlineData("rounded-[10%] rounded-tl-[4px]", 100, 100, 4, 10, 10, 10)]
    [InlineData("rounded-[4px] rounded-tl-[10%]", 100, 100, 10, 4, 4, 4)]
    public void Percentages_Are_Of_The_Shorter_Side(
        string classes,
        double width,
        double height,
        double topLeft,
        double topRight,
        double bottomRight,
        double bottomLeft) => HeadlessPlatformFixture.Run(() =>
    {
        var box = Box(classes, width, height);
        var window = LayoutWindow.Show(box);

        Assert.Equal(new CornerRadius(topLeft, topRight, bottomRight, bottomLeft), box.CornerRadius);
        window.Close();
    });

    [Fact]
    public void Percentages_Follow_The_Size_Of_The_Element_Without_A_Transition() => HeadlessPlatformFixture.Run(() =>
    {
        var box = Box("rounded-[10%] transition-all duration-1000", 100, 100);
        var window = LayoutWindow.Show(box);

        box.Width = box.Height = 200;
        LayoutWindow.Settle(window);

        Assert.Equal(new CornerRadius(20), box.CornerRadius);
        window.Close();
    });

    [Fact]
    public void Negative_Percentage_Is_Ignored() => HeadlessPlatformFixture.Run(() =>
    {
        var box = Box("rounded-[-10%]", 100, 100);
        var window = LayoutWindow.Show(box);

        Assert.Equal(default, box.CornerRadius);
        window.Close();
    });
}
