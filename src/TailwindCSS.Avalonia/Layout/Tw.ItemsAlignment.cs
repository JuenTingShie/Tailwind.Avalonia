using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    private static readonly AttachedProperty<ItemsAlignmentRunner?> ItemsAlignmentRunnerProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, ItemsAlignmentRunner?>("ItemsAlignmentRunner");

    /// <summary>
    /// The alignment that the panel around an element gives it. The element's own classes are laid over it.
    /// </summary>
    private static readonly AttachedProperty<AlignmentFromPanel?> AlignmentFromPanelProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, AlignmentFromPanel?>("AlignmentFromPanel");

    /// <summary>
    /// Where children go in the space they get. Null leaves them as they are.
    /// </summary>
    private enum ItemPosition
    {
        Start,
        Center,
        End,
        Stretch,
    }

    /// <summary>
    /// What items-* (align) and justify-items-* (justify) ask for on a panel other than FlexPanel.
    /// </summary>
    private sealed record ItemsAlignment(ItemPosition? Align = null, ItemPosition? Justify = null)
    {
        /// <summary>
        /// In a Grid the two are the vertical and horizontal alignment. The other panels are the counterpart of a flex
        /// container, where align goes across the direction of the panel and justify has no effect.
        /// </summary>
        public AlignmentFromPanel For(Panel panel)
        {
            var isAcross = panel is StackPanel { Orientation: Orientation.Vertical } or WrapPanel { Orientation: Orientation.Vertical };
            var (horizontal, vertical) = panel is Grid ? (Justify, Align) : isAcross ? (Align, null) : (null, Align);

            return new AlignmentFromPanel(
                horizontal switch
                {
                    ItemPosition.Start => HorizontalAlignment.Left,
                    ItemPosition.Center => HorizontalAlignment.Center,
                    ItemPosition.End => HorizontalAlignment.Right,
                    ItemPosition.Stretch => HorizontalAlignment.Stretch,
                    _ => null,
                },
                vertical switch
                {
                    ItemPosition.Start => VerticalAlignment.Top,
                    ItemPosition.Center => VerticalAlignment.Center,
                    ItemPosition.End => VerticalAlignment.Bottom,
                    ItemPosition.Stretch => VerticalAlignment.Stretch,
                    _ => null,
                });
        }
    }

    private sealed record AlignmentFromPanel(HorizontalAlignment? Horizontal, VerticalAlignment? Vertical);

    private static bool TryApplyItemsAlignmentToken(string token, AvaloniaObject element, ref ItemsAlignment? alignment)
    {
        if (element is not (Grid or StackPanel or WrapPanel))
        {
            return false;
        }

        var isPlace = TryStripPrefix(token, "place-items-", out var name);
        var isJustify = !isPlace && TryStripPrefix(token, "justify-items-", out name);

        if (!isPlace && !isJustify && !TryStripPrefix(token, "items-", out name))
        {
            return false;
        }

        ItemPosition? position = name switch
        {
            "start" => ItemPosition.Start,
            "center" => ItemPosition.Center,
            "end" => ItemPosition.End,
            "stretch" => ItemPosition.Stretch,
            _ => null,
        };

        if ((position is null && !(isJustify && name == "normal")) || (isJustify && element is not Grid))
        {
            return false;
        }

        alignment ??= new ItemsAlignment();
        alignment = new ItemsAlignment(isJustify ? alignment.Align : position, isPlace || isJustify ? position : alignment.Justify);
        return true;
    }

    private static void SyncItemsAlignment(AvaloniaObject element, ItemsAlignment? alignment)
    {
        var runner = element.GetValue(ItemsAlignmentRunnerProperty);

        if (runner?.Alignment == alignment || element is not Panel panel)
        {
            return;
        }

        if (alignment is null)
        {
            runner?.Dispose();
            element.SetValue(ItemsAlignmentRunnerProperty, null);
        }
        else if (runner is null)
        {
            element.SetValue(ItemsAlignmentRunnerProperty, new ItemsAlignmentRunner(panel, alignment));
        }
        else
        {
            runner.Alignment = alignment;
        }
    }

    /// <summary>
    /// Keeps the children of one panel aligned.
    /// </summary>
    private sealed class ItemsAlignmentRunner : IDisposable
    {
        private readonly Panel _panel;
        private readonly Dictionary<Control, AlignedChild> _aligned = [];
        private ItemsAlignment _alignment;

        public ItemsAlignmentRunner(Panel panel, ItemsAlignment alignment)
        {
            _panel = panel;
            _alignment = alignment;
            panel.Children.CollectionChanged += OnChildrenChanged;
            panel.PropertyChanged += OnPropertyChanged;
            Update();
        }

        public ItemsAlignment Alignment
        {
            get => _alignment;
            set
            {
                _alignment = value;
                Update();
            }
        }

        public void Dispose()
        {
            _panel.Children.CollectionChanged -= OnChildrenChanged;
            _panel.PropertyChanged -= OnPropertyChanged;

            foreach (var child in _aligned.Values)
            {
                child.Apply(null);
            }

            _aligned.Clear();
        }

        private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e) => Update();

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == StackPanel.OrientationProperty || e.Property == WrapPanel.OrientationProperty)
            {
                Update();
            }
        }

        private void Update()
        {
            foreach (var removed in _aligned.Keys.Except(_panel.Children).ToArray())
            {
                _aligned.Remove(removed, out var child);
                child!.Apply(null);
            }

            var alignment = _alignment.For(_panel);

            foreach (var child in _panel.Children)
            {
                if (!_aligned.TryGetValue(child, out var aligned))
                {
                    aligned = new AlignedChild(child);
                    _aligned.Add(child, aligned);
                }

                aligned.Apply(alignment);
            }
        }
    }

    /// <summary>
    /// The alignment on one child. It has <see cref="BindingPriority.Style"/>, which is stronger than the theme but leaves
    /// what the child sets itself alone, such as self-end or an alignment in AXAML.
    /// </summary>
    private sealed class AlignedChild(Control child)
    {
        private AlignmentFromPanel? _alignment;
        private IDisposable? _horizontal;
        private IDisposable? _vertical;

        public void Apply(AlignmentFromPanel? alignment)
        {
            if (_alignment == alignment)
            {
                return;
            }

            _alignment = alignment;
            var (oldHorizontal, oldVertical) = (_horizontal, _vertical);
            _horizontal = alignment?.Horizontal is { } horizontal
                ? child.SetValue(Layoutable.HorizontalAlignmentProperty, horizontal, BindingPriority.Style)
                : null;
            _vertical = alignment?.Vertical is { } vertical
                ? child.SetValue(Layoutable.VerticalAlignmentProperty, vertical, BindingPriority.Style)
                : null;
            oldHorizontal?.Dispose();
            oldVertical?.Dispose();

            child.SetValue(AlignmentFromPanelProperty, alignment);
            child.GetValue(ElementStateProperty)?.Update(UpdateReason.SurroundingsChanged);
        }
    }
}
