using Avalonia;
using Avalonia.Headless;
using Avalonia.Logging;
using Avalonia.Threading;

[assembly: AssemblyFixture(typeof(TailwindCSS.Avalonia.Sample.Tests.SampleHeadless))]

namespace TailwindCSS.Avalonia.Sample.Tests;

/// <summary>
/// Boots the real sample <see cref="App"/> (Fluent theme and the docs styles) on the headless
/// platform once, and records every warning TailwindCSS.Avalonia logs so a test can assert a page is clean.
/// </summary>
public sealed class SampleHeadless : IDisposable
{
    private static readonly Lock RunLock = new();
    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(SampleAppEntry));

    internal static readonly TwWarningSink Warnings = new();

    public SampleHeadless()
    {
        Run(static () => Logger.Sink = Warnings);
    }

    public static void Run(Action action)
    {
        lock (RunLock)
        {
            Session.Dispatch(
                () =>
                {
                    action();

                    // What is left to do for an opened page, such as filtering its pictures, otherwise counts as cleaning up.
                    // Avalonia gives up on that after 5 seconds, which a busy computer needs, and then raises no Loaded event
                    // in any later test.
                    Dispatcher.UIThread.RunJobs();
                },
                CancellationToken.None).GetAwaiter().GetResult();
        }
    }

    public void Dispose() => Session.Dispose();
}

public static class SampleAppEntry
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            // The real renderer measures text with the real fonts, which decides what fits on a phone.
            .UseSkia()
            .WithInterFont()
            .WithSampleSerifFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

internal sealed class TwWarningSink : ILogSink
{
    private readonly List<string> _messages = [];

    public IReadOnlyList<string> Messages => _messages;

    public void Clear() => _messages.Clear();

    public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == "TailwindCSS.Avalonia";

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
    {
        if (IsEnabled(level, area))
        {
            _messages.Add(messageTemplate);
        }
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (IsEnabled(level, area))
        {
            _messages.Add($"{messageTemplate} [{string.Join(", ", propertyValues)}]");
        }
    }
}
