using Avalonia.Controls;
using Avalonia.Threading;

namespace TwClass.PlatformTests;

/// <summary>
/// A window for classes that depend on the layout.
/// </summary>
internal static class LayoutWindow
{
    public static Window Show(Control content, double width = 800, double height = 600)
    {
        var window = new Window { Content = content, Width = width, Height = height };
        window.Show();
        Settle(window);
        return window;
    }

    /// <summary>
    /// The same with a clock that the test moves, for animations and transitions.
    /// </summary>
    public static (Window Window, TestClock Clock) ShowWithClock(Control content)
    {
        var window = new Window { Content = content, Width = 800, Height = 600 };
        var clock = TestClock.For(window);
        window.Show();
        Settle(window);
        return (window, clock);
    }

    /// <summary>
    /// A value that depends on the layout is written after a layout pass and used in the next one.
    /// </summary>
    public static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
}
