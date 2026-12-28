using Avalonia.Logging;

namespace TailwindCSS.Avalonia.ClassList;

/// <summary>
/// Remembers whether TailwindCSS.Avalonia logged a warning, which is how it reports a class it ignored.
/// </summary>
internal sealed class TwWarningSink : ILogSink
{
    public bool HasWarning { get; private set; }

    public void Clear() => HasWarning = false;

    public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == "TailwindCSS.Avalonia";

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
        HasWarning |= IsEnabled(level, area);

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
        HasWarning |= IsEnabled(level, area);
}
