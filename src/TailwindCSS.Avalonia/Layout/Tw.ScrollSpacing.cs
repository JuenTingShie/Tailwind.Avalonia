using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The name by which scroll-m-* and its relatives refer to <see cref="ScrollMarginProperty"/>.
    /// </summary>
    private const string ScrollMarginName = "ScrollMargin";

    /// <summary>
    /// The name by which scroll-p-* and its relatives refer to <see cref="ScrollPaddingProperty"/>.
    /// </summary>
    private const string ScrollPaddingName = "ScrollPadding";

    private static readonly AttachedProperty<ScrollSpacing?> ScrollMarginProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, ScrollSpacing?>(ScrollMarginName);

    private static readonly AttachedProperty<ScrollSpacing?> ScrollPaddingProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, ScrollSpacing?>(ScrollPaddingName);

    /// <summary>
    /// What a request asked for before the padding of the ScrollViewer it is passing through was added.
    /// </summary>
    private static readonly ConditionalWeakTable<RequestBringIntoViewEventArgs, StrongBox<Rect>> RequestsWithoutPadding = [];

    /// <summary>
    /// Space around an element that scrolls into view, or inside the ScrollViewer. <paramref name="Parts"/> are fractions of
    /// the visible area.
    /// </summary>
    private sealed record ScrollSpacing(Thickness Pixels, Thickness Parts)
    {
        public Thickness For(Size viewport) => new(
            Pixels.Left + (Parts.Left * viewport.Width),
            Pixels.Top + (Parts.Top * viewport.Height),
            Pixels.Right + (Parts.Right * viewport.Width),
            Pixels.Bottom + (Parts.Bottom * viewport.Height));
    }

    /// <summary>
    /// Parses scroll-mt-4 or -scroll-mt-4 as the margin, and scroll-pt-4 as the padding, that they have in their name.
    /// </summary>
    private static bool TryParseScrollSpacingUtility(string token, out SpacingUtility utility)
    {
        utility = default;
        var isNegative = token.StartsWith('-');

        return TryStripPrefix(isNegative ? token[1..] : token, "scroll-", out var spacing) &&
            !spacing.StartsWith('-') &&
            TryParseSpacingUtility(isNegative ? "-" + spacing : spacing, out utility) &&
            !utility.IsAuto &&
            (utility.Target == SpacingTarget.Padding || utility.Part == 0);
    }

    private static ScrollSpacing AddScrollSpacing(ScrollSpacing? current, SpacingUtility utility, AvaloniaObject element) => new(
        ApplyEdge(current?.Pixels ?? default, utility.Edge, utility.Pixels, element),
        ApplyEdge(current?.Parts ?? default, utility.Edge, utility.Part, element));

    private static void RegisterScrollSpacingHandlers() =>
        Control.RequestBringIntoViewEvent.AddClassHandler<Control>(AddScrollSpacingToRequest);

    /// <summary>
    /// Makes the area larger that an element wants to have in view. The request goes from the element up to the
    /// ScrollContentPresenter, which scrolls just far enough to show the area, and then to the ScrollViewer.
    /// </summary>
    private static void AddScrollSpacingToRequest(Control sender, RequestBringIntoViewEventArgs e)
    {
        if (sender == e.TargetObject && sender.GetValue(ScrollMarginProperty) is { } margin)
        {
            e.TargetRect = Inflate(e.TargetRect, margin.Pixels);
        }

        if (sender is ScrollContentPresenter { TemplatedParent: ScrollViewer viewer } presenter &&
            ScrollPaddingOf(viewer) is var padding && padding != default &&
            e.TargetObject?.TransformToVisual(presenter) is { HasInverse: true } toPresenter)
        {
            RequestsWithoutPadding.AddOrUpdate(e, new StrongBox<Rect>(e.TargetRect));
            e.TargetRect = Inflate(e.TargetRect.TransformToAABB(toPresenter), padding).TransformToAABB(toPresenter.Invert());
        }
        else if (sender is ScrollViewer && RequestsWithoutPadding.TryGetValue(e, out var original))
        {
            // A ScrollViewer further out has nothing to do with this padding.
            e.TargetRect = original.Value;
            RequestsWithoutPadding.Remove(e);
        }
    }

    // A list hands its padding to the ScrollViewer in its template.
    private static Thickness ScrollPaddingOf(ScrollViewer viewer)
    {
        var padding = viewer.GetValue(ScrollPaddingProperty) ?? (viewer.TemplatedParent as ItemsControl)?.GetValue(ScrollPaddingProperty);
        return padding?.For(viewer.Viewport) ?? default;
    }

    /// <summary>
    /// The scroll margin of a child in the coordinates of the panel around it.
    /// </summary>
    private static Thickness ScrollMarginOf(Control child)
    {
        var margin = child.GetValue(ScrollMarginProperty)?.Pixels ?? default;
        return child.HasMirrorTransform ? new Thickness(margin.Right, margin.Top, margin.Left, margin.Bottom) : margin;
    }

    // A negative margin can be larger than the area.
    private static Rect Inflate(Rect rect, Thickness thickness) => new(
        rect.X - thickness.Left,
        rect.Y - thickness.Top,
        Math.Max(0, rect.Width + thickness.Left + thickness.Right),
        Math.Max(0, rect.Height + thickness.Top + thickness.Bottom));
}
