using System.Reflection;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Threading;

namespace TwClass.PlatformTests;

/// <summary>
/// The time of the animations and transitions in a window. It only goes on when a test says so, so how fast the computer
/// is makes no difference.
/// </summary>
/// <remarks>
/// Avalonia has such a clock for its own tests, but both the property and the interface are internal.
/// </remarks>
public class TestClock : DispatchProxy
{
    private static readonly AvaloniaProperty ClockProperty = (AvaloniaProperty)typeof(Animatable)
        .GetField("ClockProperty", BindingFlags.NonPublic | BindingFlags.Static)!
        .GetValue(null)!;

    private readonly List<IObserver<TimeSpan>> _observers = [];
    private TimeSpan _now;

    /// <summary>
    /// Gives the window a clock that stands still. This has to come before anything in it starts to move.
    /// </summary>
    internal static TestClock For(Window window)
    {
        var clock = Create(ClockProperty.PropertyType, typeof(TestClock));
        window.SetValue(ClockProperty, clock);
        return (TestClock)clock;
    }

    /// <summary>
    /// Lets the time go on in steps as long as a frame, also for what has only just started.
    /// </summary>
    internal void Advance(int milliseconds)
    {
        const int frame = 10;
        Tick();

        for (var passed = 0; passed < milliseconds; passed += frame)
        {
            _now += TimeSpan.FromMilliseconds(Math.Min(frame, milliseconds - passed));
            Tick();
        }
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        switch (targetMethod!.Name)
        {
            case "Subscribe":
                var observer = (IObserver<TimeSpan>)args![0]!;
                _observers.Add(observer);
                return new Subscription(() => _observers.Remove(observer));
            case "get_PlayState":
                return PlayState.Run;
            default:
                throw new NotSupportedException(targetMethod.Name);
        }
    }

    private void Tick()
    {
        // What was set just before starts with a job, and some of it needs the layout.
        Dispatcher.UIThread.RunJobs();

        foreach (var observer in _observers.ToArray())
        {
            observer.OnNext(_now);
        }

        Dispatcher.UIThread.RunJobs();
    }

    private sealed class Subscription(Action end) : IDisposable
    {
        public void Dispose() => end();
    }
}
