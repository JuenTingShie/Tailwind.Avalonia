using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;

namespace TailwindCSS.Avalonia.PlatformTests.Transforms;

public class TwPerspectiveTests
{
    private const string Child = "w-25 h-25 rotate-y-60";

    /// <summary>
    /// Lays out a 200 by 200 parent with a 100 by 100 child in its center.
    /// </summary>
    private static (Border Parent, Border Child) Show(string parentClasses, string childClasses)
    {
        var child = new Border();
        var parent = new Border { Width = 200, Height = 200, Child = child };
        Tw.SetClass(child, childClasses);
        Tw.SetClass(parent, parentClasses);
        new Window { Width = 400, Height = 400, Content = parent }.Show();
        Dispatcher.UIThread.RunJobs();
        return (parent, child);
    }

    /// <summary>
    /// Where a point of the child ends up in its parent.
    /// </summary>
    private static Point InParent(Border child, Point point) => child.TranslatePoint(point, (Visual)child.Parent!)!.Value;

    private static void AssertNear(Point expected, Point actual)
    {
        Assert.Equal(expected.X, actual.X, 3);
        Assert.Equal(expected.Y, actual.Y, 3);
    }

    /// <summary>
    /// The corner at 100, 0 of a 100 by 100 child at <paramref name="childX"/>, 50 that is turned by rotate-y-60, seen
    /// from <paramref name="distance"/> in front of the viewpoint. The corner moves away from the viewer.
    /// </summary>
    private static Point ExpectedCorner(double childX, double distance, double viewX, double viewY)
    {
        var depth = 50 * Math.Sin(Math.PI / 3);
        var scale = distance / (distance + depth);
        return new Point(viewX + ((childX + 50 + 25 - viewX) * scale), viewY + ((50 - viewY) * scale));
    }

    [Theory]
    [InlineData("perspective-dramatic", 100)]
    [InlineData("perspective-near", 300)]
    [InlineData("perspective-normal", 500)]
    [InlineData("perspective-midrange", 800)]
    [InlineData("perspective-distant", 1200)]
    [InlineData("perspective-[750px]", 750)]
    public void Perspective_Foreshortens_The_Children(string classes, double distance) => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show(classes, Child);

        AssertNear(ExpectedCorner(50, distance, 100, 100), InParent(child, new Point(100, 0)));
    });

    [Theory]
    [InlineData("")]
    [InlineData("perspective-none")]
    [InlineData("perspective-near perspective-none")]
    [InlineData("perspective-origin-top")]
    [InlineData("perspective-")]
    [InlineData("perspective-foo")]
    [InlineData("perspective-[-5px]")]
    [InlineData("perspective-300")]
    public void Without_A_Distance_The_Rotation_Is_Flat(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show(classes, Child);

        Assert.False(child.RenderTransform!.Value.ContainsPerspective());
        AssertNear(new Point(125, 50), InParent(child, new Point(100, 0)));
    });

    [Theory]
    [InlineData("perspective-origin-center", 100, 100)]
    [InlineData("perspective-origin-top-left", 0, 0)]
    [InlineData("perspective-origin-right", 200, 100)]
    [InlineData("perspective-origin-bottom", 100, 200)]
    [InlineData("perspective-origin-[25%_75%]", 50, 150)]
    [InlineData("perspective-origin-[10px_20px]", 10, 20)]
    public void Perspective_Origin_Moves_The_Viewpoint(string classes, double x, double y) => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show($"perspective-near {classes}", Child);

        AssertNear(ExpectedCorner(50, 300, x, y), InParent(child, new Point(100, 0)));
    });

    [Fact]
    public void Does_Not_Reach_The_Element_Itself_Or_Its_Grandchildren() => HeadlessPlatformFixture.Run(() =>
    {
        var grandchild = new Border();
        Tw.SetClass(grandchild, "w-10 h-10 rotate-y-60");
        var (parent, child) = Show("perspective-near rotate-y-45", Child);
        child.Child = grandchild;
        Dispatcher.UIThread.RunJobs();

        Assert.False(parent.RenderTransform!.Value.ContainsPerspective());
        Assert.True(child.RenderTransform!.Value.ContainsPerspective());
        Assert.False(grandchild.RenderTransform!.Value.ContainsPerspective());
    });

    [Fact]
    public void Reaches_The_Content_Of_A_Control_With_A_Template() => HeadlessPlatformFixture.Run(() =>
    {
        var content = new Border();
        Tw.SetClass(content, Child);
        var host = new ContentControl
        {
            Width = 200,
            Height = 200,
            Content = content,
            // The padding of the part moves the content to 60, 60.
            Template = new FuncControlTemplate<ContentControl>(static (control, _) => new ContentPresenter
            {
                Padding = new Thickness(60, 60, 0, 0),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                VerticalContentAlignment = VerticalAlignment.Top,
                [~ContentPresenter.ContentProperty] = control[~ContentControl.ContentProperty],
            }),
        };
        Tw.SetClass(host, "perspective-near");
        new Window { Width = 400, Height = 400, Content = host }.Show();
        Dispatcher.UIThread.RunJobs();

        AssertNear(ExpectedCorner(60, 300, 100, 90), InParent(content, new Point(100, 0)) - new Point(0, 10));
    });

    [Fact]
    public void Follows_Changes_Of_The_Parent() => HeadlessPlatformFixture.Run(() =>
    {
        var (parent, child) = Show("perspective-near", Child);

        Tw.SetClass(parent, "perspective-distant");
        AssertNear(ExpectedCorner(50, 1200, 100, 100), InParent(child, new Point(100, 0)));

        parent.Width = 300;
        Dispatcher.UIThread.RunJobs();
        AssertNear(ExpectedCorner(100, 1200, 150, 100), InParent(child, new Point(100, 0)));

        Tw.SetClass(parent, null);
        Assert.False(child.RenderTransform!.Value.ContainsPerspective());
    });

    [Fact]
    public void Follows_The_Position_Of_The_Child() => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show("perspective-near", Child);

        child.HorizontalAlignment = HorizontalAlignment.Left;
        Dispatcher.UIThread.RunJobs();

        AssertNear(ExpectedCorner(0, 300, 100, 100), InParent(child, new Point(100, 0)));
    });

    [Fact]
    public void Follows_The_Child_To_Another_Parent() => HeadlessPlatformFixture.Run(() =>
    {
        var (parent, child) = Show("perspective-near", Child);
        parent.Child = null;
        Assert.False(child.RenderTransform!.Value.ContainsPerspective());

        var other = new Border { Width = 200, Height = 200, Child = child };
        Tw.SetClass(other, "perspective-normal");
        new Window { Width = 400, Height = 400, Content = other }.Show();
        Dispatcher.UIThread.RunJobs();
        // The first parent no longer has a say.
        Tw.SetClass(parent, "perspective-dramatic");

        AssertNear(ExpectedCorner(50, 500, 100, 100), InParent(child, new Point(100, 0)));
    });

    [Fact]
    public void Uses_The_Transform_Origin_Of_The_Child() => HeadlessPlatformFixture.Run(() =>
    {
        // Turned around its left edge, the child comes to lie between x = 50 and x = 100.
        var (_, child) = Show("perspective-near", $"{Child} origin-left");

        var scale = 300 / (300 + (100 * Math.Sin(Math.PI / 3)));
        AssertNear(new Point(50, 50), InParent(child, new Point(0, 0)));
        AssertNear(new Point(100, 100 - (50 * scale)), InParent(child, new Point(100, 0)));

        Tw.SetClass(child, Child);
        AssertNear(ExpectedCorner(50, 300, 100, 100), InParent(child, new Point(100, 0)));
    });

    /// <summary>
    /// Where the corner at 100, 0 of a 100 by 100 child ends up when it is moved by x and y from the center of the child
    /// and by z towards a viewer 300px in front of it.
    /// </summary>
    private static Point ExpectedPoint(double x, double y, double z) =>
        new(100 + (x * 300 / (300 - z)), 100 + (y * 300 / (300 - z)));

    /// <summary>
    /// How far rotate-y-60 takes the right edge away from the viewer.
    /// </summary>
    private static readonly double EdgeDepth = 50 * Math.Sin(Math.PI / 3);

    [Theory]
    [InlineData("translate-z-25", 100)]
    [InlineData("-translate-z-25", -100)]
    [InlineData("translate-z-px", 1)]
    [InlineData("translate-z-[30px]", 30)]
    [InlineData("translate-z-25 translate-z-0", 0)]
    public void Translate_Z_Moves_The_Child_Towards_The_Viewer(string classes, double z) => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show("perspective-near", $"w-25 h-25 {classes}");

        AssertNear(ExpectedPoint(50, -50, z), InParent(child, new Point(100, 0)));
        // Without a rotation, it only gets larger or smaller.
        Assert.False(child.RenderTransform!.Value.ContainsPerspective());
    });

    [Fact]
    public void Translate_Z_Moves_The_Child_Away_From_The_Viewpoint() => HeadlessPlatformFixture.Run(() =>
    {
        var (parent, child) = Show("perspective-near perspective-origin-top-left", "w-25 h-25 translate-z-25");
        AssertNear(new Point(225, 75), InParent(child, new Point(100, 0)));

        Tw.SetClass(parent, "perspective-normal perspective-origin-top-left");
        AssertNear(new Point(187.5, 62.5), InParent(child, new Point(100, 0)));
    });

    [Theory]
    [InlineData("scale-z-200", 25, -50, -2, 0)]
    [InlineData("scale-z-0", 25, -50, 0, 0)]
    [InlineData("-scale-z-100", 25, -50, 1, 0)]
    [InlineData("scale-z-[0.5]", 25, -50, -0.5, 0)]
    // scale-50 leaves the depth alone until scale-3d or scale-z-* brings it in.
    [InlineData("scale-50", 12.5, -25, -1, 0)]
    [InlineData("scale-50 scale-3d", 12.5, -25, -0.5, 0)]
    [InlineData("scale-3d scale-50", 12.5, -25, -0.5, 0)]
    [InlineData("scale-50 scale-z-150", 12.5, -25, -1.5, 0)]
    // translate is applied after scale.
    [InlineData("scale-z-50 translate-z-10", 25, -50, -0.5, 40)]
    public void Scale_Z_Changes_The_Depth(string classes, double x, double y, double depth, double z) => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show("perspective-near", $"{Child} {classes}");

        AssertNear(ExpectedPoint(x, y, (EdgeDepth * depth) + z), InParent(child, new Point(100, 0)));
    });

    [Fact]
    public void A_Rotation_Around_An_Axis_Has_Depth() => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show("perspective-near", "w-25 h-25 rotate-[y_60deg]");

        AssertNear(ExpectedCorner(50, 300, 100, 100), InParent(child, new Point(100, 0)));
    });

    // The perspective of the parent treats a function like the class for the same rotation.
    [Theory]
    [InlineData("transform-[rotateY(60deg)]")]
    [InlineData("transform-[rotate3d(0,1,0,60deg)]")]
    public void A_Transform_Function_Has_Depth(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show("perspective-near", $"w-25 h-25 {classes}");

        AssertNear(ExpectedCorner(50, 300, 100, 100), InParent(child, new Point(100, 0)));
    });

    [Fact]
    public void A_Transition_Moves_Through_The_Depth() => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show("perspective-near", $"{Child} scale-z-200 translate-z-25");
        var (_, plain) = Show("perspective-near", Child);

        var halfway = Tw.InterpolateTransform(plain.RenderTransform, child.RenderTransform, 0.5).Value;

        AssertNear(ExpectedPoint(25, -50, (EdgeDepth * -1.5) + 50) - new Point(100, 100), halfway.Transform(new Point(50, -50)));
    });

    [Fact]
    public void A_New_Layout_Does_Not_Animate() => HeadlessPlatformFixture.Run(() =>
    {
        var (parent, child) = Show("perspective-near", $"{Child} transition-transform duration-1000");

        parent.Width = 300;
        Dispatcher.UIThread.RunJobs();

        AssertNear(ExpectedCorner(100, 300, 150, 100), InParent(child, new Point(100, 0)));
        Assert.Single(child.Transitions!);
    });

    [Fact]
    public void A_Transition_Keeps_The_Perspective_On_The_Way() => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show("perspective-near", "w-25 h-25 rotate-y-120");

        var halfway = Tw.InterpolateTransform(null, child.RenderTransform, 0.5).Value;

        // Relative to the center of the child, which is also the viewpoint.
        AssertNear(ExpectedCorner(50, 300, 100, 100) - new Point(100, 100), halfway.Transform(new Point(50, -50)));
    });

    [Fact]
    public void A_Running_Transition_Turns_Around_The_Axis() => HeadlessPlatformFixture.Run(() =>
    {
        var (_, child) = Show("", "w-25 h-25 transition-transform duration-1000 ease-linear");

        Tw.SetClass(child, "w-25 h-25 transition-transform duration-1000 ease-linear rotate-y-180");

        // The animation clock follows real time, so wait until the box has visibly started to turn.
        for (var i = 0; i < 100 && child.RenderTransform!.Value.M11 is > 0.99; i++)
        {
            Thread.Sleep(10);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }

        // Narrower on the way, and neither turned in the plane nor shorter.
        var matrix = child.RenderTransform!.Value;
        Assert.InRange(matrix.M11, -0.99, 0.99);
        Assert.Equal(0, matrix.M12, 6);
        Assert.Equal(1, matrix.M22, 6);
    });

    [Fact]
    public void An_Element_Turned_Edge_On_Can_Be_Hit_Tested() => HeadlessPlatformFixture.Run(() =>
    {
        var (parent, child) = Show("perspective-near bg-white", "w-25 h-25 rotate-y-90 bg-red-500");

        Assert.NotSame(child, ((Window)parent.Parent!).InputHitTest(new Point(200, 200)));
    });
}
