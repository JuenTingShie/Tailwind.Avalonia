using System.Collections.Specialized;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Utilities;
using Avalonia.VisualTree;

namespace TwClass;

public partial class Tw
{
    private static readonly AttachedProperty<ElementState?> ElementStateProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, ElementState?>("ElementState");

    /// <summary>
    /// Properties that other utilities read back from the element: relative line heights and letter spacing use the
    /// font size, a ring and an outline use the text color and gap-x / gap-y the orientation.
    /// </summary>
    private static readonly string[] ReadBackProperties = ["FontSize", "Foreground", "Orientation"];

    private static readonly IReadOnlySet<Condition> NoConditions = new HashSet<Condition>();

    private const string TransitionsName = "Transitions";

    private const string BoxShadowName = "BoxShadow";

    private const string BorderBrushName = "BorderBrush";

    private const string RenderTransformName = "RenderTransform";

    private const string CornerRadiusName = "CornerRadius";

    private const string ZIndexName = "ZIndex";

    private static void ApplyClasses(AvaloniaObject element) => StateOf(element).Update(UpdateReason.ClassesChanged);

    private static ElementState StateOf(AvaloniaObject element)
    {
        if (element.GetValue(ElementStateProperty) is { } known)
        {
            return known;
        }

        if (element is Visual visual)
        {
            EnsureAttachHandlerRegistered(visual);
        }

        var state = new ElementState(element);
        element.SetValue(ElementStateProperty, state);
        ElementStates.Add(element, state);
        return state;
    }

    /// <summary>
    /// What led to an update, from the smallest amount of work to the largest.
    /// </summary>
    private enum UpdateReason
    {
        None,

        /// <summary>
        /// Another set of variants applies. Only values that differ are written.
        /// </summary>
        StateChanged,

        /// <summary>
        /// The parent, flow direction or applied styles changed. Everything is written again.
        /// </summary>
        SurroundingsChanged,

        /// <summary>
        /// Tw.Class changed. As above, and problems are logged.
        /// </summary>
        ClassesChanged,
    }

    /// <summary>
    /// Keeps one element in line with its class list. The classes that apply right now, which are the base classes plus
    /// those of every variant whose states hold, are combined as if they were one class list. That way shadows, transforms
    /// and single edges compose across variants, any number of variants can hold at once, and features that are not a
    /// property value (animations, grid tracks) need no separate handling.
    /// </summary>
    /// <remarks>
    /// Variants are not turned into Avalonia Styles. An element's own Styles are matched against its whole subtree, and
    /// a Setter replaces a complete property, so composed utilities would need one Style per combination of variants.
    /// </remarks>
    private sealed class ElementState(AvaloniaObject element) : IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>
    {
        private readonly AppliedValues _values = new(element);

        /// <summary>
        /// Properties that a variant can change. They stay off the local value in every state.
        /// </summary>
        private readonly HashSet<string> _variantProperties = new(StringComparer.Ordinal);

        /// <summary>
        /// The properties that each class with a variant or the important modifier sets on its own, by class as written.
        /// </summary>
        private readonly Dictionary<string, string[]> _propertiesByLayeredClass = new(StringComparer.Ordinal);

        /// <summary>
        /// The classes that elements around this one set on it with * or **.
        /// </summary>
        private readonly Dictionary<ChildStyler, ClassToken[]> _classesFromOthers = [];

        private ClassToken[] _tokens = [];
        private bool _usesSides;
        private (Sides Inside, Sides Outside) _sides;
        private ChildStyler? _childStyler;
        private bool _isReset;
        private MaskState _mask;
        private ConditionTracker? _tracker;
        private TemplateParts? _parts;
        private object? _placeholderOpacity;
        private UpdateReason _pending;
        private bool _isUpdating;
        private bool _needsPlacement;
        private string[] _instantProperties = [];
        private TopLevel? _topLevel;
        private bool _isWatchingBounds;
        private PerspectiveWatcher? _perspectiveWatcher;
        private Dictionary<string, RelativeSize> _relativeSizes = [];
        private SizeLoopBreaker? _sizeLoops;
        private bool _isWatchingLayout;
        private bool _dependsOnScaling;
        private bool _isDetached;
        private bool _hasOldTheme;
        private IReadOnlySet<(AvaloniaObject Element, AvaloniaProperty Property)> _sources =
            new HashSet<(AvaloniaObject Element, AvaloniaProperty Property)>();

        public bool HasVariants => _tracker is not null;

        /// <summary>
        /// Whether a class such as pl-4 or ms-4 now belongs on another side of the element than when it was applied.
        /// </summary>
        public bool HasOtherSides => _usesSides && _sides != CurrentSides();

        /// <summary>
        /// Whether the border is drawn, in part with the color that the element has without its classes.
        /// </summary>
        public bool HasDrawnBorder => PainterOf(_values.ValueOf(BorderBrushName)) is not null;

        /// <summary>
        /// The classes that this element looks at, sorted into layers.
        /// </summary>
        public ClassToken[] Tokens => _tokens;

        /// <summary>
        /// Replaces the classes that an element around this one sets on it.
        /// </summary>
        public void SetClassesFrom(ChildStyler source, ClassToken[] tokens)
        {
            var before = _classesFromOthers.GetValueOrDefault(source, []);

            if (before.SequenceEqual(tokens))
            {
                return;
            }

            if (tokens.Length == 0)
            {
                _classesFromOthers.Remove(source);
            }
            else
            {
                _classesFromOthers[source] = tokens;
            }

            Update(UpdateReason.ClassesChanged);
        }

        public bool HasApplied(string propertyName) => _values.Contains(propertyName);

        /// <summary>
        /// Whether col-span-full (Grid.ColumnSpan) or row-span-full (Grid.RowSpan) applies. No other class for a span
        /// depends on the grid.
        /// </summary>
        public bool SpansAllTracks(string propertyName) => _relativeSizes.ContainsKey(propertyName);

        /// <summary>
        /// Looks whether a container around the element has another width.
        /// </summary>
        public void FollowContainers() => _tracker?.FollowContainers();

        /// <summary>
        /// Has the grid around the element give it a cell at the end of the update. Returns false when none is running.
        /// </summary>
        public bool DelayPlacement() => _isUpdating && (_needsPlacement = true);

        // A full span and the same number of tracks have an equal value, but not the same place. Likewise, a class can ask for
        // the row that the grid has already given to the element.
        private (bool, bool, bool, bool, bool, bool) PlacementClasses =>
            (SpansAllTracks(GridColumnSpan), SpansAllTracks(GridRowSpan), HasApplied(GridColumnSpan), HasApplied(GridRowSpan),
                HasApplied(GridColumn), HasApplied(GridRow));

        /// <summary>
        /// Brings the element up to date. Writing a value can itself change a state (disabled:hidden moves focus), so
        /// updates requested meanwhile run afterwards instead of inside each other.
        /// </summary>
        public void Update(UpdateReason reason)
        {
            _pending = (UpdateReason)Math.Max((int)_pending, (int)reason);

            if (_isUpdating)
            {
                return;
            }

            _isUpdating = true;

            try
            {
                while (_pending != UpdateReason.None)
                {
                    var current = _pending;
                    _pending = UpdateReason.None;
                    UpdateCore(current);
                }
            }
            finally
            {
                _isUpdating = false;
                _pending = UpdateReason.None;
            }
        }

        /// <summary>
        /// Fits the shadow, and what is drawn pixel by pixel, to the pixel density of the window that the element is in now.
        /// </summary>
        public void Rescale()
        {
            if (_dependsOnScaling)
            {
                UpdateInstantly(BoxShadowName);
            }
        }

        /// <summary>
        /// Brings values such as w-1/2, w-screen and translate-x-1/2 in line with the layout.
        /// </summary>
        public void RefreshRelativeSizes()
        {
            var isChanged = false;
            var instantProperties = new List<string>();

            foreach (var (propertyName, size) in _relativeSizes)
            {
                var pixels = LimitRelativeSize(propertyName, MeasureRelativeSize(element, propertyName, size.Length));

                if (!pixels.Equals(size.Pixels) &&
                    (size.Length.Basis is not (RelativeTo.Parent or RelativeTo.FlexSpace) || (_sizeLoops ??= new()).CanChange(propertyName, size.Pixels, pixels)))
                {
                    isChanged = true;

                    if (IsSizeOfUnits(propertyName))
                    {
                        // Any property can follow from it.
                        _isReset = true;
                    }
                    else if (size.Length.Basis == RelativeTo.Element)
                    {
                        instantProperties.Add(RenderTransformName);
                    }
                    else if (size.Length.Basis == RelativeTo.ShorterSide)
                    {
                        instantProperties.Add(CornerRadiusName);
                    }
                    else if (HasTransitionFor(propertyName))
                    {
                        instantProperties.Add(propertyName);
                    }
                }
            }

            if (isChanged)
            {
                UpdateInstantly([.. instantProperties]);
            }
        }

        /// <summary>
        /// The size to use for a property that is a part of the parent or the flex container, which can be kept back to end a loop.
        /// </summary>
        public double LimitRelativeSize(string propertyName, double measured) =>
            _sizeLoops?.Limit(propertyName, measured) ?? measured;

        private bool HasTransitionFor(string propertyName) =>
            FindKeywordProperty(element.GetType(), propertyName) is { } property &&
            (element as Animatable)?.Transitions?.OfType<TransitionBase>().Any(transition => transition.Property == property) == true;

        /// <summary>
        /// Looks for the groups and peers of the element again, after another element became one or stopped being one.
        /// </summary>
        public void RefreshRelatives() => _tracker?.RefreshRelatives();

        private void OnLayoutUpdated(object? sender, EventArgs e) => RefreshRelativeSizes();

        private void WatchLayout()
        {
            var isNeeded = _relativeSizes.Count > 0;

            if (isNeeded == _isWatchingLayout || element is not Layoutable layoutable)
            {
                return;
            }

            _isWatchingLayout = isNeeded;

            if (isNeeded)
            {
                layoutable.LayoutUpdated += OnLayoutUpdated;
            }
            else
            {
                layoutable.LayoutUpdated -= OnLayoutUpdated;
            }
        }

        /// <summary>
        /// Follows what the class list reads from outside itself, such as the text color for bg-current. The application is
        /// one of the sources and outlives the element, so it must not hold on to it.
        /// </summary>
        private void WatchSources(IReadOnlySet<(AvaloniaObject Element, AvaloniaProperty Property)> sources)
        {
            var before = _sources.Select(static source => source.Element).ToHashSet();
            var after = sources.Select(static source => source.Element).ToHashSet();
            _sources = sources;

            foreach (var source in before.Except(after))
            {
                WeakEvents.AvaloniaPropertyChanged.Unsubscribe(source, this);
            }

            foreach (var source in after.Except(before))
            {
                WeakEvents.AvaloniaPropertyChanged.Subscribe(source, this);
            }
        }

        void IWeakEventSubscriber<AvaloniaPropertyChangedEventArgs>.OnEvent(object? sender, WeakEvent ev, AvaloniaPropertyChangedEventArgs e)
        {
            if (_sources.Contains(((AvaloniaObject)sender!, e.Property)))
            {
                // Another theme can have another color for the border, which a drawn one hides.
                Update(e.Property == ThemeVariantScope.ActualThemeVariantProperty && sender == element
                    ? UpdateReason.SurroundingsChanged
                    : UpdateReason.StateChanged);
            }
        }

        /// <summary>
        /// Updates after a change of the surroundings instead of the style, so these properties must not animate.
        /// </summary>
        private void UpdateInstantly(params string[] propertyNames)
        {
            _instantProperties = propertyNames;
            Update(UpdateReason.StateChanged);
        }

        /// <summary>
        /// Keeps a 3D transform in line with the perspective of the parent.
        /// </summary>
        private void WatchPerspective()
        {
            var isNeeded = Applied3DTransform is not null;

            if (isNeeded && _perspectiveWatcher is null && element is StyledElement styled)
            {
                _perspectiveWatcher = new PerspectiveWatcher(styled, OnSurroundingsMoved);
            }
            else if (!isNeeded)
            {
                _perspectiveWatcher?.Dispose();
                _perspectiveWatcher = null;
            }

            // Taking an origin-* class away is only seen once the property has its own value back.
            Reproject();
        }

        private TransformState? Applied3DTransform =>
            _values.ValueOf(RenderTransformName) is TransformOperations transform && SourceOf(transform) is { Is3D: true } source
                ? source
                : null;

        private void OnSurroundingsMoved()
        {
            // While an update runs, the origin can be new and the transform still old. The update ends with this check.
            if (!_isUpdating)
            {
                Reproject();
            }
        }

        private void Reproject()
        {
            if (Applied3DTransform is { } source && ProjectionOf(element, null) != source.Projection)
            {
                UpdateInstantly(RenderTransformName);
            }
        }

        /// <summary>
        /// Reads the classes again with another theme. An element that was taken out of its window waits until it is shown
        /// again: Avalonia throws for some changes to the parts of a control that is gone.
        /// </summary>
        public void FollowTheme()
        {
            if (_isDetached)
            {
                _hasOldTheme = true;
                return;
            }

            Update(UpdateReason.ClassesChanged);
        }

        public void OnAttached()
        {
            _isDetached = false;

            if (_hasOldTheme)
            {
                Update(UpdateReason.ClassesChanged);
            }
        }

        public void OnDetached()
        {
            _isDetached = true;
            ForgetTopLevel();
        }

        /// <summary>
        /// Stops watching the window, which can outlive the element.
        /// </summary>
        private void ForgetTopLevel()
        {
            _topLevel?.ScalingChanged -= OnScalingChanged;
            _topLevel = null;
        }

        private void OnScalingChanged(object? sender, EventArgs e) => Rescale();

        private void WatchTopLevel()
        {
            var topLevel = _dependsOnScaling ? TopLevel.GetTopLevel(element as Visual) : null;

            if (topLevel != _topLevel)
            {
                ForgetTopLevel();
                _topLevel = topLevel;
                _topLevel?.ScalingChanged += OnScalingChanged;
            }
        }

        /// <summary>
        /// Fits the background, the border and the mask to the size of the element, now and whenever that changes.
        /// </summary>
        private void WatchBounds()
        {
            var isNeeded = element is Visual && (FitBrushes() | _mask.Source != MaskSource.None);

            // The mask was made before the border and padding of the same classes were set.
            if (isNeeded && _mask.UsesInnerBoxes)
            {
                FitMask();
            }

            if (isNeeded == _isWatchingBounds)
            {
                return;
            }

            _isWatchingBounds = isNeeded;

            if (isNeeded)
            {
                element.PropertyChanged += OnElementPropertyChanged;
            }
            else
            {
                element.PropertyChanged -= OnElementPropertyChanged;
            }
        }

        private void OnElementPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.BoundsProperty)
            {
                FitBrushes();
                FitMask();
            }
            else if (e.Property.Name is "BorderThickness" or "Padding" or BackgroundSizingName or CornerRadiusName)
            {
                FitBrushes();

                if (_mask.UsesInnerBoxes)
                {
                    FitMask();
                }
            }
        }

        // With bg-clip-text the background is in the Foreground.
        private bool FitBrushes() => Fit(BackgroundName) | Fit("Foreground") | Fit(BorderBrushName);

        private bool Fit(string propertyName)
        {
            var value = _values.ValueOf(propertyName);

            if (value is GradientBrush brush && brush.GetValue(GradientProperty) is { } gradient)
            {
                FitGradient(brush, gradient, SizeOf(element));
                return true;
            }

            if (value is DrawingBrush drawing && drawing.GetValue(BackgroundPainterProperty) is { } painter)
            {
                painter.Paint(drawing);
                return true;
            }

            if (PainterOf(value) is { } border)
            {
                border.Paint((DrawingBrush)value!);
                return true;
            }

            return false;
        }

        // The new mask replaces the old one, because Avalonia does not notice changes inside an OpacityMask.
        private void FitMask()
        {
            // One that could not be created has already been reported and does not fail because of the size. The brush
            // goes in as it is, since a deferred value would be kept for every size the element has had.
            if (_values.Contains(OpacityMaskName) && CreateMaskValue(element, _mask)?.Create() is { } mask)
            {
                WriteOne(OpacityMaskName, new Dictionary<string, object> { [OpacityMaskName] = mask }, reassert: false);
            }
        }

        private static (double, double, double, double, double, double, Thickness) SizeLimitsOf(AvaloniaObject element) =>
            element is Layoutable layoutable
                ? (layoutable.Width, layoutable.Height, layoutable.MinWidth, layoutable.MinHeight, layoutable.MaxWidth,
                    layoutable.MaxHeight, layoutable.Margin)
                : default;

        private (Sides Inside, Sides Outside) CurrentSides() => element is Visual visual
            ? (SidesOf(visual, isOutside: false), SidesOf(visual, isOutside: true))
            : default;

        private void UpdateCore(UpdateReason reason)
        {
            var log = reason == UpdateReason.ClassesChanged;
            var reassert = reason >= UpdateReason.SurroundingsChanged;

            if (log)
            {
                _hasOldTheme = false;
                _values.Reset();
                _sizeLoops?.Clear();
                var written = ParseClassList(GetClass(element), element as StyledElement);
                _tokens = SortIntoLayers(
                    [.. _classesFromOthers.Values.SelectMany(static tokens => tokens), .. written.Where(static token => !token.Layer.IsForOthers)]);
                _usesSides = ContainsSideUtilities(_tokens);
                StyleOthers(written.Where(static token => token.Layer.IsForOthers).ToArray());
                TrackConditions();
            }

            if (_usesSides)
            {
                _sides = CurrentSides();
            }

            if (reassert)
            {
                if (_values.RefreshOwnBorderBrush())
                {
                    // The theme sets its color, which is not a change to animate.
                    _instantProperties = [.. _instantProperties, BorderBrushName];
                }

                FindVariantProperties(log);
            }

            var active = _tracker?.Active ?? NoConditions;
            var resolved = ResolveCurrent(active, log);
            var baseValues = active.Count == 0 ? resolved.Values : ResolveFor(NoConditions).Values;

            if (_tracker is not null)
            {
                AddDifferences(baseValues, resolved.Values);
            }

            ReleaseScrollOverrides(element);
            var alignSelf = _values.ValueOf(FlexAlignSelf);
            var flexPanel = (element as Visual)?.GetVisualParent() as FlexPanel;
            var limits = flexPanel is null ? default : SizeLimitsOf(element);
            var placementClasses = PlacementClasses;

            // Both before the values, some of which they depend on: the padding changes the mask, and the font the place of
            // wavy lines.
            _mask = resolved.Mask;
            WatchSources(resolved.Sources);
            Write(resolved.Values, reassert);

            // For another alignment Avalonia only arranges the panel again, which adds the free space to auto margins a second
            // time. After another size it measures the element with the length that it had in the panel, so the panel does
            // not hear about it when the element has become larger than that.
            if (flexPanel is not null && (!Equals(alignSelf, _values.ValueOf(FlexAlignSelf)) || !limits.Equals(SizeLimitsOf(element))))
            {
                flexPanel.InvalidateMeasure();
            }

            ApplyScrollOverrides(element);
            _relativeSizes = resolved.RelativeSizes;
            _dependsOnScaling = resolved.DependsOnScaling;
            WatchTopLevel();
            WatchBounds();
            WatchPerspective();
            WatchLayout();

            SyncAnimation(element, resolved.Animations);
            SyncOutline(element, resolved.Outline);
            SyncDivide(element, resolved.Divider);
            SyncItemsAlignment(element, resolved.ItemsAlignment);
            SyncGridPlacer(element, _values);
            element.SetValue(IsAbsoluteProperty, resolved.IsAbsolute);

            if (_needsPlacement || placementClasses != PlacementClasses)
            {
                _needsPlacement = false;
                (element as Visual)?.GetVisualParent()?.GetValue(GridPlacerProperty)?.Place();
            }

            SyncSticky(element, resolved.IsSticky);
            SyncFontSmoothing(element, resolved.FontSmoothing);
            SyncScrollSnap(element);
            element.SetValue(PerspectiveProperty, resolved.Perspective);
            element.SetValue(ClassColorsProperty, resolved.Colors == ClassColors.None ? null : resolved.Colors);

            if (log || element is Image)
            {
                SyncObjectPosition(element, resolved.ObjectPosition);
            }

            SyncImageFilter(element, resolved.ImageFilter);
            _values.ClearHidden();

            UpdateParts(resolved.Values, active, reassert);
            SyncPlaceholderOpacity();
        }

        /// <summary>
        /// Shows the color of placeholder:text-* as it is. FluentTheme draws placeholders at half strength, which it looks
        /// up as a resource, so one on the control reaches every part that shows a placeholder.
        /// </summary>
        private void SyncPlaceholderOpacity()
        {
            const string Key = "TextControlPlaceholderOpacity";
            var isNeeded = _values.Contains("PlaceholderForeground");

            if (isNeeded == (_placeholderOpacity is not null) || element is not StyledElement styled)
            {
                return;
            }

            if (!isNeeded)
            {
                // Another object is from the application, even when the number is the same.
                if (styled.Resources.TryGetValue(Key, out var current) && ReferenceEquals(current, _placeholderOpacity))
                {
                    styled.Resources.Remove(Key);
                }

                _placeholderOpacity = null;
            }
            else if (!styled.Resources.ContainsKey(Key))
            {
                _placeholderOpacity = 1.0;
                styled.Resources.Add(Key, _placeholderOpacity);
            }
        }

        private void StyleOthers(ClassToken[] tokens)
        {
            if (element is not StyledElement styled || (tokens.Length == 0 && _childStyler is null))
            {
                return;
            }

            foreach (var token in tokens)
            {
                // Whether a class fits the children is only known there, but a class that does not exist is a mistake here.
                Resolve(element, [token], LogLevel.Unrecognized, isTrial: true);
            }

            _childStyler ??= new ChildStyler(styled);
            _childStyler.SetClasses(tokens);
        }

        private void TrackConditions()
        {
            var needed = _tokens.SelectMany(static token => token.Layer.Conditions).ToHashSet();
            _tracker?.Dispose();
            _tracker = needed.Count > 0 && element is StyledElement styled
                ? new ConditionTracker(
                    styled,
                    needed,
                    _tokens.Any(static token => SetsTheme(token.Utility)),
                    OnConditionsChanged)
                : null;
        }

        private void OnConditionsChanged(bool isReset)
        {
            _isReset |= isReset;
            Update(UpdateReason.StateChanged);
        }

        private ResolvedUtilities ResolveFor(IReadOnlySet<Condition> active, bool log = false) =>
            Resolve(element, _tokens.Where(token => token.Layer.HoldsIn(active)), log ? LogLevel.All : LogLevel.None);

        private ResolvedUtilities ResolveCurrent(IReadOnlySet<Condition> active, bool log)
        {
            var resolved = ResolveFor(active, log && active.Count == 0);

            if (log && active.Count > 0)
            {
                // Variant classes are logged one by one; this reports the base classes.
                ResolveFor(NoConditions, log: true);
            }

            var isStale = false;

            foreach (var propertyName in ReadBackProperties)
            {
                // The value of the previous state must not be read as if it were the element's own.
                if (_values.Contains(propertyName) && !resolved.Values.ContainsKey(propertyName))
                {
                    _values.Release(propertyName);
                    isStale = true;
                }
            }

            // Likewise, a border that is drawn must not take the color of an earlier class for the one of the element.
            if (resolved.Values.GetValueOrDefault(BorderBrushName) is DeferredValue &&
                _values.ValueOf(BorderBrushName) is ISolidColorBrush before &&
                OwnBorderBrushOf(element) == before)
            {
                _values.Release(BorderBrushName);
                isStale = true;
            }

            return isStale ? ResolveFor(active) : resolved;
        }

        // Looks at every variant class on its own, whether or not it applies yet, so that a property is on the right
        // priority from the start and mistakes are reported before the pointer happens to reach the element.
        private void FindVariantProperties(bool log)
        {
            _variantProperties.Clear();
            _propertiesByLayeredClass.Clear();

            foreach (var token in _tokens)
            {
                if (token.Layer == ClassLayer.Base || _propertiesByLayeredClass.ContainsKey(token.Raw))
                {
                    continue;
                }

                var hasVariant = token.Layer.Conditions.Count > 0;
                // The element that has a * class already reported it.
                var isLogged = log && hasVariant && !token.Layer.IsForOthers;
                var resolved = Resolve(element, [token], isLogged ? LogLevel.All : LogLevel.None, isTrial: true);
                _propertiesByLayeredClass[token.Raw] = resolved.Values.Keys.ToArray();

                if (!hasVariant)
                {
                    continue;
                }

                _variantProperties.UnionWith(resolved.Values.Keys);

                // *:fill-sky-500 is for the children that have a Fill.
                if (token.Layer.IsForOthers)
                {
                    _values.KeepQuietAbout(resolved.Values.Keys);
                }

                if (!isLogged)
                {
                    continue;
                }

                foreach (var (propertyName, raw) in resolved.Values)
                {
                    _values.TryFindProperty(propertyName, raw, out _);
                }

                if (resolved.ObjectPosition is { } position && element is not Image)
                {
                    SyncObjectPosition(element, position);
                }
            }
        }

        // Some classes only have an effect together with another one (hover:from-red-500 needs a direction from the
        // base), so the properties they change show up as a difference.
        private void AddDifferences(Dictionary<string, object> baseValues, Dictionary<string, object> current)
        {
            if (ReferenceEquals(baseValues, current))
            {
                return;
            }

            foreach (var propertyName in baseValues.Keys.Union(current.Keys))
            {
                if (!IsSameValue(baseValues.GetValueOrDefault(propertyName), current.GetValueOrDefault(propertyName)))
                {
                    _variantProperties.Add(propertyName);
                }
            }
        }

        private void Write(Dictionary<string, object> resolved, bool reassert)
        {
            if (_isReset)
            {
                _instantProperties = [.. resolved.Keys.Union(_values.Names).Where(static name => name != TransitionsName)];
                _isReset = false;
            }

            if (_instantProperties.Length > 0)
            {
                // Another pixel density or layout is not a change of style, so the properties must not animate. The
                // transitions go back in after them.
                _values.Release(TransitionsName);

                foreach (var instantProperty in _instantProperties)
                {
                    WriteOne(instantProperty, resolved, reassert);
                }

                _instantProperties = [];
            }

            // CSS animates a change with the transition of the state being entered.
            WriteOne(TransitionsName, resolved, reassert);

            foreach (var propertyName in resolved.Keys)
            {
                if (propertyName != TransitionsName)
                {
                    WriteOne(propertyName, resolved, reassert);
                }
            }

            foreach (var propertyName in _values.Names.Where(name => !resolved.ContainsKey(name)).ToArray())
            {
                _values.Release(propertyName);
            }
        }

        private void WriteOne(string propertyName, Dictionary<string, object> resolved, bool reassert)
        {
            if (!resolved.TryGetValue(propertyName, out var raw) ||
                !_values.Set(propertyName, raw, _tracker is not null && _variantProperties.Contains(propertyName), reassert))
            {
                _values.Release(propertyName);
            }
        }

        private void UpdateParts(Dictionary<string, object> current, IReadOnlySet<Condition> active, bool reassert)
        {
            if (element is not TemplatedControl control ||
                (_tracker is null && !Array.Exists(ThemedPartProperties, _values.Contains)))
            {
                _parts?.Dispose();
                _parts = null;
                return;
            }

            _parts ??= new TemplateParts(
                control,
                () => Update(UpdateReason.SurroundingsChanged),
                () => Update(UpdateReason.StateChanged));

            // While the theme shows that the control is disabled or selected, only a class for a state or an important one
            // is stronger. dark: or md: alone is another set of base classes.
            var settings = active.Where(static condition => !condition.IsState).ToHashSet();
            var baseValues = settings.Count == active.Count ? current : ResolveFor(settings).Values;
            var changed = new Dictionary<string, object>(StringComparer.Ordinal);

            foreach (var propertyName in ThemedPartProperties)
            {
                // Themes have no shadow for any state, so there is nothing to give way to.
                var isChanged =
                    propertyName == BoxShadowName ||
                    !_parts.ShowsLastingState ||
                    _tokens.Any(token =>
                        (token.Layer.IsImportant || token.Layer.Conditions.Any(static condition => condition.IsState)) &&
                        token.Layer.HoldsIn(active) &&
                        _propertiesByLayeredClass[token.Raw].Contains(propertyName)) ||
                    !IsSameValue(baseValues.GetValueOrDefault(propertyName), current.GetValueOrDefault(propertyName));

                if (isChanged && _values.ValueOf(propertyName) is { } value)
                {
                    changed[propertyName] = value;
                }
            }

            _parts.Apply(changed, reassert);
        }
    }

    /// <summary>
    /// Properties that themes set on a template part instead of leaving them to the control.
    /// </summary>
    private static readonly string[] ThemedPartProperties =
        ["Background", "Foreground", "BorderBrush", "BorderThickness", "CornerRadius", "BoxShadow"];

    /// <summary>
    /// A shadow on a template part, together with what keeps it visible: controls inside a template clip to their bounds
    /// too, such as the DataValidationErrors around the border of a TextBox.
    /// </summary>
    private sealed class UnclippedShadow : IDisposable
    {
        private readonly IDisposable _binding;
        private readonly Control _part;
        private readonly TemplatedControl _control;
        private IDisposable[] _unclipped = [];

        public UnclippedShadow(IDisposable binding, Control part, TemplatedControl control)
        {
            _binding = binding;
            _part = part;
            _control = control;
            part.AttachedToVisualTree += OnAttached;
            Unclip();
        }

        public void Dispose()
        {
            _part.AttachedToVisualTree -= OnAttached;
            Array.ForEach(_unclipped, static clip => clip.Dispose());
            _binding.Dispose();
        }

        // The part can be found before the controls around it have their own template.
        private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Unclip();

        private void Unclip()
        {
            var before = _unclipped;
            _unclipped = _part
                .GetVisualAncestors()
                .TakeWhile(ancestor => ancestor != _control)
                .Select(static ancestor => ancestor.SetValue(Visual.ClipToBoundsProperty, false, BindingPriority.StyleTrigger))
                .OfType<IDisposable>()
                .ToArray();
            Array.ForEach(before, static clip => clip.Dispose());
        }
    }

    /// <summary>
    /// Repeats what the classes set on the parts that draw a control. Built-in themes set these properties on the part
    /// itself for :pointerover, :pressed or :focus (FluentTheme gives a focused TextBox a 2px PART_BorderElement), which
    /// hides the value of the control.
    /// </summary>
    /// <remarks>
    /// The part is bound to the control instead of getting the value itself. The transitions are on the control, so only
    /// its own property goes through the values in between; the part has none and would jump to the end.
    /// </remarks>
    private sealed class TemplateParts : IDisposable
    {
        private static readonly (string Name, Type Type)[] KnownParts =
        [
            ("PART_ContentPresenter", typeof(ContentPresenter)),
            ("PART_BorderElement", typeof(Border)),
        ];

        /// <summary>
        /// States that say what a control is, and not only where the pointer or the focus is. Without the look of the theme
        /// for them, a button that cannot be used or the selected item of a list would look like any other.
        /// </summary>
        private static readonly string[] LastingStates = [":disabled", ":checked", ":indeterminate", ":selected", ":error"];

        private readonly TemplatedControl _control;
        private readonly Action _templateChanged;
        private readonly Action _lastingStateChanged;

        /// <summary>
        /// The names in the template. Parts inside another control of the template are not in the visual tree yet when the
        /// template is applied, such as the border of a TextBox, which is inside DataValidationErrors.
        /// </summary>
        private INameScope? _names;
        private List<(Control Part, Dictionary<string, FollowedValue> Followed)>? _found;

        /// <summary>
        /// A property of a part that follows the control, with the value that the class list gave the control.
        /// </summary>
        private readonly record struct FollowedValue(object Value, IDisposable Binding);

        public TemplateParts(TemplatedControl control, Action templateChanged, Action lastingStateChanged)
        {
            _control = control;
            _templateChanged = templateChanged;
            _lastingStateChanged = lastingStateChanged;
            ShowsLastingState = IsInLastingState();
            control.TemplateApplied += OnTemplateApplied;
            control.Classes.CollectionChanged += OnClassesChanged;
        }

        public bool ShowsLastingState { get; private set; }

        public void Apply(Dictionary<string, object> changed, bool reassert)
        {
            if (_found is null)
            {
                if (changed.Count == 0)
                {
                    return;
                }

                _found = FindParts();

                if (_found.Count == 0 && changed.ContainsKey(BoxShadowName) && _control.GetVisualChildren().Any())
                {
                    Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                        _control,
                        "Tw.Class found no part in the template of {ElementType} that can show a shadow or ring; the utility was ignored.",
                        _control.GetType());
                }
            }

            foreach (var (part, followed) in _found)
            {
                foreach (var (propertyName, value) in changed)
                {
                    Follow(part, followed, propertyName, value, reassert);
                }

                foreach (var propertyName in followed.Keys.Where(name => !changed.ContainsKey(name)).ToArray())
                {
                    followed.Remove(propertyName, out var current);
                    current.Binding.Dispose();
                }
            }
        }

        private void Follow(Control part, Dictionary<string, FollowedValue> followed, string propertyName, object value, bool reassert)
        {
            var hasCurrent = followed.TryGetValue(propertyName, out var current);

            if ((hasCurrent && !reassert && IsSameValue(current.Value, value)) ||
                FindKeywordProperty(_control.GetType(), propertyName) is not { } source ||
                FindKeywordProperty(part.GetType(), propertyName) is not { } target)
            {
                return;
            }

            // A new binding goes on top of styles that were applied in the meantime. The old one is taken out after it, so
            // that the theme's value does not show in between.
            var binding = part.Bind(target, _control.GetObservable(source), BindingPriority.StyleTrigger);

            if (propertyName == BoxShadowName)
            {
                binding = new UnclippedShadow(binding, part, _control);
            }

            current.Binding?.Dispose();
            followed[propertyName] = new FollowedValue(value, binding);
        }

        public void Dispose()
        {
            _control.TemplateApplied -= OnTemplateApplied;
            _control.Classes.CollectionChanged -= OnClassesChanged;
            Forget();
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
        {
            Forget();
            _names = e.NameScope;
            _templateChanged();
        }

        private bool IsInLastingState() => Array.Exists(LastingStates, _control.Classes.Contains);

        private void OnClassesChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (IsInLastingState() != ShowsLastingState)
            {
                ShowsLastingState = !ShowsLastingState;
                _lastingStateChanged();
            }
        }

        private void Forget()
        {
            foreach (var followed in _found?.SelectMany(static part => part.Followed.Values) ?? [])
            {
                followed.Binding.Dispose();
            }

            _found = null;
        }

        // The exact type matters: a ScrollContentPresenter has the same name but is not what draws the control.
        private List<(Control, Dictionary<string, FollowedValue>)> FindParts() => KnownParts
            .Select(known => FindPart(known.Name) is { } part && part.GetType() == known.Type ? part : null)
            .OfType<Control>()
            .Select(static part => (part, new Dictionary<string, FollowedValue>(StringComparer.Ordinal)))
            .ToList();

        // The template can be older than the classes, and then nobody has seen its names.
        private Control? FindPart(string name) => _names is not null
            ? _names.Find(name) as Control
            : FindTemplateChildren(_control).FirstOrDefault(part => part.Name == name && part.TemplatedParent == _control);

        // What is inside the control but not from a template is its content, which can be a whole window.
        private static IEnumerable<Control> FindTemplateChildren(Visual parent) => parent
            .GetVisualChildren()
            .OfType<Control>()
            .Where(static child => child.TemplatedParent is not null)
            .SelectMany(static child => FindTemplateChildren(child).Prepend(child));
    }
}
