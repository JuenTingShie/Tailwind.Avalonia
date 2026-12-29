using Avalonia.Controls;
using Avalonia.Headless;

namespace TwClass.Sample.Tests;

/// <summary>
/// One window with the real shell for all pages of a test, because opening the shell takes longer than opening a page.
/// </summary>
/// <remarks>
/// Only for use inside <see cref="SampleHeadless.Run"/>, and for tests that do not change the shell.
/// </remarks>
internal sealed class SharedShellWindow(double width, double height, double scaling = 1)
{
    private SampleShell? _shell;
    private Window? _window;

    /// <summary>
    /// Goes to a page, as a reader would, and returns its control.
    /// </summary>
    public Control Navigate(string section, string page)
    {
        if (_shell is null)
        {
            _shell = new SampleShell();
            _window = new Window { Width = width, Height = height, Content = _shell };
            _window.Show();
            _window.SetRenderScaling(scaling);
        }

        var view = _shell.Navigate(section, page);
        _window!.UpdateLayout();
        return view;
    }

    public void UpdateLayout() => _window!.UpdateLayout();
}
