using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.PlatformTests.Transforms;

public class TwBackfaceVisibilityTests
{
    private static readonly Matrix Nothing = new(0, 0, 0, 0, 0, 0);

    /// <summary>
    /// A 100 by 100 element in the center of a 200 by 200 parent.
    /// </summary>
    private static (Window Window, Border Child) Show(string classes, string parentClasses = "")
    {
        var child = new Border { Background = Brushes.Red };
        var parent = new Border { Width = 200, Height = 200, Child = child };
        Tw.SetClass(child, "size-25 " + classes);
        Tw.SetClass(parent, parentClasses);
        return (LayoutWindow.Show(parent, 200, 200), child);
    }

    // What Chrome shows for the same classes.
    [Theory]
    [InlineData("", true)]
    [InlineData("rotate-y-180", false)]
    [InlineData("rotate-x-180", false)]
    [InlineData("rotate-x-180 rotate-y-180", true)]
    [InlineData("rotate-y-80", true)]
    [InlineData("rotate-y-100", false)]
    [InlineData("rotate-[y_100deg]", false)]
    [InlineData("rotate-180", true)]
    [InlineData("-scale-x-100", true)]
    [InlineData("-scale-x-100 rotate-y-180", false)]
    [InlineData("scale-3d -scale-z-100", false)]
    [InlineData("transform-[rotateY(180deg)]", false)]
    [InlineData("rotate-y-180 backface-visible", true)]
    public void Hides_The_Back(string classes, bool isShown) => HeadlessPlatformFixture.Run(() =>
    {
        var (window, child) = Show("backface-hidden " + classes);

        Assert.Equal(isShown, (child.RenderTransform?.Value ?? Matrix.Identity) != Nothing);

        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Assert.Equal(isShown, window.InputHitTest(new Point(102, 100)) == child);
        window.Close();
    });

    // Seen from far to one side, an element shows its front longer. The viewpoint is where it is in Chrome.
    [Theory]
    [InlineData("rotate-y-80", true)]
    [InlineData("rotate-y-100", true)]
    [InlineData("-rotate-y-80", false)]
    public void Depends_On_The_Viewpoint(string classes, bool isShown) => HeadlessPlatformFixture.Run(() =>
    {
        var (window, child) = Show("backface-hidden " + classes, "perspective-[100px] perspective-origin-[450px_100px]");

        Assert.Equal(isShown, child.RenderTransform!.Value != Nothing);
        window.Close();
    });

    [Fact]
    public void Disappears_Halfway_Through_A_Turn() => HeadlessPlatformFixture.Run(() =>
    {
        var (window, child) = Show("backface-hidden rotate-y-180");

        Assert.NotEqual(Nothing, Tw.InterpolateTransform(null, child.RenderTransform, 0.4).Value);
        Assert.Equal(Nothing, Tw.InterpolateTransform(null, child.RenderTransform, 0.6).Value);
        Assert.Equal(Nothing, Tw.InterpolateTransform(child.RenderTransform, null, 0.4).Value);
        Assert.NotEqual(Nothing, Tw.InterpolateTransform(child.RenderTransform, null, 0.6).Value);
        window.Close();
    });

    [Fact]
    public void Leaves_The_Transform_Of_The_Application_Alone() => HeadlessPlatformFixture.Run(() =>
    {
        var own = new RotateTransform(10);
        var child = new Border { RenderTransform = own };
        Tw.SetClass(child, "backface-hidden");

        Assert.Same(own, child.RenderTransform);
    });
}
