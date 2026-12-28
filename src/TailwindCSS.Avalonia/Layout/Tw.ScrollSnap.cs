using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    // Avalonia's own snap points only react to touch/pan gestures, so a mouse wheel or scrollbar drag never snaps.
    // While a ScrollViewer has snap-x / snap-y enabled, this helper settles the offset on the nearest child boundary
    // shortly after scrolling stops, which gives the CSS scroll-snap feel for every input device.
    private static readonly ConditionalWeakTable<ScrollViewer, ScrollSnapHelper> ScrollSnapHelpers = [];

    /// <summary>
    /// The name by which snap-align-none and its relatives refer to <see cref="SnapsNowhereProperty"/>.
    /// </summary>
    private const string SnapsNowhere = "SnapsNowhere";

    // SnapPointsAlignment has no value for it.
    private static readonly AttachedProperty<bool> SnapsNowhereProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, bool>(SnapsNowhere);

    /// <summary>
    /// How far a stop can be for snap-proximity, as a part of the viewport. CSS leaves it to the browser, and Chrome uses this.
    /// </summary>
    private const double SnapProximity = 1.0 / 3;

    /// <summary>
    /// Whether a class makes an axis snap, also when snap-proximity keeps Avalonia from doing it. Snap points that the
    /// application set itself are left to Avalonia, unless snap-proximity turns them off there.
    /// </summary>
    private static bool Snaps(ScrollViewer viewer, StyledProperty<SnapPointsType> axis) =>
        (viewer.GetValue(SnapsWhenCloseProperty) ||
            viewer.GetValue(ElementStateProperty)?.HasApplied($"ScrollViewer.{axis.Name}") == true) &&
        viewer.GetBaseValue(axis).GetValueOrDefault() != SnapPointsType.None;

    private static void SyncScrollSnap(AvaloniaObject element)
    {
        if (element is not ScrollViewer viewer)
        {
            return;
        }

        var enabled = Snaps(viewer, ScrollViewer.HorizontalSnapPointsTypeProperty) ||
            Snaps(viewer, ScrollViewer.VerticalSnapPointsTypeProperty);

        if (enabled)
        {
            if (!ScrollSnapHelpers.TryGetValue(viewer, out _))
            {
                ScrollSnapHelpers.Add(viewer, new ScrollSnapHelper(viewer));
            }
        }
        else if (ScrollSnapHelpers.TryGetValue(viewer, out var helper))
        {
            helper.Dispose();
            ScrollSnapHelpers.Remove(viewer);
        }
    }

    internal static bool SnapScrollViewer(ScrollViewer viewer)
    {
        if (viewer.Content is not Panel panel)
        {
            return false;
        }

        var offset = viewer.Offset;
        var x = Snaps(viewer, ScrollViewer.HorizontalSnapPointsTypeProperty)
            ? Nearest(panel, viewer, horizontal: true, offset.X)
            : offset.X;
        var y = Snaps(viewer, ScrollViewer.VerticalSnapPointsTypeProperty)
            ? Nearest(panel, viewer, horizontal: false, offset.Y)
            : offset.Y;

        if (Math.Abs(x - offset.X) < 0.5 && Math.Abs(y - offset.Y) < 0.5)
        {
            return false;
        }

        viewer.Offset = new Vector(x, y);
        return true;
    }

    private static double Nearest(Panel panel, ScrollViewer viewer, bool horizontal, double current)
    {
        var alignmentProperty = horizontal ? ScrollViewer.HorizontalSnapPointsAlignmentProperty : ScrollViewer.VerticalSnapPointsAlignmentProperty;

        // As in CSS, a child without a class is no stop next to one that has a class, unless the class of the viewer covers it.
        var common = OwnAlignment(viewer);

        if (common is null && !viewer.GetValue(SnapsNowhereProperty) &&
            !panel.Children.Any(child => child.GetValue(SnapsNowhereProperty) || child.IsSet(alignmentProperty)))
        {
            common = viewer.GetValue(alignmentProperty);
        }
        var viewport = horizontal ? viewer.Viewport.Width : viewer.Viewport.Height;
        var max = Math.Max(0, (horizontal ? viewer.Extent.Width : viewer.Extent.Height) - viewport);
        var padding = ScrollPaddingOf(viewer);
        var best = current;
        var bestDistance = viewer.GetValue(SnapsWhenCloseProperty) ? viewport * SnapProximity : double.MaxValue;

        foreach (var child in panel.Children)
        {
            if (!child.IsVisible || child.GetValue(SnapsNowhereProperty) || (OwnAlignment(child) ?? common) is not { } alignment)
            {
                continue;
            }

            // A sticky child moves along with the offset, and would be a stop at each one.
            var origin = (child.TranslatePoint(default, panel) ?? default) - (child.GetValue(StickyPlacerProperty)?.Offset ?? default);
            var margin = ScrollMarginOf(child);
            var start = horizontal ? origin.X - margin.Left : origin.Y - margin.Top;
            var end = horizontal ? origin.X + child.Bounds.Width + margin.Right : origin.Y + child.Bounds.Height + margin.Bottom;
            var (paddingStart, paddingEnd) = horizontal ? (padding.Left, padding.Right) : (padding.Top, padding.Bottom);
            var target = alignment switch
            {
                SnapPointsAlignment.Center => ((start + end) / 2) - ((viewport + paddingStart - paddingEnd) / 2),
                SnapPointsAlignment.Far => end + paddingEnd - viewport,
                _ => start - paddingStart,
            };

            target = Math.Clamp(target, 0, max);
            var distance = Math.Abs(target - current);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = target;
            }
        }

        return best;

        SnapPointsAlignment? OwnAlignment(Control control) =>
            control.IsSet(alignmentProperty) && !control.GetValue(SnapsNowhereProperty) ? control.GetValue(alignmentProperty) : null;
    }

    private sealed class ScrollSnapHelper : IDisposable
    {
        private readonly ScrollViewer _viewer;
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(120) };

        public ScrollSnapHelper(ScrollViewer viewer)
        {
            _viewer = viewer;
            _timer.Tick += OnTick;
            viewer.ScrollChanged += OnScrollChanged;
        }

        private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            _timer.Stop();
            _timer.Start();
        }

        private void OnTick(object? sender, EventArgs e)
        {
            _timer.Stop();
            SnapScrollViewer(_viewer);
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Tick -= OnTick;
            _viewer.ScrollChanged -= OnScrollChanged;
        }
    }
}
