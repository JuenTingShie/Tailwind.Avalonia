using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Tailwind.Avalonia;

public partial class Tw
{
    private const string OutlinePrefix = "outline-";

    private const string OutlineOffsetPrefix = "outline-offset-";

    /// <summary>
    /// The width of a CSS outline that has a style but no width (medium).
    /// </summary>
    private const double InitialOutlineWidth = 3;

    private static readonly AttachedProperty<OutlineRunner?> OutlineRunnerProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, OutlineRunner?>("OutlineRunner");

    /// <summary>
    /// Stands in for the focus adorner of the theme. Null would bring back the default one of the adorner layer.
    /// </summary>
    private static readonly FuncTemplate<Control> NoFocusAdorner = new(static () => new Control { IsHitTestVisible = false });

    /// <summary>
    /// An outline as it is drawn. The style is solid, dashed, dotted or double.
    /// </summary>
    internal sealed record Outline(double Width, double Offset, string Style, Color Color);

    internal static Outline? GetOutline(AvaloniaObject element) => element.GetValue(OutlineRunnerProperty)?.Outline;

    /// <summary>
    /// What outline-* asks for. Each part is its own CSS property, so the order of the classes does not matter.
    /// </summary>
    private sealed class OutlineState
    {
        public double? Width { get; set; }

        public string? Style { get; set; }

        public double Offset { get; set; }

        public ColorUtility Color { get; set; } = ColorUtility.Current;

        /// <summary>
        /// Whether a class sets a width or a style. As in CSS, that replaces the outline a focused control has by
        /// default, also when nothing is drawn instead (outline-none, outline-hidden).
        /// </summary>
        public bool HasValue => Width is not null || Style is not null;

        public Outline? Resolve(AvaloniaObject element, IBrush? classForeground)
        {
            if (!HasValue || Style == "none" || Width is 0)
            {
                return null;
            }

            var currentColor = Color.IsCurrent ? ResolveCurrentColor(element, classForeground) : default;

            return new Outline(Width ?? InitialOutlineWidth, Offset, Style ?? "solid", Color.Resolve(currentColor));
        }
    }

    private static bool TryApplyOutlineToken(string token, OutlineState state)
    {
        if (token.Contains(':'))
        {
            return false;
        }

        if (token == "outline")
        {
            state.Width = 1;
            return true;
        }

        if (token.StartsWith('-') && token.AsSpan(1).StartsWith(OutlineOffsetPrefix))
        {
            return TryApplyOutlineOffset(token[(OutlineOffsetPrefix.Length + 1)..], -1, state);
        }

        if (token.StartsWith(OutlineOffsetPrefix, StringComparison.Ordinal))
        {
            return TryApplyOutlineOffset(token[OutlineOffsetPrefix.Length..], 1, state);
        }

        if (!token.StartsWith(OutlinePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var value = token[OutlinePrefix.Length..];

        switch (value)
        {
            case "solid" or "dashed" or "dotted" or "double" or "none":
                state.Style = value;
                return true;

            // Differs from outline-none only in the forced colors mode of a browser.
            case "hidden":
                state.Style = "none";
                return true;
        }

        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            state.Width = number;
            return true;
        }

        if (TryParseArbitraryDouble(value, out var pixels))
        {
            if (pixels < 0)
            {
                return false;
            }

            state.Width = pixels;
            return true;
        }

        if (!TryParseColorUtility(value, out var color))
        {
            return false;
        }

        state.Color = color;
        return true;
    }

    private static bool TryApplyOutlineOffset(string value, int sign, OutlineState state)
    {
        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            state.Offset = sign * number;
            return true;
        }

        if (!TryParseArbitraryDouble(value, out var pixels))
        {
            return false;
        }

        state.Offset = sign * pixels;
        return true;
    }

    private static void SyncOutline(AvaloniaObject element, Outline? outline)
    {
        var runner = element.GetValue(OutlineRunnerProperty);

        if (runner?.Outline == outline || element is not Visual visual)
        {
            return;
        }

        if (outline is null)
        {
            runner?.Dispose();
            element.SetValue(OutlineRunnerProperty, null);
        }
        else if (runner is null)
        {
            element.SetValue(OutlineRunnerProperty, new OutlineRunner(visual, outline));
        }
        else
        {
            runner.Outline = outline;
        }
    }

    /// <summary>
    /// Shows the outline of one element in the adorner layer of its window for as long as the element is in it.
    /// </summary>
    /// <remarks>
    /// The layer clips an adorner like the element it adorns. A control usually clips to its own bounds, which would cut
    /// its outline off, although CSS only clips it to the parents. So the parent is adorned, and the outline copies the
    /// place, transform and visibility of the element. The layer does not follow opacity and visibility by itself, so
    /// those of all parents are included.
    /// </remarks>
    private sealed class OutlineRunner : IDisposable
    {
        private readonly Visual _visual;
        private readonly OutlineShape _shape;
        private readonly OutlineAdorner _adorner;
        private readonly List<Visual> _followed = [];
        private AdornerLayer? _layer;

        public OutlineRunner(Visual visual, Outline outline)
        {
            _visual = visual;
            _shape = new OutlineShape(visual, outline);
            _adorner = new OutlineAdorner(visual, _shape);
            visual.AttachedToVisualTree += OnAttached;
            visual.DetachedFromVisualTree += OnDetached;

            if (visual.IsAttachedToVisualTree())
            {
                Show();
            }
        }

        public Outline Outline
        {
            get => _shape.Outline;
            set
            {
                _shape.Outline = value;
                _shape.InvalidateVisual();
            }
        }

        public void Dispose()
        {
            _visual.AttachedToVisualTree -= OnAttached;
            _visual.DetachedFromVisualTree -= OnDetached;
            Hide();
        }

        private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Show();

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Hide();

        private void Show()
        {
            Hide();

            if (AdornerLayer.GetAdornerLayer(_visual) is not { } layer || _visual.GetVisualParent() is not { } parent)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                    _visual,
                    "Tw.Class cannot draw an outline because the element has no AdornerLayer above it.");
                return;
            }

            _followed.AddRange(_visual.GetSelfAndVisualAncestors().TakeWhile(ancestor => ancestor != layer.GetVisualParent()));
            _followed.ForEach(followed => followed.PropertyChanged += OnPropertyChanged);
            UpdateTransform();
            UpdateOpacity();

            _layer = layer;
            AdornerLayer.SetAdornedElement(_adorner, parent);
            layer.Children.Add(_adorner);
        }

        private void Hide()
        {
            _followed.ForEach(followed => followed.PropertyChanged -= OnPropertyChanged);
            _followed.Clear();
            _layer?.Children.Remove(_adorner);
            _layer = null;
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.OpacityProperty || e.Property == Visual.IsVisibleProperty)
            {
                UpdateOpacity();
            }
            else if (sender != _visual)
            {
                return;
            }
            else if (e.Property == Visual.BoundsProperty)
            {
                _adorner.InvalidateArrange();
            }
            else if (e.Property == Visual.RenderTransformProperty || e.Property == Visual.RenderTransformOriginProperty)
            {
                UpdateTransform();
            }
            else if (e.Property.Name == "CornerRadius")
            {
                _shape.InvalidateVisual();
            }
        }

        private void UpdateTransform()
        {
            _shape.RenderTransform = _visual.RenderTransform;
            _shape.RenderTransformOrigin = _visual.RenderTransformOrigin;
        }

        private void UpdateOpacity() =>
            _shape.Opacity = _followed.Aggregate(1d, static (opacity, visual) => visual.IsVisible ? opacity * visual.Opacity : 0);
    }

    /// <summary>
    /// Adorns the parent of the outlined element and puts the outline where the element is.
    /// </summary>
    private sealed class OutlineAdorner : Control
    {
        private readonly Visual _outlined;
        private readonly OutlineShape _shape;

        public OutlineAdorner(Visual outlined, OutlineShape shape)
        {
            _outlined = outlined;
            _shape = shape;
            IsHitTestVisible = false;
            VisualChildren.Add(shape);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _shape.Arrange(_outlined.Bounds);
            return finalSize;
        }
    }

    /// <summary>
    /// Draws an outline around its own bounds.
    /// </summary>
    private sealed class OutlineShape(Visual outlined, Outline outline) : Control
    {
        public Outline Outline { get; set; } = outline;

        public override void Render(DrawingContext context)
        {
            var brush = new SolidColorBrush(Outline.Color);
            var width = Outline.Width;

            if (Outline.Style == "double")
            {
                var line = width / 3;
                Draw(context, new Pen(brush, line), Outline.Offset);
                Draw(context, new Pen(brush, line), Outline.Offset + width - line);
                return;
            }

            // Dash lengths are multiples of the line width, as browsers choose them. Dots are round.
            var pen = Outline.Style switch
            {
                "dashed" => new Pen(brush, width, new DashStyle(width >= 3 ? [2, 1] : [3, 2], 0)),
                "dotted" => new Pen(brush, width, new DashStyle([0, 2], 0), PenLineCap.Round),
                _ => new Pen(brush, width),
            };

            Draw(context, pen, Outline.Offset);
        }

        private void Draw(DrawingContext context, Pen pen, double offset)
        {
            // A pen draws on both sides of its path. A negative offset cannot turn the box inside out.
            var distance = Math.Max(offset + (pen.Thickness / 2), -Math.Min(Bounds.Width, Bounds.Height) / 2);
            var corners = FindKeywordProperty(outlined.GetType(), "CornerRadius") is { } property &&
                outlined.GetValue(property) is CornerRadius radius ? radius : default;

            context.DrawRectangle(null, pen, new RoundedRect(
                new Rect(Bounds.Size).Inflate(distance),
                Grow(corners.TopLeft),
                Grow(corners.TopRight),
                Grow(corners.BottomRight),
                Grow(corners.BottomLeft)));

            // Square corners stay square.
            double Grow(double corner) => corner > 0 ? Math.Max(0, corner + distance) : 0;
        }
    }
}
