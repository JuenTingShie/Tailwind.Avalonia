using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Avalonia.Threading;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The name by which accent-* refers to <see cref="AccentBrushProperty"/>.
    /// </summary>
    private const string AccentBrushName = "AccentBrush";

    /// <summary>
    /// The name by which scrollbar-thumb-* refers to <see cref="ScrollBarThumbBrushProperty"/>.
    /// </summary>
    private const string ScrollBarThumbBrushName = "ScrollBarThumbBrush";

    /// <summary>
    /// The name by which scrollbar-track-* refers to <see cref="ScrollBarTrackBrushProperty"/>.
    /// </summary>
    private const string ScrollBarTrackBrushName = "ScrollBarTrackBrush";

    // The parts these colors are for have no property on the control. The theme looks them up as resources, so each control
    // gets resources of its own. All three are inherited, as in CSS.
    private static readonly AttachedProperty<IBrush?> AccentBrushProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, IBrush?>(AccentBrushName, inherits: true);

    private static readonly AttachedProperty<IBrush?> ScrollBarThumbBrushProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, IBrush?>(ScrollBarThumbBrushName, inherits: true);

    private static readonly AttachedProperty<IBrush?> ScrollBarTrackBrushProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, IBrush?>(ScrollBarTrackBrushName, inherits: true);

    /// <summary>
    /// The resources that the classes added to a control.
    /// </summary>
    private static readonly AttachedProperty<ThemeColors?> ThemeColorsProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, ThemeColors?>("ThemeColors");

    /// <summary>
    /// The value of accent-auto, which leaves the color to the theme inside an element that has another one. It has a class
    /// of its own because the table of keywords needs it before the fields in this file are set.
    /// </summary>
    private static class AutoAccent
    {
        public static readonly IBrush Brush = new ImmutableSolidColorBrush(default(Color));
    }

    private static readonly string[] ControlStates = ["", "PointerOver", "Pressed"];

    // shortcut: these are the names in FluentTheme and Fluent2Theme, add those of another theme when it has to work there.
    private static readonly string[] AccentKeys =
    [
        .. InEachState(
            "CheckBoxCheckBackgroundFillChecked",
            "CheckBoxCheckBackgroundStrokeChecked",
            "CheckBoxCheckBackgroundFillIndeterminate",
            "CheckBoxCheckBackgroundStrokeIndeterminate",
            "RadioButtonOuterEllipseCheckedFill",
            "RadioButtonOuterEllipseCheckedStroke",
            "ToggleSwitchFillOn",
            "ToggleSwitchStrokeOn",
            "SliderTrackValueFill",
            "SliderThumbBackground"),

        // A progress bar, in FluentTheme and in Fluent2Theme.
        "SystemControlHighlightAccentBrush",
        "ProgressBarForeground",
    ];

    private static readonly string[] OnAccentKeys = InEachState(
        "CheckBoxCheckGlyphForegroundChecked",
        "CheckBoxCheckGlyphForegroundIndeterminate",
        "RadioButtonCheckGlyphFill",
        "ToggleSwitchKnobFillOn");

    private static readonly string[] ScrollBarThumbKeys =
    [
        // The first is for FluentTheme and the second for Fluent2Theme.
        "ScrollBarThumbBackgroundColor",
        "ScrollBarThumbBackground",
        "ScrollBarPanningThumbBackground",
        "ScrollBarThumbFillPointerOver",
        "ScrollBarThumbFillPressed",
    ];

    private static readonly string[] ScrollBarTrackKeys = ["ScrollBarTrackFill", "ScrollBarTrackFillPointerOver"];

    private static string[] InEachState(params string[] names) =>
        [.. names.SelectMany(static _ => ControlStates, static (name, state) => name + state)];

    private static void RegisterThemeColorHandlers()
    {
        AccentBrushProperty.Changed.AddClassHandler<Control>(static (control, _) =>
        {
            if (control is CheckBox or RadioButton or ToggleSwitch or Slider or ProgressBar)
            {
                SetThemeColors(control, AccentColorsOf(control.GetValue(AccentBrushProperty)));
            }
        });
        ScrollBarThumbBrushProperty.Changed.AddClassHandler<ScrollBar>(static (bar, _) => SetScrollBarColors(bar));
        ScrollBarTrackBrushProperty.Changed.AddClassHandler<ScrollBar>(static (bar, _) => SetScrollBarColors(bar));
    }

    private static ResourceDictionary? AccentColorsOf(IBrush? accent)
    {
        if (accent is not ISolidColorBrush solid || ReferenceEquals(accent, AutoAccent.Brush))
        {
            return null;
        }

        var resources = new ResourceDictionary();
        AddAll(resources, AccentKeys, accent);

        // Browsers draw the check mark in black or white, whichever is easier to see. What lies behind an accent that is
        // not opaque depends on the theme.
        AddOnAccent(ThemeVariant.Light, 255);
        AddOnAccent(ThemeVariant.Dark, 0);
        return resources;

        void AddOnAccent(ThemeVariant theme, double behind)
        {
            var color = solid.Color;
            var opacity = color.A / 255.0 * solid.Opacity;
            var brightness = (((0.299 * color.R) + (0.587 * color.G) + (0.114 * color.B)) * opacity) + (behind * (1 - opacity));
            var colors = new ResourceDictionary();
            AddAll(colors, OnAccentKeys, brightness > 150 ? Brushes.Black : Brushes.White);
            resources.ThemeDictionaries[theme] = colors;
        }
    }

    private static void SetScrollBarColors(ScrollBar bar)
    {
        var thumb = bar.GetValue(ScrollBarThumbBrushProperty);
        var track = bar.GetValue(ScrollBarTrackBrushProperty);

        if (thumb is null && track is null)
        {
            SetThemeColors(bar, null);
            return;
        }

        var resources = new ResourceDictionary();
        AddAll(resources, ScrollBarThumbKeys, thumb ?? Brushes.Transparent);
        AddAll(resources, ScrollBarTrackKeys, track ?? Brushes.Transparent);
        SetThemeColors(bar, resources);
    }

    private static void AddAll(ResourceDictionary resources, string[] keys, IBrush brush)
    {
        foreach (var key in keys)
        {
            resources[key] = brush;
        }
    }

    /// <summary>
    /// Replaces the resources of the classes. They are merged in, so that resources the application sets on the control win.
    /// </summary>
    private static void SetThemeColors(Control control, ResourceDictionary? resources)
    {
        control.GetValue(ThemeColorsProperty)?.Dispose();
        control.SetValue(ThemeColorsProperty, resources is null ? null : new ThemeColors(control, resources));
    }

    /// <summary>
    /// Resources in a control, also when the application gives it another dictionary.
    /// </summary>
    private sealed class ThemeColors : IDisposable
    {
        private readonly Control _control;
        private readonly ResourceDictionary _colors;
        private IResourceDictionary? _owner;
        private bool _isDisposed;

        public ThemeColors(Control control, ResourceDictionary colors)
        {
            _control = control;
            _colors = colors;
            Merge();
            control.ResourcesChanged += OnResourcesChanged;
        }

        public void Dispose()
        {
            _isDisposed = true;
            _control.ResourcesChanged -= OnResourcesChanged;
            _owner?.MergedDictionaries.Remove(_colors);
            _owner = null;
        }

        private void OnResourcesChanged(object? sender, ResourcesChangedEventArgs e)
        {
            // Avalonia reports that the old dictionary goes before the control has the new one, and nothing after that when
            // the new one is empty.
            if (_owner is not null && (_control.Resources != _owner || _owner.Owner != _control))
            {
                Dispatcher.UIThread.Post(Merge, DispatcherPriority.Send);
            }
        }

        private void Merge()
        {
            var resources = _control.Resources;

            if (_isDisposed || resources == _owner)
            {
                return;
            }

            _owner?.MergedDictionaries.Remove(_colors);
            _owner = resources;

            // First, because the last one wins and the application can have merged in some as well.
            resources.MergedDictionaries.Insert(0, _colors);
        }
    }

    /// <summary>
    /// Finishes the colors of scrollbar-thumb-* and scrollbar-track-*, which are one property in CSS: the one that has no
    /// class is transparent. An inherited color needs no value.
    /// </summary>
    private static void CompleteThemeColors(Dictionary<string, object> values)
    {
        var hasThumb = values.ContainsKey(ScrollBarThumbBrushName);

        if (hasThumb != values.ContainsKey(ScrollBarTrackBrushName))
        {
            values[hasThumb ? ScrollBarTrackBrushName : ScrollBarThumbBrushName] = Brushes.Transparent;
        }

        foreach (var name in (string[])[AccentBrushName, ScrollBarThumbBrushName, ScrollBarTrackBrushName])
        {
            if (values.GetValueOrDefault(name) is ColorUtility { IsInherit: true })
            {
                values.Remove(name);
            }
        }
    }
}
