using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Logging;
using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// Every element that has or had classes and is still in use, wherever it is: a theme changes them all. The table does
    /// not keep an element alive.
    /// </summary>
    private static readonly ConditionalWeakTable<AvaloniaObject, ElementState> ElementStates = [];

    /// <summary>
    /// The text that the current theme was read from. It is not always the old value of the property: a test can have an
    /// application of its own, with the theme of the one before.
    /// </summary>
    private static string? _themeText;

    private static void HandleThemeChanged(Application application, AvaloniaPropertyChangedEventArgs args)
    {
        var text = args.NewValue as string;

        if (text == _themeText)
        {
            return;
        }

        _themeText = text;
        ThemeVariables.Current = ThemeVariables.Parse(
            text,
            (problem, _, _) => Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(application, "Tw.Theme: {Problem}", problem));

        foreach (var (element, state) in ElementStates.ToArray())
        {
            if (element.CheckAccess())
            {
                state.FollowTheme();
            }
            else
            {
                element.Dispatcher.Post(state.FollowTheme);
            }
        }
    }
}
