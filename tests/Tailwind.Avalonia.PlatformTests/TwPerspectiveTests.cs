using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;

namespace Tailwind.Avalonia.PlatformTests;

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
