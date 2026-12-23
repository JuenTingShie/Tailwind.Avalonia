using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Utilities;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Watches what an element's variants ask for and reports when the set that holds changes.
    /// </summary>
    private sealed class ConditionTracker : IDisposable, IWeakEventSubscriber<EventArgs>
    {
        /// <summary>
        /// Weak, because the application outlives its windows.
        /// </summary>
        private static readonly WeakEvent<Application, EventArgs> ApplicationThemeChanged = WeakEvent.Register<Application>(
            static (application, handler) => application.ActualThemeVariantChanged += handler,
            static (application, handler) => application.ActualThemeVariantChanged -= handler);

        private readonly StyledElement _element;
        private readonly Action _changed;
        private readonly IReadOnlySet<Condition> _needed;
        private readonly bool _setsTheme;
        private readonly bool _watchesTheme;
        private readonly bool _watchesWidth;
        private readonly ElementWatcher? _own;
        private StyledElement? _themeSource;
        private Application? _application;
        private TopLevel? _viewport;

        /// <summary>
        /// Not a number until the element is in a window. No breakpoint applies then.
        /// </summary>
        private double _viewportWidth = double.NaN;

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
        public ConditionTracker(StyledElement element, IReadOnlySet<Condition> needed, bool setsTheme, Action changed)
        {
            _element = element;
            _needed = needed;
            _setsTheme = setsTheme;
            _changed = changed;
            _watchesTheme = needed.Any(static condition => condition.Kind == ConditionKind.Dark);
            _watchesWidth = needed.Any(static condition => condition.Kind is ConditionKind.MinWidth or ConditionKind.MaxWidth);
            var ownStates = needed
                .Where(static condition => condition.Kind == ConditionKind.Element)
                .Select(static condition => condition.State)
                .ToArray();

            if (ownStates.Length > 0)
            {
                _own = new ElementWatcher(element, ownStates, Refresh);
            }

            if (_watchesTheme)
            {
                if (setsTheme)
                {
                    element.PropertyChanged += OnPropertyChanged;
                }

                WatchTheme();
            }

            if (_watchesWidth)
            {
                element.AttachedToLogicalTree += OnAttachedToLogicalTree;
                element.DetachedFromLogicalTree += OnDetachedFromLogicalTree;
                WatchViewport();
            }

            Active = Evaluate();
        }

        public IReadOnlySet<Condition> Active { get; private set; }

        public void Dispose()
        {
            _own?.Dispose();
            _element.PropertyChanged -= OnPropertyChanged;
            _element.AttachedToLogicalTree -= OnAttachedToLogicalTree;
            _element.DetachedFromLogicalTree -= OnDetachedFromLogicalTree;
            ForgetTheme();
            ForgetViewport();
        }

        void IWeakEventSubscriber<EventArgs>.OnEvent(object? sender, WeakEvent ev, EventArgs e) => Refresh();

        private void OnThemeChanged(object? sender, EventArgs e) => Refresh();

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == StyledElement.ParentProperty)
            {
                WatchTheme();
                Refresh();
            }
        }

        // This comes before the element is in the visual tree, where transitions start to run. An element that enters a
        // wide window must not animate there from its narrow look.
        private void OnAttachedToLogicalTree(object? sender, LogicalTreeAttachmentEventArgs e)
        {
            WatchViewport();
            Refresh();
        }

        // The window can outlive the element.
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
                _viewport = topLevel;
                _viewportWidth = topLevel.ClientSize.Width;
                topLevel.PropertyChanged += OnViewportPropertyChanged;
            }
        }

        private void ForgetViewport()
        {
            _viewport?.PropertyChanged -= OnViewportPropertyChanged;
            _viewport = null;
        }

        private void OnViewportPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == TopLevel.ClientSizeProperty)
            {
                _viewportWidth = _viewport!.ClientSize.Width;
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

        private void Refresh()
        {
            var active = Evaluate();

            if (!active.SetEquals(Active))
            {
                Active = active;
                _changed();
            }
        }

        private HashSet<Condition> Evaluate() => _needed.Where(Holds).ToHashSet();

        private bool Holds(Condition condition) => condition.Kind switch
        {
            ConditionKind.MaxWidth => _viewportWidth < condition.Width,
            ConditionKind.MinWidth => _viewportWidth >= condition.Width,
            ConditionKind.Dark => IsDark(),
            _ => _own!.Holds(condition.State),
        };
    }
}
