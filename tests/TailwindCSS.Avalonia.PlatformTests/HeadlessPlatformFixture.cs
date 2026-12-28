using Avalonia;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;
using Avalonia.Themes.Fluent2;
using Avalonia.VisualTree;

[assembly: AssemblyFixture(typeof(TailwindCSS.Avalonia.PlatformTests.HeadlessPlatformFixture))]

namespace TailwindCSS.Avalonia.PlatformTests;

/// <summary>
/// Starts Avalonia's headless platform once, before any test runs, so every test sees the same platform services
/// (such as the cursor factory) and no test races another while they are being registered. The session also owns
/// the UI thread: tests that touch thread-affine objects such as transitions run their body on it through
/// <see cref="Run"/>.
/// </summary>
public sealed class HeadlessPlatformFixture : IDisposable
{
    private static readonly Lock RunLock = new();

    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(HeadlessAppEntry));

    /// <summary>
    /// Whether the tests use Fluent2Theme instead of FluentTheme. The test workflow runs them once with each.
    /// </summary>
    public static bool UsesFluent2 { get; } = Environment.GetEnvironmentVariable("TEST_THEME") == "Fluent2";

    public HeadlessPlatformFixture()
    {
        // Touch the session so the platform is registered before the first test, not lazily inside one.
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
    /// Adds the theme to the application, which has none at first, so controls have no template.
    /// </summary>
    public static void UseTheme()
    {
        var app = Application.Current!;

        if (app.Styles.Any(static style => style is FluentTheme or Fluent2Theme))
        {
            return;
        }

        app.Styles.Add(UsesFluent2 ? new Fluent2Theme() : new FluentTheme());
    }

    /// <summary>
    /// Fluent2Theme fades the background of some buttons itself. This takes the fades out, for tests that read a color
    /// right after a change.
    /// </summary>
    public static void RemoveThemeFades(Visual root)
    {
        foreach (var part in root.GetVisualDescendants().OfType<ContentPresenter>())
        {
            part.Transitions = null;
        }
    }

    public void Dispose() => Session.Dispose();
}

public static class HeadlessAppEntry
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
