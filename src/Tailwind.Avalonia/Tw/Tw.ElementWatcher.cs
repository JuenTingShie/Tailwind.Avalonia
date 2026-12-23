using System.Collections.Specialized;
using Avalonia;
using Avalonia.Input;
using Avalonia.LogicalTree;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Watches the states of one element: its pseudo-classes and, when asked to, its position among its siblings.
    /// </summary>
    private sealed class ElementWatcher : IDisposable
    {
        private readonly StyledElement _element;
        private readonly bool _watchesPosition;
        private readonly Action _changed;
        private IChildIndexProvider? _siblings;
        private int _childIndex = -1;

        /// <param name="element">
        /// The element whose states to watch.
        /// </param>
        /// <param name="states">
        /// The states that matter.
        /// </param>
        /// <param name="changed">
        /// Called when a state may have changed.
        /// </param>
        public ElementWatcher(StyledElement element, IEnumerable<ElementCondition> states, Action changed)
        {
            _element = element;
            _changed = changed;
            _watchesPosition = states.Any(static state => PseudoClassOf(state) is null);
            element.Classes.CollectionChanged += OnClassesChanged;

            if (_watchesPosition)
            {
                element.PropertyChanged += OnPropertyChanged;
                WatchSiblings();
            }
        }

        public bool Holds(ElementCondition state) => state switch
        {
            // CSS counts children from 1, so the first child is odd.
            ElementCondition.First => _childIndex == 0,
            ElementCondition.Last => _childIndex >= 0 && _siblings!.TryGetTotalCount(out var count) && _childIndex == count - 1,
            ElementCondition.Odd => _childIndex >= 0 && _childIndex % 2 == 0,
            ElementCondition.Even => _childIndex >= 0 && _childIndex % 2 == 1,

            // Avalonia only has a pseudo-class for the opposite.
            ElementCondition.Enabled => _element is InputElement && !HasPseudoClass(state),
            _ => HasPseudoClass(state),
        };

        public void Dispose()
        {
            _element.Classes.CollectionChanged -= OnClassesChanged;
            _element.PropertyChanged -= OnPropertyChanged;
            _siblings?.ChildIndexChanged -= OnChildIndexChanged;
        }

        /// <summary>
        /// The pseudo-class to look at, or null for a state that follows from the position.
        /// </summary>
        private static string? PseudoClassOf(ElementCondition state) => state switch
        {
            ElementCondition.Checked => ":checked",
            ElementCondition.FocusWithin => ":focus-within",
            ElementCondition.Hover => ":pointerover",
            ElementCondition.Focus => ":focus",
            ElementCondition.FocusVisible => ":focus-visible",
            ElementCondition.Active => ":pressed",
            ElementCondition.Enabled or ElementCondition.Disabled => ":disabled",
            _ => null,
        };

        private bool HasPseudoClass(ElementCondition state) => _element.Classes.Contains(PseudoClassOf(state)!);

        private void OnClassesChanged(object? sender, NotifyCollectionChangedEventArgs e) => _changed();

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == StyledElement.ParentProperty)
            {
                WatchSiblings();
                _changed();
            }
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

            _changed();
        }
    }
}
