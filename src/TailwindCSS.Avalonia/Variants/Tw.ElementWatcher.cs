using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Watches what conditions ask of one element: its pseudo-classes and other states, its position among its siblings,
    /// and the elements around, before and inside it.
    /// </summary>
    private sealed class ElementWatcher : IDisposable
    {
        private readonly StyledElement _element;
        private readonly Action _changed;
        private readonly bool _watchesPosition;
        private readonly bool _watchesTypes;
        private readonly bool _watchesContent;
        private readonly bool _watchesEmpty;
        private readonly bool _watchesEverythingInside;
        private readonly HashSet<string> _properties;

        /// <summary>
        /// What to look for on other elements, by which ones.
        /// </summary>
        private readonly ILookup<(ConditionKind Kind, string Marker), Condition> _relations;
        private readonly Dictionary<Relative, ElementWatcher> _relatives = [];
        private readonly HashSet<IAvaloniaReadOnlyList<ILogical>> _contents = [];
        private IChildIndexProvider? _siblings;
        private int _childIndex = -1;
        private bool _isDisposed;

        /// <param name="element">
        /// The element to watch.
        /// </param>
        /// <param name="conditions">
        /// What matters about it.
        /// </param>
        /// <param name="changed">
        /// Called when one of the conditions may have changed.
        /// </param>
        public ElementWatcher(StyledElement element, IEnumerable<Condition> conditions, Action changed)
        {
            _element = element;
            _changed = changed;
            var simple = conditions.SelectMany(Simplify).Distinct().ToArray();
            _relations = simple
                .Where(static condition => condition.Inner is not null)
                .ToLookup(static condition => (condition.Kind, condition.Marker), static condition => condition.Inner!);
            _watchesTypes = Array.Exists(simple, static condition =>
                condition.Kind is ConditionKind.NthOfType or ConditionKind.NthLastOfType ||
                condition.State is ElementCondition.FirstOfType or ElementCondition.LastOfType or ElementCondition.OnlyOfType);
            _watchesPosition = _watchesTypes || Array.Exists(simple, static condition =>
                condition.Kind is ConditionKind.Peer or ConditionKind.Nth or ConditionKind.NthLast ||
                (condition is { Kind: ConditionKind.Element, State: <= ElementCondition.Even }));
            _watchesEmpty = Array.Exists(simple, static condition => condition.State == ElementCondition.Empty);
            _watchesContent = _watchesEmpty || Array.Exists(simple, static condition => condition.Kind == ConditionKind.Has);
            _watchesEverythingInside = _relations.Any(static relation => relation.Key is (ConditionKind.Has, not ">"));
            _properties = simple.SelectMany(PropertiesOf).ToHashSet(StringComparer.Ordinal);
            element.Classes.CollectionChanged += OnClassesChanged;

            if (_watchesPosition || _properties.Count > 0 || _relations.Count > 0)
            {
                element.PropertyChanged += OnPropertyChanged;
            }

            if (_relations.Count > 0)
            {
                element.AttachedToLogicalTree += OnLogicalTreeChanged;
                element.DetachedFromLogicalTree += OnLogicalTreeChanged;
            }

            WatchSiblings();
            WatchContent();
            FindRelatives();
        }

        /// <summary>
        /// An element that a condition looks at because of its relation to this one.
        /// </summary>
        private readonly record struct Relative(ConditionKind Kind, string Marker, StyledElement Element);

        public bool Holds(Condition condition) => condition.Kind switch
        {
            ConditionKind.Not => !Holds(condition.Inner!),
            ConditionKind.Selector => Array.TrueForAll(condition.Parts, Holds),
            ConditionKind.Element => HasState(condition.State),
            ConditionKind.Aria => HasAriaState(condition.Value),
            ConditionKind.Data => HasData(condition.Marker),
            ConditionKind.StyleClass => _element.Classes.Contains(condition.Value),
            ConditionKind.Type => _element.StyleKey.Name == condition.Value,
            ConditionKind.Name => _element.Name == condition.Value,
            ConditionKind.LeftToRight => _element.GetValue(Visual.FlowDirectionProperty) == FlowDirection.LeftToRight,
            ConditionKind.RightToLeft => _element.GetValue(Visual.FlowDirectionProperty) == FlowDirection.RightToLeft,
            ConditionKind.Nth => _childIndex >= 0 && IsAt(condition, _childIndex + 1),
            ConditionKind.NthLast => PositionFromEnd is { } position && IsAt(condition, position),
            ConditionKind.NthOfType => FindPlaceInType() is { } place && IsAt(condition, place.Index + 1),
            ConditionKind.NthLastOfType => FindPlaceInType() is { } place && IsAt(condition, place.Count - place.Index),
            _ => _relatives.Any(relative =>
                relative.Key.Kind == condition.Kind && relative.Key.Marker == condition.Marker && relative.Value.Holds(condition.Inner!)),
        };

        /// <summary>
        /// Looks for the related elements again, after one was moved or became a group or peer.
        /// </summary>
        public void RefreshRelatives()
        {
            if (!_isDisposed)
            {
                FindRelatives();
                _changed();
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            _element.Classes.CollectionChanged -= OnClassesChanged;
            _element.PropertyChanged -= OnPropertyChanged;
            _element.AttachedToLogicalTree -= OnLogicalTreeChanged;
            _element.DetachedFromLogicalTree -= OnLogicalTreeChanged;
            _siblings?.ChildIndexChanged -= OnChildIndexChanged;
            ForgetContent();

            foreach (var watcher in _relatives.Values)
            {
                watcher.Dispose();
            }

            _relatives.Clear();
        }

        // A selector asks for each of its parts, and the opposite of a condition changes together with it.
        private static IEnumerable<Condition> Simplify(Condition condition) => condition.Kind switch
        {
            ConditionKind.Not => Simplify(condition.Inner!),
            ConditionKind.Selector => condition.Parts.SelectMany(Simplify),
            _ => [condition],
        };

        /// <summary>
        /// The properties a condition reads. Pseudo-classes are not listed here.
        /// </summary>
        private static string[] PropertiesOf(Condition condition) => condition switch
        {
            { Kind: ConditionKind.LeftToRight or ConditionKind.RightToLeft } => [nameof(Visual.FlowDirection)],
            { Kind: ConditionKind.Aria, Value: "hidden" } => ["AccessibilityView"],
            { Kind: ConditionKind.Aria, Value: "readonly" } => [nameof(TextBox.IsReadOnly)],
            { Kind: ConditionKind.Aria, Value: "required" } => ["IsRequiredForForm"],
            { Kind: not ConditionKind.Element } => [],
            { State: ElementCondition.Default } => [nameof(Button.IsDefault)],
            { State: ElementCondition.PlaceholderShown } =>
                [nameof(TextBox.PlaceholderText), nameof(TextBox.Text), nameof(ComboBox.SelectedIndex)],
            { State: ElementCondition.Optional or ElementCondition.Required } => ["IsRequiredForForm"],
            { State: ElementCondition.Valid or ElementCondition.Invalid } => ["HasErrors"],
            { State: ElementCondition.InRange or ElementCondition.OutOfRange } =>
                [nameof(NumericUpDown.Value), nameof(NumericUpDown.Minimum), nameof(NumericUpDown.Maximum)],
            { State: ElementCondition.ReadOnly } => [nameof(TextBox.IsReadOnly), nameof(ComboBox.IsEditable)],
            { State: ElementCondition.Empty } =>
                [nameof(ContentControl.Content), nameof(TextBlock.Text), nameof(ItemsControl.ItemCount)],
            _ => [],
        };

        private bool HasState(ElementCondition state) => state switch
        {
            // CSS counts children from 1, so the first child is odd.
            ElementCondition.First => _childIndex == 0,
            ElementCondition.Last => PositionFromEnd == 1,
            ElementCondition.Only => _childIndex == 0 && PositionFromEnd == 1,
            ElementCondition.Odd => _childIndex >= 0 && _childIndex % 2 == 0,
            ElementCondition.Even => _childIndex >= 0 && _childIndex % 2 == 1,
            ElementCondition.FirstOfType => FindPlaceInType() is { Index: 0 },
            ElementCondition.LastOfType => FindPlaceInType() is { } place && place.Index == place.Count - 1,
            ElementCondition.OnlyOfType => FindPlaceInType() is { Count: 1 },
            ElementCondition.Visited => Has(":visited"),
            ElementCondition.Open => Has(":open") || Has(":expanded") || Has(":dropdownopen") || Has(":flyout-open"),
            ElementCondition.Default => _element is Button { IsDefault: true },
            ElementCondition.Checked => Has(":checked"),
            ElementCondition.Indeterminate => Has(":indeterminate"),
            ElementCondition.PlaceholderShown => ShowsPlaceholder(),
            ElementCondition.Optional => IsField && !AutomationProperties.GetIsRequiredForForm(_element),
            ElementCondition.Required => AutomationProperties.GetIsRequiredForForm(_element),
            ElementCondition.Valid => IsField && !_element.GetValue(DataValidationErrors.HasErrorsProperty),
            ElementCondition.Invalid => _element.GetValue(DataValidationErrors.HasErrorsProperty),
            ElementCondition.InRange => HasRange(out var isInside) && isInside,
            ElementCondition.OutOfRange => HasRange(out var isInside) && !isInside,
            ElementCondition.ReadOnly => !IsEditable || Has(":disabled"),
            ElementCondition.Empty => IsEmpty(),
            ElementCondition.FocusWithin => Has(":focus-within"),
            ElementCondition.Hover => Has(":pointerover"),
            ElementCondition.Focus => Has(":focus"),
            ElementCondition.FocusVisible => Has(":focus-visible"),
            ElementCondition.Active => Has(":pressed"),

            // Avalonia only has a pseudo-class for the opposite.
            ElementCondition.Enabled => _element is InputElement && !Has(":disabled"),
            ElementCondition.Disabled => Has(":disabled"),
            _ => false,
        };

        private bool HasAriaState(string name) => name switch
        {
            "checked" => Has(":checked"),
            "disabled" => Has(":disabled"),
            "expanded" => HasState(ElementCondition.Open),
            "hidden" => AutomationProperties.GetAccessibilityView(_element) == AccessibilityView.Raw,
            "pressed" => _element is ToggleButton and not (CheckBox or RadioButton or ToggleSwitch) && Has(":checked"),
            "readonly" => _element is TextBox { IsReadOnly: true } or NumericUpDown { IsReadOnly: true },
            "required" => AutomationProperties.GetIsRequiredForForm(_element),
            "selected" => Has(":selected"),
            _ => false,
        };

        // data-size also matches data-size=large, as [data-size] does in CSS.
        private bool HasData(string marker) =>
            Has(marker) ||
            (!marker.Contains('=') && _element.Classes.Any(name => name.StartsWith(marker + "=", StringComparison.Ordinal)));

        private bool Has(string className) => _element.Classes.Contains(className);

        /// <summary>
        /// Whether this is a control to fill in, which HTML calls a form field.
        /// </summary>
        private bool IsField => _element is TextBox or AutoCompleteBox or NumericUpDown or ComboBox or ListBox or ToggleButton
            or Slider or CalendarDatePicker or DatePicker or TimePicker;

        private bool IsEditable => _element is TextBox { IsReadOnly: false } or NumericUpDown { IsReadOnly: false }
            or AutoCompleteBox or CalendarDatePicker or ComboBox { IsEditable: true };

        private bool ShowsPlaceholder()
        {
            var (placeholder, text) = _element switch
            {
                TextBox box => (box.PlaceholderText, box.Text),
                AutoCompleteBox box => (box.PlaceholderText, box.Text),
                NumericUpDown box => (box.PlaceholderText, box.Text),
                CalendarDatePicker picker => (picker.PlaceholderText, picker.Text),
                ComboBox { IsEditable: true } box => (box.PlaceholderText, box.Text),
                ComboBox { SelectedIndex: < 0 } box => (box.PlaceholderText, null),
                _ => (null, null),
            };

            return !string.IsNullOrEmpty(placeholder) && string.IsNullOrEmpty(text);
        }

        // As in CSS, a field without limits is neither in nor out of range, and an empty one is in range.
        private bool HasRange(out bool isInside)
        {
            isInside = false;

            if (_element is not NumericUpDown box || (box.Minimum == decimal.MinValue && box.Maximum == decimal.MaxValue))
            {
                return false;
            }

            isInside = box.Value is not { } value || (value >= box.Minimum && value <= box.Maximum);
            return true;
        }

        private bool IsEmpty() => ((ILogical)_element).LogicalChildren.Count == 0 && _element switch
        {
            ContentControl control => control.Content is null or "",
            ItemsControl items => items.ItemCount == 0,
            TextBlock text => string.IsNullOrEmpty(text.Text),
            TextBox box => string.IsNullOrEmpty(box.Text),
            _ => true,
        };

        /// <summary>
        /// The position counted from the last sibling, which is 1.
        /// </summary>
        private int? PositionFromEnd =>
            _childIndex >= 0 && _siblings!.TryGetTotalCount(out var count) ? count - _childIndex : null;

        /// <summary>
        /// The position among the siblings of the same type.
        /// </summary>
        private (int Index, int Count)? FindPlaceInType()
        {
            // An element that is being removed has no parent anymore while its index is still the old one.
            if (_childIndex < 0 || _element.Parent is not { } parent)
            {
                return null;
            }

            // A list that is not completely on screen has no containers for the rest. Those are taken to be like this one.
            var siblings = parent is ItemsControl list
                ? Enumerable.Range(0, list.ItemCount).Select(StyledElement? (index) => list.ContainerFromIndex(index))
                : ((ILogical)parent).LogicalChildren.Select(static child => child as StyledElement);
            var types = siblings.Select(sibling => sibling is null || sibling.StyleKey == _element.StyleKey).ToArray();
            return (types.Take(_childIndex).Count(static isSame => isSame), types.Count(static isSame => isSame));
        }

        private void OnClassesChanged(object? sender, NotifyCollectionChangedEventArgs e) => _changed();

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == StyledElement.ParentProperty)
            {
                WatchSiblings();
                RefreshRelatives();
            }
            else if (_properties.Contains(e.Property.Name))
            {
                _changed();
            }
        }

        // This comes before the element is in the visual tree, where transitions start to run.
        private void OnLogicalTreeChanged(object? sender, LogicalTreeAttachmentEventArgs e) => RefreshRelatives();

        private void WatchSiblings()
        {
            if (!_watchesPosition)
            {
                return;
            }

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
                    // The other siblings can still matter.
                    if (_watchesTypes || _relations.Any(static relation => relation.Key.Kind == ConditionKind.Peer))
                    {
                        break;
                    }

                    return;

                // A virtualizing list raises this while it prepares the item, before it can look the item up.
                case ChildIndexChangedAction.ChildIndexChanged when e.Index >= 0:
                    _childIndex = e.Index;
                    break;

                default:
                    _childIndex = _siblings!.GetChildIndex(_element);
                    break;
            }

            RefreshRelatives();
        }

        /// <summary>
        /// Follows what is added and removed inside the element: everything for has-*, and its own children for empty.
        /// </summary>
        private void WatchContent()
        {
            if (!_watchesContent)
            {
                return;
            }

            ForgetContent();
            WatchContentOf(_element);

            if (_watchesEverythingInside)
            {
                foreach (var inside in ((ILogical)_element).GetLogicalDescendants())
                {
                    WatchContentOf(inside);
                }
            }
        }

        private void WatchContentOf(ILogical element)
        {
            if (_contents.Add(element.LogicalChildren))
            {
                element.LogicalChildren.CollectionChanged += OnContentChanged;
            }
        }

        private void ForgetContent()
        {
            foreach (var content in _contents)
            {
                content.CollectionChanged -= OnContentChanged;
            }

            _contents.Clear();
        }

        private void OnContentChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_isDisposed)
            {
                return;
            }

            var added = e.NewItems?.Cast<ILogical>().ToArray() ?? [];
            var removed = (e.OldItems?.Cast<ILogical>() ?? []).Except(added).ToArray();

            // An element that still has a parent is also listed somewhere else, maybe in here.
            if (e.Action == NotifyCollectionChangedAction.Reset || Array.Exists(removed, static other => other.LogicalParent is not null))
            {
                WatchContent();
                RefreshRelatives();
                return;
            }

            // Only what came or went, because a panel can have thousands of children.
            var isChild = sender == ((ILogical)_element).LogicalChildren;

            foreach (var other in removed)
            {
                RemoveContent(other, isChild);
            }

            var matters = removed.Length > 0 || _watchesEmpty;

            foreach (var other in added)
            {
                matters |= AddContent(other, isChild);
            }

            if (matters)
            {
                _changed();
            }
        }

        private void RemoveContent(ILogical removed, bool isChild)
        {
            if (isChild)
            {
                Forget(ConditionKind.Has, ">", removed);
            }

            if (!_watchesEverythingInside)
            {
                return;
            }

            foreach (var inside in removed.GetSelfAndLogicalDescendants())
            {
                if (_contents.Remove(inside.LogicalChildren))
                {
                    inside.LogicalChildren.CollectionChanged -= OnContentChanged;
                }

                Forget(ConditionKind.Has, string.Empty, inside);
            }
        }

        /// <summary>
        /// Returns whether a condition holds for something that was added. If not, has-* stays as it was.
        /// </summary>
        private bool AddContent(ILogical added, bool isChild)
        {
            var holds = isChild && FollowInside(">", added);

            if (_watchesEverythingInside)
            {
                foreach (var inside in added.GetSelfAndLogicalDescendants())
                {
                    WatchContentOf(inside);
                    holds |= FollowInside(string.Empty, inside);
                }
            }

            return holds;
        }

        private bool FollowInside(string marker, ILogical other) =>
            Follow(ConditionKind.Has, marker, other) is { } watcher && _relations[(ConditionKind.Has, marker)].Any(watcher.Holds);

        private void FindRelatives()
        {
            if (_relations.Count == 0)
            {
                return;
            }

            var found = _relations
                .SelectMany(relation => ElementsFor(relation.Key.Kind, relation.Key.Marker)
                    .Select(other => new Relative(relation.Key.Kind, relation.Key.Marker, other)))
                .ToHashSet();

            // The ones that stay keep their watcher. In a large tree most do.
            foreach (var other in _relatives.Keys.Where(other => !found.Contains(other)).ToArray())
            {
                Forget(other.Kind, other.Marker, other.Element);
            }

            foreach (var other in found)
            {
                Follow(other.Kind, other.Marker, other.Element);
            }
        }

        private ElementWatcher? Follow(ConditionKind kind, string marker, ILogical other)
        {
            var conditions = _relations[(kind, marker)];

            if (other is not StyledElement element || !conditions.Any())
            {
                return null;
            }

            var relative = new Relative(kind, marker, element);

            if (!_relatives.TryGetValue(relative, out var watcher))
            {
                watcher = new ElementWatcher(element, conditions, _changed);
                _relatives.Add(relative, watcher);
            }

            return watcher;
        }

        private void Forget(ConditionKind kind, string marker, ILogical other)
        {
            if (other is StyledElement element && _relatives.Remove(new Relative(kind, marker, element), out var watcher))
            {
                watcher.Dispose();
            }
        }

        private IEnumerable<StyledElement> ElementsFor(ConditionKind kind, string marker) => kind switch
        {
            ConditionKind.Group => Ancestors().Where(other => HasMarker(other, marker)),
            ConditionKind.Peer => EarlierSiblings(marker),
            ConditionKind.In => Ancestors(),
            _ when marker == ">" => ((ILogical)_element).LogicalChildren.OfType<StyledElement>(),
            _ => ((ILogical)_element).GetLogicalDescendants().OfType<StyledElement>(),
        };

        private IEnumerable<StyledElement> Ancestors()
        {
            for (var ancestor = _element.Parent; ancestor is not null; ancestor = ancestor.Parent)
            {
                yield return ancestor;
            }
        }

        // The logical children of a virtualizing list are not in the order of its items.
        // An element that is being removed has no parent anymore while its index is still the old one.
        private IEnumerable<StyledElement> EarlierSiblings(string marker) => _childIndex <= 0 || _element.Parent is not { } parent
            ? []
            : ((ILogical)parent).LogicalChildren
                .OfType<StyledElement>()
                .Where(sibling => HasMarker(sibling, marker) && sibling is ILogical logical &&
                    _siblings!.GetChildIndex(logical) is >= 0 and var index && index < _childIndex);
    }
}
