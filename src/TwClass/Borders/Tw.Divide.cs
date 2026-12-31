using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avalonia.Media;
using TwClass.Core;

namespace TwClass;

public partial class Tw
{
    private const string DividePrefix = "divide-";

    private static readonly AttachedProperty<DivideRunner?> DivideRunnerProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, DivideRunner?>("DivideRunner");

    /// <summary>
    /// The divider that the parent of an element asks for. The element's own border-* classes are laid over it.
    /// </summary>
    private static readonly AttachedProperty<Divider?> DividerProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, Divider?>("Divider");

    /// <summary>
    /// The border that divide-* gives to every child but the last. Without a width, only the border color of the
    /// children changes; without a color, a divider has the text color of the child, like every border in CSS.
    /// </summary>
    private sealed record Divider(Thickness? Width, ColorUtility? Color, string? Style = null);

    private sealed class DivideState
    {
        public double? X { get; set; }

        public double? Y { get; set; }

        public bool IsXReversed { get; set; }

        public bool IsYReversed { get; set; }

        /// <summary>
        /// Whether X and Y are on both sides of the children, which only an invalid variable does.
        /// </summary>
        public (bool X, bool Y) IsOnBothSides { get; set; }

        public ColorUtility? Color { get; set; }

        public string? Style { get; set; }

        /// <summary>
        /// A right-to-left panel is drawn mirrored, so the inline end is the right side in both directions.
        /// </summary>
        public Divider? Resolve()
        {
            if (X is null && Y is null)
            {
                return Color is null && Style is null ? null : new Divider(null, Color, Style);
            }

            var (x, y) = (X ?? 0, Y ?? 0);
            var width = new Thickness(
                IsXReversed || IsOnBothSides.X ? x : 0,
                IsYReversed || IsOnBothSides.Y ? y : 0,
                IsXReversed && !IsOnBothSides.X ? 0 : x,
                IsYReversed && !IsOnBothSides.Y ? 0 : y);

            return new Divider(width, Color ?? ColorUtility.Current, Style);
        }
    }

    private static bool TryApplyDivideToken(string token, DivideState state)
    {
        if (!token.StartsWith(DividePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var value = token[DividePrefix.Length..];

        switch (value)
        {
            case "x":
                state.X = 1;
                state.IsOnBothSides = state.IsOnBothSides with { X = false };
                return true;
            case "y":
                state.Y = 1;
                state.IsOnBothSides = state.IsOnBothSides with { Y = false };
                return true;
            case "x-reverse":
                state.IsXReversed = true;
                return true;
            case "y-reverse":
                state.IsYReversed = true;
                return true;
        }

        if (value.StartsWith("x-", StringComparison.Ordinal) && TryParseDividerWidth(value[2..], out var pixels))
        {
            state.X = pixels;
            state.IsOnBothSides = state.IsOnBothSides with { X = false };
            return true;
        }

        if (value.StartsWith("y-", StringComparison.Ordinal) && TryParseDividerWidth(value[2..], out pixels))
        {
            state.Y = pixels;
            state.IsOnBothSides = state.IsOnBothSides with { Y = false };
            return true;
        }

        if (TryParseLineStyle(value, out var style))
        {
            state.Style = style;
            return true;
        }

        if (!TryParseColorUtility(value, out var color))
        {
            return false;
        }

        state.Color = color;
        return true;
    }

    private static bool TryParseDividerWidth(string value, out double pixels) =>
        TryParseScaleOrArbitraryPixels(value, ClassNumber.TryParseWhole, static p => p >= 0, out pixels);

    private static void SyncDivide(AvaloniaObject element, Divider? divider)
    {
        var runner = element.GetValue(DivideRunnerProperty);

        if (runner?.Divider == divider)
        {
            return;
        }

        if (divider is null)
        {
            runner?.Dispose();
            element.SetValue(DivideRunnerProperty, null);
        }
        else if (runner is not null)
        {
            runner.Divider = divider;
        }
        else if (element is Panel or ItemsControl)
        {
            element.SetValue(DivideRunnerProperty, new DivideRunner((Control)element, divider));
        }
    }

    /// <summary>
    /// Keeps the dividers between the children of one panel, or between the item containers of one ItemsControl.
    /// </summary>
    private sealed class DivideRunner : IDisposable
    {
        private readonly Control _parent;
        private readonly IChildIndexProvider _indexes;
        private readonly Dictionary<Control, DividedChild> _divided = [];
        private Divider _divider;

        public DivideRunner(Control parent, Divider divider)
        {
            _parent = parent;
            _indexes = (IChildIndexProvider)parent;
            _divider = divider;
            _indexes.ChildIndexChanged += OnChildIndexChanged;
            UpdateAll();
        }

        public Divider Divider
        {
            get => _divider;
            set
            {
                _divider = value;
                UpdateAll();
            }
        }

        public void Dispose()
        {
            _indexes.ChildIndexChanged -= OnChildIndexChanged;

            foreach (var child in _divided.Values)
            {
                child.Dispose();
            }

            _divided.Clear();
        }

        private void OnChildIndexChanged(object? sender, ChildIndexChangedEventArgs e)
        {
            // A list raises this for each container it prepares, before it can look the container up.
            if (e is { Action: ChildIndexChangedAction.ChildIndexChanged, Child: Control child, Index: >= 0 })
            {
                Update(child, e.Index);
            }
            else
            {
                UpdateAll();
            }
        }

        private void UpdateAll()
        {
            var children = _parent is ItemsControl list
                ? list.GetRealizedContainers().Select(container => (Child: container, Index: list.IndexFromContainer(container))).ToArray()
                : ((Panel)_parent).Children.Select(static (child, index) => (Child: child, Index: index)).ToArray();

            foreach (var removed in _divided.Keys.Except(children.Select(static entry => entry.Child)).ToArray())
            {
                Release(removed);
            }

            foreach (var (child, index) in children)
            {
                Update(child, index);
            }
        }

        // Hidden children count too, as they do for :last-child in CSS.
        private void Update(Control child, int index)
        {
            if (index < 0 || !_indexes.TryGetTotalCount(out var count) || index >= count - 1)
            {
                Release(child);
                return;
            }

            if (!_divided.TryGetValue(child, out var divided))
            {
                divided = new DividedChild(child);
                _divided.Add(child, divided);
            }

            divided.Apply(_divider);
        }

        private void Release(Control child)
        {
            if (_divided.Remove(child, out var divided))
            {
                divided.Dispose();
            }
        }
    }

    /// <summary>
    /// The divider on one child. Tailwind gives the rule no specificity, so everything the child sets itself wins. That
    /// is why the values have <see cref="BindingPriority.Style"/>, which is only stronger than the theme.
    /// </summary>
    private sealed class DividedChild : IDisposable
    {
        private readonly Control _child;
        private readonly StyledProperty<Thickness>? _widthProperty;
        private readonly StyledProperty<IBrush?>? _brushProperty;
        private Divider? _divider;
        private IDisposable? _width;
        private IDisposable? _brush;

        public DividedChild(Control child)
        {
            _child = child;
            _widthProperty = FindKeywordProperty(child.GetType(), "BorderThickness") as StyledProperty<Thickness>;
            _brushProperty = FindKeywordProperty(child.GetType(), "BorderBrush") as StyledProperty<IBrush?>;

            if (_widthProperty is null || _brushProperty is null)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                    child,
                    "Tw.Class cannot draw a divide-* divider on {ElementType}, which has no border; put it in a Border.",
                    child.GetType());
            }
        }

        public void Apply(Divider? divider)
        {
            if (_divider == divider || _widthProperty is null || _brushProperty is null)
            {
                return;
            }

            _divider = divider;

            // The new values go in before the old ones are taken out, so each property changes only once.
            var (oldWidth, oldBrush) = (_width, _brush);
            var style = divider?.Style;
            _width = divider?.Width is { } width
                ? _child.SetValue(_widthProperty, style == "none" ? default : width, BindingPriority.Style)
                : null;
            _brush = (divider?.Color ?? (IsDrawnStyle(style) ? ColorUtility.Current : null)) switch
            {
                null => null,
                { IsCurrent: true } color => _child.Bind(
                    _brushProperty,
                    _child.GetObservable(TextElement.ForegroundProperty, brush => WithStyle(WithOpacity(brush, color.Opacity), style)),
                    BindingPriority.Style),
                { } color => _child.SetValue(_brushProperty, WithStyle(new SolidColorBrush(color.Fixed), style), BindingPriority.Style),
            };

            _child.PropertyChanged -= OnChildPropertyChanged;

            if (IsDrawnStyle(style))
            {
                _child.PropertyChanged += OnChildPropertyChanged;
            }

            oldWidth?.Dispose();
            oldBrush?.Dispose();

            _child.SetValue(DividerProperty, divider);
            _child.GetValue(ElementStateProperty)?.Update(UpdateReason.SurroundingsChanged);
        }

        public void Dispose() => Apply(null);

        private IBrush? WithStyle(IBrush? brush, string? style) => IsDrawnStyle(style)
            ? BuildBorderBrush(_child, new FourSides<IBrush?>(brush, brush, brush, brush), style, brush)
            : brush;

        private void OnChildPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if ((e.Property == Visual.BoundsProperty || e.Property == _widthProperty || e.Property.Name == CornerRadiusName) &&
                _child.GetValue(_brushProperty!) is DrawingBrush brush)
            {
                PainterOf(brush)?.Paint(brush);
            }
        }

        private static IBrush? WithOpacity(IBrush? brush, double opacity) => opacity < 1 && brush is ISolidColorBrush solid
            ? new SolidColorBrush(MultiplyOpacity(solid.Color, solid.Opacity * opacity))
            : brush;
    }
}
