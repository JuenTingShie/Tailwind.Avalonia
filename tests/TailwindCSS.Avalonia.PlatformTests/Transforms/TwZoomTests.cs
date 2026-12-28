using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.PlatformTests.Transforms;

public class TwZoomTests
{
    [Theory]
    [InlineData("zoom-50", 0.5)]
    [InlineData("zoom-125", 1.25)]
    [InlineData("zoom-[1.75]", 1.75)]
    [InlineData("zoom-[80%]", 0.8)]
    [InlineData("zoom-150 zoom-100", 1)]
    [InlineData("zoom-0", 1)]
    public void Zoom_Scales_The_Content_And_The_Space_It_Takes(string classes, double factor) => HeadlessPlatformFixture.Run(() =>
    {
        var child = new Border { Width = 100, Height = 40 };
        var zoomed = new LayoutTransformControl { Child = child };
        Tw.SetClass(zoomed, classes);

        zoomed.Measure(Size.Infinity);

        Assert.Equal(100 * factor, zoomed.DesiredSize.Width, 3);
        Assert.Equal(40 * factor, zoomed.DesiredSize.Height, 3);
    });

    [Theory]
    [InlineData("zoom")]
    [InlineData("-zoom-50")]
    [InlineData("zoom-12.5")]
    [InlineData("zoom-[-1]")]
    [InlineData("zoom-normal")]
    public void Unknown_Zoom_Is_Ignored(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var zoomed = new LayoutTransformControl();
        Tw.SetClass(zoomed, classes);

        Assert.Null(zoomed.LayoutTransform);
    });

    [Fact]
    public void Removing_The_Class_Removes_The_Zoom() => HeadlessPlatformFixture.Run(() =>
    {
        var zoomed = new LayoutTransformControl();
        Tw.SetClass(zoomed, "zoom-150");
        Assert.Equal(1.5, Assert.IsType<ScaleTransform>(zoomed.LayoutTransform).ScaleX);

        Tw.SetClass(zoomed, null);
        Assert.Null(zoomed.LayoutTransform);
    });
}
