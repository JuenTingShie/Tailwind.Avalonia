using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.Utilities;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Reports that another set of conditions holds.
    /// </summary>
    /// <param name="isReset">
    /// Whether the element goes back to the look before it appears, which must not animate.
    /// </param>
    private delegate void ConditionsChanged(bool isReset);

    /// <summary>
    /// Watches what an element's variants ask for and reports when the set that holds changes.
    /// </summary>
    private sealed class ConditionTracker : IDisposable, IWeakEventSubscriber<EventArgs>, IWeakEventSubscriber<PlatformColorValues>
    {
        /// <summary>
        /// Weak, because the application outlives its windows.
        /// </summary>
        private static readonly WeakEvent<Application, EventArgs> ApplicationThemeChanged = WeakEvent.Register<Application>(
            static (application, handler) => application.ActualThemeVariantChanged += handler,
            static (application, handler) => application.ActualThemeVariantChanged -= handler);

        /// <summary>
        /// Weak, for the same reason.
        /// </summary>
        private static readonly WeakEvent<IPlatformSettings, PlatformColorValues> SystemColorsChanged =
            WeakEvent.Register<IPlatformSettings, PlatformColorValues>(
                static (settings, handler) => settings.ColorValuesChanged += handler,
                static (settings, handler) => settings.ColorValuesChanged -= handler);

        private readonly StyledElement _element;
        private readonly ConditionsChanged _changed;
        private readonly IReadOnlySet<Condition> _needed;
        private readonly bool _setsTheme;
        private readonly bool _watchesTheme;
        private readonly bool _watchesViewport;

        /// <summary>
        /// One for each element that the conditions look at: this one, and the ones that have a * class for it.
        /// </summary>
        private readonly Dictionary<StyledElement, ElementWatcher> _watchers;
        private readonly AppearanceWatcher? _appearance;
        private readonly ContainerWatcher? _containers;
        private StyledElement? _themeSource;
        private Application? _application;
        private IPlatformSettings? _platform;
        private ViewportWatcher? _viewport;

        /// <summary>
        /// Null until the element is in a window. No breakpoint applies then.
        /// </summary>
        private Size? _viewportSize;

        /// <param name="element">
        /// The element whose states to watch.
        /// </param>
        /// <param name="needed">
        /// What its variants ask for.
        /// </param>
        /// <param name="setsTheme">
        /// Whether the element's own classes change its theme. dark: then looks at the theme around the element, as
        /// scheme-light dark:scheme-dark needs. With its own theme, dark:scheme-light would switch itself on and off forever.
        /// </param>
        /// <param name="changed">
        /// Called when another set of conditions holds.
        /// </param>
        public ConditionTracker(StyledElement element, IReadOnlySet<Condition> needed, bool setsTheme, ConditionsChanged changed)
        {
            _element = element;
            _needed = needed;
            _setsTheme = setsTheme;
            _changed = changed;
            var media = needed.Where(static condition => condition.IsMedia).Select(static condition => WithoutNot(condition).Kind).ToHashSet();
            _watchesTheme = media.Contains(ConditionKind.Dark);
            _watchesViewport = media.Overlaps(
                [ConditionKind.MinWidth, ConditionKind.MaxWidth, ConditionKind.Portrait, ConditionKind.Landscape]);
            _watchers = needed
                .Where(static condition => !condition.IsMedia && condition.Kind is not (ConditionKind.Children or ConditionKind.Descendants))
                .GroupBy(condition => condition.Source ?? element)
                .ToDictionary(static source => source.Key, source => new ElementWatcher(source.Key, source, Refresh));

            if (_watchesTheme && setsTheme)
            {
                element.PropertyChanged += OnPropertyChanged;
            }

            var containers = needed.Where(static condition => condition.IsMedia).Select(WithoutNot).Where(static condition => condition.IsAboutContainer).ToArray();

            if (containers.Length > 0)
            {
                _containers = new ContainerWatcher(element, containers.Select(static condition => condition.Marker), Refresh);
                element.AttachedToLogicalTree += OnContainersChanged;
            }

            if (_watchesViewport)
            {
                element.AttachedToLogicalTree += OnAttachedToLogicalTree;
                element.DetachedFromLogicalTree += OnDetachedFromLogicalTree;
                WatchViewport();
            }

            if (_watchesTheme)
            {
                WatchTheme();
            }

            if (media.Contains(ConditionKind.HighContrast) && Application.Current?.PlatformSettings is { } platform)
            {
                _platform = platform;
                SystemColorsChanged.Subscribe(platform, this);
            }

            if (media.Contains(ConditionKind.Starting) && element is Control control)
            {
                _appearance = new AppearanceWatcher(control, Refresh);
            }

            Active = Evaluate();
        }

        public IReadOnlySet<Condition> Active { get; private set; }

        public void RefreshRelatives()
        {
            foreach (var watcher in _watchers.Values)
            {
                watcher.RefreshRelatives();
            }
        }

        public void FollowContainers() => _containers?.Follow();

        public void Dispose()
        {
            foreach (var watcher in _watchers.Values)
            {
                watcher.Dispose();
            }

            _appearance?.Dispose();
            _containers?.Dispose();
            _element.AttachedToLogicalTree -= OnContainersChanged;
            _element.PropertyChanged -= OnPropertyChanged;
            _element.AttachedToLogicalTree -= OnAttachedToLogicalTree;
            _element.DetachedFromLogicalTree -= OnDetachedFromLogicalTree;
            ForgetTheme();
            ForgetViewport();

            if (_platform is not null)
            {
                SystemColorsChanged.Unsubscribe(_platform, this);
            }
        }

        void IWeakEventSubscriber<EventArgs>.OnEvent(object? sender, WeakEvent ev, EventArgs e) => Refresh();

        void IWeakEventSubscriber<PlatformColorValues>.OnEvent(object? sender, WeakEvent ev, PlatformColorValues e) => Refresh();

        private void OnThemeChanged(object? sender, EventArgs e) => Refresh();

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == StyledElement.ParentProperty)
            {
                WatchTheme();
                Refresh();
            }
        }

        private static Condition WithoutNot(Condition condition) =>
            condition.Kind == ConditionKind.Not ? WithoutNot(condition.Inner!) : condition;

        // As for the viewport, an element that comes into a container of a known size does not animate.
        private void OnContainersChanged(object? sender, LogicalTreeAttachmentEventArgs e)
        {
            _containers!.Reset();
            Refresh();
        }

        // This comes before the element is in the visual tree, where transitions start to run. An element that enters a
        // wide window must not animate there from its narrow look.
        private void OnAttachedToLogicalTree(object? sender, LogicalTreeAttachmentEventArgs e)
        {
            WatchViewport();
            Refresh();
        }

        // The window can outlive the element, which keeps the look it had there.
        private void OnDetachedFromLogicalTree(object? sender, LogicalTreeAttachmentEventArgs e) => ForgetViewport();

        // A popup is a top level of its own that is as large as its content; the window it belongs to is the viewport.
        private void WatchViewport()
        {
            ForgetViewport();
            var ancestor = _element;

            while (ancestor is not null and (not TopLevel or PopupRoot))
            {
                ancestor = ancestor is PopupRoot popup ? popup.ParentTopLevel : ancestor.Parent;
            }

            if (ancestor is TopLevel topLevel)
            {
                _viewport = ViewportWatcher.Of(topLevel);
                _viewportSize = _viewport.Size;
                _viewport.Changed += OnViewportChanged;
            }
        }

        private void ForgetViewport()
        {
            _viewport?.Changed -= OnViewportChanged;
            _viewport = null;
        }

        private void OnViewportChanged()
        {
            // The change of another element can have taken this one out of the window.
            if (_viewport is not null)
            {
                _viewportSize = _viewport.Size;
                Refresh();
            }
        }

        private void WatchTheme()
        {
            ForgetTheme();
            _themeSource = _setsTheme ? _element.Parent : _element;

            if (_themeSource is not null)
            {
                _themeSource.ActualThemeVariantChanged += OnThemeChanged;
            }
            else if (_element is TopLevel && Application.Current is { } current)
            {
                _application = current;
                ApplicationThemeChanged.Subscribe(current, this);
            }
        }

        private void ForgetTheme()
        {
            _themeSource?.ActualThemeVariantChanged -= OnThemeChanged;
            _themeSource = null;

            if (_application is not null)
            {
                ApplicationThemeChanged.Unsubscribe(_application, this);
                _application = null;
            }
        }

        // A custom theme variant is dark when it falls back to Dark. An element outside a window has no theme yet.
        private bool IsDark()
        {
            var theme = _themeSource?.ActualThemeVariant ?? _application?.ActualThemeVariant;

            while (theme is not null && theme != ThemeVariant.Dark)
            {
                theme = theme.InheritVariant;
            }

            return theme is not null;
        }

        private bool IsHighContrast() => _platform?.GetColorValues().ContrastPreference == ColorContrastPreference.High;

        private void Refresh() => Refresh(isReset: false);

        private void Refresh(bool isReset)
        {
            var active = Evaluate();

            if (!active.SetEquals(Active))
            {
                // Going back to the look before the first appearance is not a change to show.
                isReset |= active.Any(static condition => condition.Kind == ConditionKind.Starting) &&
                    !Active.Any(static condition => condition.Kind == ConditionKind.Starting);
                Active = active;
                _changed(isReset);
            }
        }

        private HashSet<Condition> Evaluate() => _needed.Where(Holds).ToHashSet();

        private bool Holds(Condition condition) => condition switch
        {
            { Kind: ConditionKind.Children or ConditionKind.Descendants } => true,
            { IsMedia: false } => _watchers[condition.Source ?? _element].Holds(condition),

            // Without a window or container there is no size that could be too small.
            { Kind: ConditionKind.Not } => IsKnown(WithoutNot(condition)) && !Holds(condition.Inner!),
            { Kind: ConditionKind.ContainerMaxWidth } => _containers!.WidthOf(condition.Marker) < condition.Width,
            { Kind: ConditionKind.ContainerMinWidth } => _containers!.WidthOf(condition.Marker) >= condition.Width,
            { Kind: ConditionKind.MaxWidth } => _viewportSize?.Width < condition.Width,
            { Kind: ConditionKind.MinWidth } => _viewportSize?.Width >= condition.Width,
            { Kind: ConditionKind.Portrait } => _viewportSize is { } size && size.Height >= size.Width,
            { Kind: ConditionKind.Landscape } => _viewportSize is { } size && size.Width > size.Height,
            { Kind: ConditionKind.HighContrast } => IsHighContrast(),
            { Kind: ConditionKind.Starting } => _appearance?.IsStarting == true,
            _ => IsDark(),
        };

        private bool IsKnown(Condition condition) => condition.Kind switch
        {
            ConditionKind.MaxWidth or ConditionKind.MinWidth or ConditionKind.Portrait or ConditionKind.Landscape => _viewportSize is not null,
            ConditionKind.ContainerMaxWidth or ConditionKind.ContainerMinWidth => _containers!.WidthOf(condition.Marker) is not null,
            _ => true,
        };
    }

    /// <summary>
    /// Tells every element with a breakpoint in a window about its new size, as one change.
    /// </summary>
    private sealed class ViewportWatcher
    {
        private static readonly ConditionalWeakTable<TopLevel, ViewportWatcher> Watchers = [];

        private readonly TopLevel _topLevel;

        private ViewportWatcher(TopLevel topLevel)
        {
            _topLevel = topLevel;
            topLevel.PropertyChanged += OnPropertyChanged;
        }

        public event Action? Changed;

        public Size Size => _topLevel.ClientSize;

        public static ViewportWatcher Of(TopLevel topLevel) => Watchers.GetValue(topLevel, static topLevel => new ViewportWatcher(topLevel));

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == TopLevel.ClientSizeProperty)
            {
                GridPlacer.PlaceAfter(() => Changed?.Invoke());
            }
        }
    }

    /// <summary>
    /// Tells whether an element is about to appear: it is not in a window yet, or it is hidden.
    /// </summary>
    private sealed class AppearanceWatcher : IDisposable
    {
        private readonly Control _control;
        private readonly Action _changed;
        private bool _isDisposed;

        public AppearanceWatcher(Control control, Action changed)
        {
            _control = control;
            _changed = changed;
            IsStarting = !IsShown;
            control.Loaded += OnLoaded;
            control.Unloaded += OnUnloaded;
            control.PropertyChanged += OnPropertyChanged;
        }

        public bool IsStarting { get; private set; }

        private bool IsShown => _control is { IsLoaded: true, IsVisible: true };

        public void Dispose()
        {
            _isDisposed = true;
            _control.Loaded -= OnLoaded;
            _control.Unloaded -= OnUnloaded;
            _control.PropertyChanged -= OnPropertyChanged;
        }

        private void OnLoaded(object? sender, RoutedEventArgs e) => Update();

        private void OnUnloaded(object? sender, RoutedEventArgs e) => Update();

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.IsVisibleProperty)
            {
                if (_control.IsVisible)
                {
                    // The element has to be on screen with its starting look first.
                    Dispatcher.UIThread.Post(Update, DispatcherPriority.Loaded);
                }
                else
                {
                    Update();
                }
            }
        }

        private void Update()
        {
            if (!_isDisposed && IsStarting == IsShown)
            {
                IsStarting = !IsShown;
                _changed();
            }
        }
    }
}
