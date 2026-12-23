using System.Collections.Specialized;
using Avalonia;
using Avalonia.LogicalTree;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Watches the states that an element's variants need and reports when the set that holds changes.
    /// </summary>
    private sealed class ConditionTracker : IDisposable
    {
        private readonly StyledElement element;
        private readonly Action changed;
        private readonly Conditions needed;
        private IChildIndexProvider? siblings;
        private int childIndex = -1;

        public ConditionTracker(StyledElement element, Conditions needed, Action changed)
        {
            this.element = element;
            this.needed = needed;
            this.changed = changed;
            element.Classes.CollectionChanged += OnClassesChanged;

            if ((needed & StructuralConditions) != 0)
            {
                element.PropertyChanged += OnPropertyChanged;
                WatchSiblings();
            }

            Active = Evaluate();
        }

        public Conditions Active { get; private set; }

        public void Dispose()
        {
            element.Classes.CollectionChanged -= OnClassesChanged;
            element.PropertyChanged -= OnPropertyChanged;

            if (siblings is not null)
            {
                siblings.ChildIndexChanged -= OnChildIndexChanged;
            }
        }

        private void OnClassesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Refresh();

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == StyledElement.ParentProperty)
            {
                WatchSiblings();
                Refresh();
            }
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

            return active & needed;
        }
    }
}
