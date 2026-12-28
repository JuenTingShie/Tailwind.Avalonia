using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace TailwindCSS.Avalonia.PlatformTests.Core;

/// <summary>
/// Many classes watch something that lives longer than the element, such as the window or the parent. None of them may
/// keep an element in memory that the application has removed.
/// </summary>
public class TwRemovedElementTests
{
    [Theory]
    [InlineData("shadow-lg")]
    [InlineData("ring-2 inset-shadow-sm")]
    [InlineData("w-1/2 h-screen")]
    [InlineData("sticky top-0")]
    [InlineData("absolute inset-0")]
    [InlineData("rotate-x-45")]
    [InlineData("bg-linear-to-r from-red-500 p-4 mask-r-from-50% mask-clip-content")]
    [InlineData("border-2 border-dashed border-l-red-500")]
    [InlineData("bg-current border-inherit")]
    [InlineData("sm:p-4 md:p-6")]
    [InlineData("@sm:p-4")]
    [InlineData("dark:p-4")]
    [InlineData("group-hover:p-4 peer-focus:p-4 first:p-2")]
    [InlineData("animate-spin")]
    [InlineData("transition opacity-50")]
    [InlineData("col-span-full")]
    [InlineData("self-center")]
    [InlineData("**:p-4")]
    public void Is_Not_Kept_Alive(string classes) => HeadlessPlatformFixture.Run(() =>
        AssertReleased(classes, static () => new Border { Child = new TextBlock { Text = "Text" } }));

    [Theory]
    [InlineData("grayscale")]
    [InlineData("object-cover object-left")]
    public void An_Image_Is_Not_Kept_Alive_By_Its_Picture(string classes)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var picture = new RenderTargetBitmap(new PixelSize(20, 20));
            AssertReleased(classes, () => new Image { Source = picture });
            GC.KeepAlive(picture);
        });
    }

    private static void AssertReleased(string classes, Func<Control> create)
    {
        AssertReleased(classes, classes, create);

        // What the classes watched is let go of when they change, or never.
        AssertReleased(classes, "opacity-90", create);
    }

    private static void AssertReleased(string classes, string later, Func<Control> create)
    {
        HeadlessPlatformFixture.UseTheme();
        var grid = new Grid();
        Tw.SetClass(grid, "group @container perspective-near grid-cols-2 items-center divide-y-2 text-red-500 border-red-500");
        var window = LayoutWindow.Show(new ScrollViewer { Content = grid });
        var removed = AddAndRemove(window, grid, classes, later, create);

        // The renderer and the dispatcher can hold on to an element for a moment.
        for (var i = 0; i < 10 && removed.IsAlive; i++)
        {
            Draw(window);
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(removed.IsAlive);
        window.Close();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddAndRemove(Window window, Grid grid, string classes, string later, Func<Control> create)
    {
        var element = create();
        Tw.SetClass(element, classes);
        grid.Children.Add(new Border());
        grid.Children.Add(element);
        Draw(window);
        Assert.Same(window, TopLevel.GetTopLevel(element));
        Tw.SetClass(element, later);
        grid.Children.Remove(element);
        return new WeakReference(element);
    }

    private static void Draw(Window window)
    {
        LayoutWindow.Settle(window);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
