using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Added to the place of a moved element, too little to see. The slot of a panel never has it, so a slot that happens
    /// to be where the element was moved to is still recognized as a new one.
    /// </summary>
    private const double StickyMark = 1e-6;

    private static readonly AttachedProperty<StickyPlacer?> StickyPlacerProperty =
        AvaloniaProperty.RegisterAttached<Tw, Layoutable, StickyPlacer?>("StickyPlacer");

    private static void SyncSticky(AvaloniaObject element, bool isSticky)
    {
        if (element is not Layoutable layoutable)
        {
            return;
        }

        var placer = layoutable.GetValue(StickyPlacerProperty);

        if (!isSticky)
        {
            placer?.Dispose();
            layoutable.ClearValue(StickyPlacerProperty);
            return;
        }

        if (placer is null)
        {
            placer = new StickyPlacer(layoutable);
            layoutable.SetValue(StickyPlacerProperty, placer);
        }

        placer.Place();
    }

    /// <summary>
    /// The part of the nearest ScrollViewer that shows its content, in its own coordinates. As in CSS, its padding is not
    /// a part of it.
    /// </summary>
    private static (ScrollContentPresenter Presenter, Rect Area)? ScrollPortOf(Visual element) =>
        element.FindAncestorOfType<ScrollContentPresenter>() is { } presenter ? (presenter, ContentBoxOf(presenter)) : null;

    private static Rect ContentBoxOf(Visual element) => new Rect(element.Bounds.Size).Deflate(element switch
    {
        Border border => border.BorderThickness + border.Padding,
        ContentPresenter presenter => presenter.BorderThickness + presenter.Padding,
        Decorator decorator => decorator.Padding,
        _ => default,
    });

    /// <summary>
    /// Keeps an element with the class sticky in sight while its ScrollViewer scrolls, but inside its parent. It arranges
    /// the element at another place after each layout pass, so that no property of the application is needed for it and
    /// everything that asks for the place of the element, such as the pointer, gets the one on the screen.
    /// </summary>
    private sealed class StickyPlacer : IDisposable
    {
        private readonly Layoutable _element;
        private Rect _slot;
        private Rect? _movedSlot;

        public StickyPlacer(Layoutable element)
        {
            _element = element;
            element.LayoutUpdated += OnLayoutUpdated;
        }

        public void Dispose()
        {
            _element.LayoutUpdated -= OnLayoutUpdated;

            if (IsMoved)
            {
                _element.Arrange(_slot);
            }
        }

        /// <summary>
        /// How far the element is from its own place now.
        /// </summary>
        public Vector Offset => IsMoved ? _movedSlot!.Value.Position - _slot.Position : default;

        private bool IsMoved => _movedSlot is not null && LayoutInformation.GetPreviousArrangeBounds(_element) == _movedSlot;

        private void OnLayoutUpdated(object? sender, EventArgs e) => Place();

        public void Place()
        {
            // The next layout pass comes back here.
            if (!_element.IsArrangeValid || LayoutInformation.GetPreviousArrangeBounds(_element) is not { } current)
            {
                return;
            }

            // An element inside another sticky one starts from where that one is now.
            foreach (var ancestor in _element.GetVisualAncestors())
            {
                if (ancestor.GetValue(StickyPlacerProperty) is { } outer)
                {
                    outer.Place();
                    break;
                }
            }

            var isMoved = IsMoved;
            _slot = isMoved ? _slot : current;
            var before = Offset;
            var shift = ShiftOf(_element.Bounds.Translate(-before));
            Rect? moved = shift == default ? null : _slot.Translate(shift + new Vector(StickyMark, StickyMark));

            if (moved != (isMoved ? _movedSlot : null))
            {
                _movedSlot = moved;
                _element.Arrange(moved ?? _slot);
            }
        }

        private Vector ShiftOf(Rect bounds)
        {
            if (_element.GetVisualParent() is not { } parent ||
                ScrollPortOf(_element) is not var (presenter, area) ||
                presenter.TransformToVisual(parent) is not { } toParent)
            {
                return default;
            }

            var view = area.TransformToAABB(toParent);

            // In CSS, the grid area is what surrounds the child of a grid.
            var limits = (parent is Grid ? _slot : ContentBoxOf(parent)).Deflate(_element.Margin);

            return new Vector(
                Shift(bounds.Left, bounds.Right, view.Left + Canvas.GetLeft(_element), view.Right - Canvas.GetRight(_element), limits.Left, limits.Right),
                Shift(bounds.Top, bounds.Bottom, view.Top + Canvas.GetTop(_element), view.Bottom - Canvas.GetBottom(_element), limits.Top, limits.Bottom));
        }

        // A side without an offset is NaN, which is neither smaller nor larger than anything. When both sides cannot be
        // kept, the first one wins.
        private double Shift(double start, double end, double first, double last, double lowest, double highest)
        {
            var shift = 0.0;

            if (end > last)
            {
                shift = -Math.Min(end - last, Math.Max(start - lowest, 0));
            }

            if (start + shift < first)
            {
                shift += Math.Min(first - start - shift, Math.Max(highest - end - shift, 0));
            }

            return _element.UseLayoutRounding ? LayoutHelper.RoundLayoutValue(shift, LayoutHelper.GetLayoutScale(_element)) : shift;
        }
    }
}
