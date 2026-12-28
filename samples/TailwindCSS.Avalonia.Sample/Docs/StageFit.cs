using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia.Sample.Docs;

/// <summary>
/// Sits inside a horizontal ScrollViewer and measures its child at the viewport width instead of infinity,
/// so panels still wrap and stretch on wide windows, while a child that is wider than the viewport
/// (fixed-width examples on a narrow window) grows the extent and becomes scrollable.
/// </summary>
public class StageFit : Decorator
{
    private ScrollViewer? _scroller;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _scroller = this.FindAncestorOfType<ScrollViewer>();

        _scroller?.PropertyChanged += OnScrollerPropertyChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _scroller?.PropertyChanged -= OnScrollerPropertyChanged;
        _scroller = null;

        base.OnDetachedFromVisualTree(e);
    }

    private void OnScrollerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ScrollViewer.ViewportProperty || e.Property == BoundsProperty)
        {
            InvalidateMeasure();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is null)
        {
            return default;
        }

        // Without this the presenter only makes its content in the first Measure, after HasFlexibleWrap has looked for it.
        (Child as ContentPresenter)?.UpdateChild();

        var width = _scroller is { Viewport.Width: > 0 } ? _scroller.Viewport.Width : (_scroller?.Bounds.Width ?? 0);

        if (width <= 0 || double.IsInfinity(width))
        {
            width = double.IsInfinity(availableSize.Width) ? double.PositiveInfinity : availableSize.Width;
        }

        // The first pass runs before the viewport is known. A FlexPanel cannot share out an unlimited width, so it waits for the next pass.
        if (_scroller is not null && double.IsInfinity(width) && HasFlexibleWrap(Child))
        {
            return default;
        }

        // Layout clamps a child's desired size to the space it was offered, so a fixed-width example only reveals
        // its natural width when measured without a limit. Content that can wrap or shrink (WrapPanel, FlexPanel, wrapping text)
        // or scrolls on its own would report an absurdly wide natural width, so it keeps the viewport width.
        if (!double.IsInfinity(width) && !HasFlexibleWrap(Child))
        {
            Child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            var natural = Child.DesiredSize;

            if (natural.Width > width && !HasFlexibleWrap(Child))
            {
                return natural;
            }
        }

        Child.Measure(new Size(width, availableSize.Height));
        var desired = Child.DesiredSize;
        return new Size(double.IsInfinity(width) ? desired.Width : global::System.Math.Max(width, desired.Width), desired.Height);
    }

    private static bool HasFlexibleWrap(Control root)
    {
        foreach (var visual in root.GetVisualDescendants())
        {
            var scrolls = visual is ScrollViewer { HorizontalScrollBarVisibility: not ScrollBarVisibility.Disabled, Width: double.NaN };
            var wraps = scrolls || visual is WrapPanel or FlexPanel || visual is TextBlock { TextWrapping: TextWrapping.Wrap or TextWrapping.WrapWithOverflow };

            if (!wraps)
            {
                continue;
            }

            var fixedWidth = false;

            for (var current = scrolls ? visual.GetVisualParent() : visual;
                current is not null && !ReferenceEquals(current, root.GetVisualParent());
                current = current.GetVisualParent())
            {
                if (current is Layoutable { Width: > 0 } || current is ScrollViewer)
                {
                    fixedWidth = true;
                    break;
                }
            }

            if (!fixedWidth)
            {
                return true;
            }
        }

        return false;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Child?.Arrange(new Rect(finalSize));
        return finalSize;
    }
}
