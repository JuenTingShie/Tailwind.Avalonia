using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;

[assembly: AssemblyFixture(typeof(TailwindCSS.Avalonia.RenderTests.RenderPlatformFixture))]

namespace TailwindCSS.Avalonia.RenderTests;

/// <summary>
/// Starts the headless platform once with the real Skia renderer, so tests can check the pixels a class produces
/// instead of the properties it sets.
/// </summary>
public sealed class RenderPlatformFixture : IDisposable
{
    private static readonly Lock RunLock = new();

    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(RenderAppEntry));

    public RenderPlatformFixture()
    {
        // Register the platform before the first test, not lazily inside one.
        Run(static () => { });
    }

    /// <summary>
    /// Runs an action on the headless UI thread and rethrows any failure.
    /// </summary>
    public static void Run(Action action)
    {
        // Tests run in parallel; the session hands work to one UI thread, so callers take turns.
        lock (RunLock)
        {
            Session.Dispatch(action, CancellationToken.None).GetAwaiter().GetResult();
        }
    }

    /// <summary>
    /// Shows the content in a white window of the given size and returns the pixels Skia drew. The scaling is
    /// the number of device pixels per unit, as on a high-density screen. With a change, the pixels are those after a
    /// content that is already on screen has changed.
    /// </summary>
    internal static RenderedFrame Render(Control content, int width, int height, double scaling = 1, Action? change = null)
    {
        var window = new Window
        {
            Width = width,
            Height = height,
            Background = Brushes.White,
            Content = content,
        };
        window.Show();
        try
        {
            window.SetRenderScaling(scaling);

            if (change is not null)
            {
                window.CaptureRenderedFrame()?.Dispose();
                change();
            }

            using var bitmap = window.CaptureRenderedFrame()
                ?? throw new InvalidOperationException("The headless window rendered no frame.");
            return new RenderedFrame(bitmap);
        }
        finally
        {
            window.Close();
        }
    }

    public void Dispose() => Session.Dispose();
}

public static class RenderAppEntry
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<Application>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
