using Avalonia.Logging;

namespace TwClass.ClassList;

/// <summary>
/// Remembers whether Tw.Class logged a warning, which is how it reports a class it ignored.
/// </summary>
internal sealed class TwWarningSink : ILogSink
{
    public bool HasWarning { get; private set; }

    public void Clear() => HasWarning = false;

    public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == "Tw.Class";

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
        HasWarning |= IsEnabled(level, area);

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
        HasWarning |= IsEnabled(level, area);
}
