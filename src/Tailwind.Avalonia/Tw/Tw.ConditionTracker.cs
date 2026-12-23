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

        private readonly StyledElement element;
        private readonly Action changed;
        private readonly Conditions needed;
        private readonly bool setsTheme;
        private IChildIndexProvider? siblings;
        private int childIndex = -1;
        private StyledElement? themeSource;
        private Application? application;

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
            this.element = element;
            this.needed = needed;
            this.setsTheme = setsTheme;
            this.changed = changed;
            element.Classes.CollectionChanged += OnClassesChanged;

            if ((needed & StructuralConditions) != 0 || (WatchesTheme && setsTheme))
            {
                element.PropertyChanged += OnPropertyChanged;
            }

            WatchParent();

            Active = Evaluate();
        }

        public Conditions Active { get; private set; }

        private bool WatchesTheme => (needed & Conditions.Dark) != 0;

        public void Dispose()
        {
            element.Classes.CollectionChanged -= OnClassesChanged;
            element.PropertyChanged -= OnPropertyChanged;

            if (siblings is not null)
            {
                siblings.ChildIndexChanged -= OnChildIndexChanged;
            }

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
            if ((needed & StructuralConditions) != 0)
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
            themeSource = setsTheme ? element.Parent : element;

            if (themeSource is not null)
            {
                themeSource.ActualThemeVariantChanged += OnThemeChanged;
            }
            else if (element is TopLevel && Application.Current is { } current)
            {
                application = current;
                ApplicationThemeChanged.Subscribe(current, this);
            }
        }

        private void ForgetTheme()
        {
            if (themeSource is not null)
            {
                themeSource.ActualThemeVariantChanged -= OnThemeChanged;
                themeSource = null;
            }

            if (application is not null)
            {
                ApplicationThemeChanged.Unsubscribe(application, this);
                application = null;
            }
        }

        // A custom theme variant is dark when it falls back to Dark. An element outside a window has no theme yet.
        private bool IsDark()
        {
            var theme = themeSource?.ActualThemeVariant ?? application?.ActualThemeVariant;

            while (theme is not null && theme != ThemeVariant.Dark)
            {
                theme = theme.InheritVariant;
            }

            return theme is not null;
        }

        private void WatchSiblings()
        {
            if (siblings is not null)
            {
                siblings.ChildIndexChanged -= OnChildIndexChanged;
            }

            siblings = element.Parent as IChildIndexProvider;
            childIndex = siblings?.GetChildIndex(element) ?? -1;

            if (siblings is not null)
            {
                siblings.ChildIndexChanged += OnChildIndexChanged;
            }
        }

        private void OnChildIndexChanged(object? sender, ChildIndexChangedEventArgs e)
        {
            switch (e.Action)
            {
                case ChildIndexChangedAction.ChildIndexChanged when e.Child != element:
                    return;

                // A virtualizing list raises this while it prepares the item, before it can look the item up.
                case ChildIndexChangedAction.ChildIndexChanged when e.Index >= 0:
                    childIndex = e.Index;
                    break;

                default:
                    childIndex = siblings!.GetChildIndex(element);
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
                changed();
            }
        }

        private Conditions Evaluate()
        {
            var active = Conditions.None;

            foreach (var (pseudoClass, condition) in PseudoClassConditions)
            {
                if ((needed & condition) != 0 && element.Classes.Contains(pseudoClass))
                {
                    active |= condition;
                }
            }

            if (siblings is not null && childIndex >= 0)
            {
                // CSS counts children from 1, so the first child is odd.
                active |= childIndex % 2 == 0 ? Conditions.Odd : Conditions.Even;

                if (childIndex == 0)
                {
                    active |= Conditions.First;
                }

                if (siblings.TryGetTotalCount(out var count) && childIndex == count - 1)
                {
                    active |= Conditions.Last;
                }
            }

            if (WatchesTheme && IsDark())
            {
                active |= Conditions.Dark;
            }

            return active & needed;
        }
    }
}
