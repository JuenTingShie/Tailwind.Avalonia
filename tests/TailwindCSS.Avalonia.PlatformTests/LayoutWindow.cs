using Avalonia.Controls;
using Avalonia.Threading;

namespace TailwindCSS.Avalonia.PlatformTests;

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
    /// A value that depends on the layout is written after a layout pass and used in the next one.
    /// </summary>
    public static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }
}
