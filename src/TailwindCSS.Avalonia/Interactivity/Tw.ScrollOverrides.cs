using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The name by which the scrollbar-* classes refer to <see cref="HidesScrollBarsProperty"/>.
    /// </summary>
    private const string HidesScrollBars = "HidesScrollBars";

    /// <summary>
    /// The name by which snap-normal and snap-always refer to <see cref="StopsAtEverySnapPointProperty"/>.
    /// </summary>
    private const string StopsAtEverySnapPoint = "StopsAtEverySnapPoint";

    /// <summary>
    /// The name by which snap-proximity and snap-mandatory refer to <see cref="SnapsWhenCloseProperty"/>.
    /// </summary>
    private const string SnapsWhenClose = "SnapsWhenClose";

    // scrollbar-none, snap-always and snap-proximity each adjust a property that another class or the application sets: a scroll bar that
    // would show becomes hidden, an axis that snaps stops at every snap point, and Avalonia, which can only snap always,
    // leaves an axis that snaps when it is close to ScrollSnapHelper. They are kept as flags of their own,
    // so they combine with overflow-* and snap-* in any order.
    private static readonly AttachedProperty<bool> HidesScrollBarsProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, bool>(HidesScrollBars);

    private static readonly AttachedProperty<bool> StopsAtEverySnapPointProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, bool>(StopsAtEverySnapPoint);

    private static readonly AttachedProperty<bool> SnapsWhenCloseProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, bool>(SnapsWhenClose);

    private static readonly ConditionalWeakTable<AvaloniaObject, ScrollOverrides> ActiveScrollOverrides = [];

    /// <summary>
    /// Takes the adjusted values off. This has to happen before other values are written, because Avalonia ignores
    /// ClearValue for a property that has a value with <see cref="BindingPriority.Animation"/>.
    /// </summary>
    private static void ReleaseScrollOverrides(AvaloniaObject element)
    {
        if (ActiveScrollOverrides.TryGetValue(element, out var overrides))
        {
            overrides.Dispose();
            ActiveScrollOverrides.Remove(element);
        }
    }

    private static void ApplyScrollOverrides(AvaloniaObject element)
    {
        if (element.GetValue(HidesScrollBarsProperty) || element.GetValue(StopsAtEverySnapPointProperty) || element.GetValue(SnapsWhenCloseProperty))
        {
            ActiveScrollOverrides.Add(element, new ScrollOverrides(element));
        }
    }

    /// <summary>
    /// Lays the adjusted values over the element's own ones with <see cref="BindingPriority.Animation"/>, which keeps
    /// the values below, so they come back when the class is removed.
    /// </summary>
    private sealed class ScrollOverrides : IDisposable
    {
        private readonly AvaloniaObject _element;
        private IDisposable? _horizontalBar;
        private IDisposable? _verticalBar;
        private IDisposable? _horizontalSnap;
        private IDisposable? _verticalSnap;

        public ScrollOverrides(AvaloniaObject element)
        {
            _element = element;
            Apply();
            element.PropertyChanged += OnPropertyChanged;
        }

        public void Dispose()
        {
            _element.PropertyChanged -= OnPropertyChanged;
            _horizontalBar?.Dispose();
            _verticalBar?.Dispose();
            _horizontalSnap?.Dispose();
            _verticalSnap?.Dispose();
        }

        // The application can set its own value after the class list, for example with a later attribute in AXAML.
        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ScrollViewer.HorizontalScrollBarVisibilityProperty ||
                e.Property == ScrollViewer.VerticalScrollBarVisibilityProperty ||
                e.Property == ScrollViewer.HorizontalSnapPointsTypeProperty ||
                e.Property == ScrollViewer.VerticalSnapPointsTypeProperty)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (_element.GetValue(HidesScrollBarsProperty))
            {
                HideBar(ScrollViewer.HorizontalScrollBarVisibilityProperty, ref _horizontalBar);
                HideBar(ScrollViewer.VerticalScrollBarVisibilityProperty, ref _verticalBar);
            }

            if (_element.GetValue(SnapsWhenCloseProperty))
            {
                TurnOff(ScrollViewer.HorizontalSnapPointsTypeProperty, ref _horizontalSnap);
                TurnOff(ScrollViewer.VerticalSnapPointsTypeProperty, ref _verticalSnap);
            }
            else if (_element.GetValue(StopsAtEverySnapPointProperty))
            {
                StopAtEveryPoint(ScrollViewer.HorizontalSnapPointsTypeProperty, ref _horizontalSnap);
                StopAtEveryPoint(ScrollViewer.VerticalSnapPointsTypeProperty, ref _verticalSnap);
            }
        }

        // A disabled bar means that the axis does not scroll at all, and it has to stay that way.
        private void HideBar(StyledProperty<ScrollBarVisibility> property, ref IDisposable? handle)
        {
            if (_element.GetValue(property) is ScrollBarVisibility.Auto or ScrollBarVisibility.Visible)
            {
                handle = _element.SetValue(property, ScrollBarVisibility.Hidden, BindingPriority.Animation);
            }
        }

        private void TurnOff(StyledProperty<SnapPointsType> property, ref IDisposable? handle)
        {
            if (_element.GetValue(property) != SnapPointsType.None)
            {
                handle = _element.SetValue(property, SnapPointsType.None, BindingPriority.Animation);
            }
        }

        private void StopAtEveryPoint(StyledProperty<SnapPointsType> property, ref IDisposable? handle)
        {
            if (_element.GetValue(property) == SnapPointsType.Mandatory)
            {
                handle = _element.SetValue(property, SnapPointsType.MandatorySingle, BindingPriority.Animation);
            }
        }
    }
}
