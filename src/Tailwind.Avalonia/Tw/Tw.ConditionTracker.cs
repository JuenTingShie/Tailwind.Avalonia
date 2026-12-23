using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Utilities;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Watches the states that an element's variants need and reports when the set that holds changes.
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
        private readonly Conditions _needed;
        private readonly bool _setsTheme;
        private IChildIndexProvider? _siblings;
        private int _childIndex = -1;
        private StyledElement? _themeSource;
        private Application? _application;

        /// <param name="element">
        /// The element whose states to watch.
        /// </param>
        /// <param name="needed">
        /// The states that its variants ask for.
        /// </param>
        /// <param name="setsTheme">
        /// Whether the element's own classes change its theme. dark: then looks at the theme around the element, as
        /// scheme-light dark:scheme-dark needs. With its own theme, dark:scheme-light would switch itself on and off forever.
        /// </param>
        /// <param name="changed">
        /// Called when another set of states holds.
        /// </param>
        public ConditionTracker(StyledElement element, Conditions needed, bool setsTheme, Action changed)
        {
            _element = element;
            _needed = needed;
            _setsTheme = setsTheme;
            _changed = changed;
            element.Classes.CollectionChanged += OnClassesChanged;

            if ((needed & StructuralConditions) != 0 || (WatchesTheme && setsTheme))
            {
                element.PropertyChanged += OnPropertyChanged;
            }

            WatchParent();

            Active = Evaluate();
        }

        public Conditions Active { get; private set; }

        private bool WatchesTheme => (_needed & Conditions.Dark) != 0;

        public void Dispose()
        {
            _element.Classes.CollectionChanged -= OnClassesChanged;
            _element.PropertyChanged -= OnPropertyChanged;

            _siblings?.ChildIndexChanged -= OnChildIndexChanged;

            ForgetTheme();
        }

        void IWeakEventSubscriber<EventArgs>.OnEvent(object? sender, WeakEvent ev, EventArgs e) => Refresh();

        private void OnThemeChanged(object? sender, EventArgs e) => Refresh();

        private void OnClassesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Refresh();

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == StyledElement.ParentProperty)
            {
                WatchParent();
                Refresh();
            }
        }

        private void WatchParent()
        {
            if ((_needed & StructuralConditions) != 0)
            {
                WatchSiblings();
            }

            if (WatchesTheme)
            {
                WatchTheme();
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

        private void WatchSiblings()
        {
            _siblings?.ChildIndexChanged -= OnChildIndexChanged;

            _siblings = _element.Parent as IChildIndexProvider;
            _childIndex = _siblings?.GetChildIndex(_element) ?? -1;

            _siblings?.ChildIndexChanged += OnChildIndexChanged;
        }

        private void OnChildIndexChanged(object? sender, ChildIndexChangedEventArgs e)
        {
            switch (e.Action)
            {
                case ChildIndexChangedAction.ChildIndexChanged when e.Child != _element:
                    return;

                // A virtualizing list raises this while it prepares the item, before it can look the item up.
                case ChildIndexChangedAction.ChildIndexChanged when e.Index >= 0:
                    _childIndex = e.Index;
                    break;

                default:
                    _childIndex = _siblings!.GetChildIndex(_element);
                    break;
            }

            Refresh();
        }

        private void Refresh()
        {
            var active = Evaluate();

            if (active != Active)
            {
                Active = active;
                _changed();
            }
        }

        private Conditions Evaluate()
        {
            var active = Conditions.None;

            foreach (var (pseudoClass, condition) in PseudoClassConditions)
            {
                if ((_needed & condition) != 0 && _element.Classes.Contains(pseudoClass))
                {
                    active |= condition;
                }
            }

            if (_siblings is not null && _childIndex >= 0)
            {
                // CSS counts children from 1, so the first child is odd.
                active |= _childIndex % 2 == 0 ? Conditions.Odd : Conditions.Even;

                if (_childIndex == 0)
                {
                    active |= Conditions.First;
                }

                if (_siblings.TryGetTotalCount(out var count) && _childIndex == count - 1)
                {
                    active |= Conditions.Last;
                }
            }

            if (WatchesTheme && IsDark())
            {
                active |= Conditions.Dark;
            }

            return active & _needed;
        }
    }
}
