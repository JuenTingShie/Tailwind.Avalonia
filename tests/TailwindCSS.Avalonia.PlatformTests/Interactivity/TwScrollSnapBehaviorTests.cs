using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia.PlatformTests.Interactivity;

public class TwScrollSnapBehaviorTests
{
    private static (Window Window, ScrollViewer Viewer) Build(string classes)
    {
        // The headless application has no theme, so ScrollViewer would have no template without one.
        HeadlessPlatformFixture.UseTheme();

        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };

        for (var i = 0; i < 6; i++)
        {
            panel.Children.Add(new Border { Width = 180, Height = 90 });
        }

        var viewer = new ScrollViewer
        {
            Width = 420,
            Height = 120,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = panel,
        };

        Tw.SetClass(viewer, classes);
        var window = new Window { Content = viewer, Width = 600, Height = 300 };
        window.Show();
        window.UpdateLayout();
        return (window, viewer);
    }

    [Fact]
    public void SnapStart_Settles_On_The_Nearest_Card_Start()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (_, viewer) = Build("snap-x snap-start");
            viewer.Offset = new Vector(150, 0);

            Assert.True(Tw.SnapScrollViewer(viewer));
            Assert.Equal(192, viewer.Offset.X, 1);
        });
    }

    [Fact]
    public void SnapCenter_Centers_The_Nearest_Card()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (_, viewer) = Build("snap-x snap-center");
            viewer.Offset = new Vector(150, 0);

            Tw.SnapScrollViewer(viewer);

            // Card 2 spans 192..372, so its centre is 282; the viewport is 420 wide.
            Assert.Equal(282 - (viewer.Viewport.Width / 2), viewer.Offset.X, 1);
        });
    }

    [Fact]
    public void SnapNone_Does_Not_Move()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (_, viewer) = Build("snap-none");
            viewer.Offset = new Vector(150, 0);

            Assert.False(Tw.SnapScrollViewer(viewer));
            Assert.Equal(150, viewer.Offset.X, 1);
        });
    }

    [Theory]
    [InlineData("snap-x", 576)]
    [InlineData("snap-x snap-always", 192)]
    public void SnapAlways_Stops_A_Fling_At_The_Next_Card(string classes, double expected)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (_, viewer) = Build(classes);
            var presenter = viewer.GetVisualDescendants().OfType<ScrollContentPresenter>().First();
            viewer.Offset = new Vector(150, 0);

            presenter.RaiseEvent(CreateFling(1, new Vector(1600, 0)));
            presenter.RaiseEvent(new ScrollGestureEventArgs(1, new Vector(400, 0)));
            presenter.RaiseEvent(new ScrollGestureEndedEventArgs(1));

            Assert.Equal(expected, viewer.Offset.X, 1);
        });
    }

    // Six cards of 180 start every 192, and the content ends at 1140, so the last offset is 720.
    [Theory]
    [InlineData("snap-x", "", "snap-center", 200, 72)]
    [InlineData("snap-x", "snap-start", "snap-center", 60, 72)]
    [InlineData("snap-x", "snap-start", "snap-center", 20, 0)]
    [InlineData("snap-x", "snap-align-none", "snap-end", 500, 0)]
    [InlineData("snap-x snap-start", "", "snap-align-none", 200, 384)]
    [InlineData("snap-x snap-start", "", "snap-align-none", 150, 0)]
    [InlineData("snap-x snap-align-none", "", "", 150, 150)]
    [InlineData("snap-x snap-align-none", "", "snap-start", 500, 192)]
    [InlineData("snap-x", "snap-align-none snap-start", "snap-start snap-align-none", 150, 0)]
    [InlineData("snap-x", "snap-align-none", "max-md:snap-start", 600, 192)]
    public void A_Child_Decides_Where_It_Snaps(string classes, string first, string second, double from, double expected)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (window, viewer) = Build(classes);
            var cards = ((Panel)viewer.Content!).Children;
            Tw.SetClass(cards[0], first);
            Tw.SetClass(cards[1], second);
            window.UpdateLayout();
            viewer.Offset = new Vector(from, 0);

            Tw.SnapScrollViewer(viewer);
            Assert.Equal(expected, viewer.Offset.X, 1);
            window.Close();
        });
    }

    // It snaps within a third of the 420 wide viewport. Only the first card is a stop.
    [Theory]
    [InlineData("snap-x snap-proximity", 130, 0)]
    [InlineData("snap-proximity snap-x", 150, 150)]
    [InlineData("snap-x snap-proximity snap-mandatory", 150, 0)]
    [InlineData("snap-x snap-proximity snap-always", 150, 150)]
    [InlineData("snap-proximity", 130, 130)]
    [InlineData("snap-x snap-proximity snap-none", 130, 130)]
    public void SnapProximity_Only_Snaps_Close_To_A_Stop(string classes, double from, double expected)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (window, viewer) = Build(classes);
            Tw.SetClass(((Panel)viewer.Content!).Children[0], "snap-start");
            viewer.Offset = new Vector(from, 0);

            Tw.SnapScrollViewer(viewer);
            Assert.Equal(expected, viewer.Offset.X, 1);
            window.Close();
        });
    }

    [Fact]
    public void SnapProximity_Settles_By_Itself_And_Lets_A_Touch_Stop_Anywhere()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (window, viewer) = Build("snap-x snap-proximity");
            var presenter = viewer.GetVisualDescendants().OfType<ScrollContentPresenter>().First();
            Tw.SetClass(((Panel)viewer.Content!).Children[0], "snap-start");

            presenter.RaiseEvent(new ScrollGestureEventArgs(1, new Vector(300, 0)));
            presenter.RaiseEvent(new ScrollGestureEndedEventArgs(1));
            Assert.Equal(300, viewer.Offset.X, 1);

            viewer.Offset = new Vector(100, 0);
            WaitForTimers();
            Assert.Equal(0, viewer.Offset.X);

            viewer.Offset = new Vector(300, 0);
            WaitForTimers();
            Assert.Equal(300, viewer.Offset.X);

            Tw.SetClass(viewer, "snap-x");
            viewer.Offset = new Vector(301, 0);
            WaitForTimers();
            Assert.Equal(0, viewer.Offset.X);
            Assert.Equal(global::Avalonia.Controls.Primitives.SnapPointsType.Mandatory, viewer.HorizontalSnapPointsType);

            Tw.SetClass(viewer, "");
            viewer.Offset = new Vector(150, 0);
            WaitForTimers();
            Assert.Equal(150, viewer.Offset.X);

            Tw.SetClass(viewer, "snap-x");
            viewer.Offset = new Vector(151, 0);
            WaitForTimers();
            Assert.Equal(0, viewer.Offset.X);
            window.Close();
        });
    }

    // RunJobs does not wait for timers, so this runs the dispatcher for longer than snapping takes to start.
    private static void WaitForTimers()
    {
        var frame = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => frame.Continue = false, TimeSpan.FromMilliseconds(400));
        Dispatcher.UIThread.PushFrame(frame);
    }

    // Only Avalonia's own gesture recognizer can create these, and driving it with touch input depends on real time.
    private static RoutedEventArgs CreateFling(int id, Vector inertia) =>
        (RoutedEventArgs)Activator.CreateInstance(
            typeof(ScrollGestureInertiaStartingEventArgs),
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [id, inertia],
            null)!;

    [Theory]
    [InlineData("bg-white", 150)]
    [InlineData("snap-y", 150)]
    [InlineData("snap-x", 192)]
    [InlineData("snap-proximity", 192)]
    public void Only_A_Snap_Class_Moves_The_Offset(string classes, double expected)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (window, viewer) = Build("");
            viewer.HorizontalSnapPointsType = SnapPointsType.Mandatory;
            Tw.SetClass(viewer, classes);
            viewer.Offset = new Vector(150, 0);

            Tw.SnapScrollViewer(viewer);

            Assert.Equal(expected, viewer.Offset.X, 1);
            window.Close();
        });
    }

    // A header that is in sight at every offset would be the nearest stop each time.
    [Theory]
    [InlineData("sticky top-0", 140, 130)]
    [InlineData("sticky top-0", 10, 0)]
    [InlineData("sticky top-0 snap-start snap-always", 10, 0)]
    public void A_Sticky_Child_Is_A_Stop_At_Its_Own_Place(string header, double from, double expected) => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var first = new Border { Height = 30 };
        Tw.SetClass(first, header);
        var panel = new StackPanel { Children = { first } };

        for (var i = 0; i < 6; i++)
        {
            panel.Children.Add(new Border { Height = 100 });
        }

        var viewer = new ScrollViewer { Height = 200, Content = panel };
        Tw.SetClass(viewer, "snap-y snap-start");
        var window = LayoutWindow.Show(viewer, height: 200);

        viewer.Offset = new Vector(0, from);
        LayoutWindow.Settle(window);
        Tw.SnapScrollViewer(viewer);

        Assert.Equal(expected, viewer.Offset.Y, 1);
        window.Close();
    });
}
