using Avalonia;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The shortest distance to the viewer. CSS treats anything below 1px as 1px.
    /// </summary>
    private const double SmallestPerspective = 1;

    /// <summary>
    /// What perspective-* and perspective-origin-* set on an element. Its children read it, as in CSS; it does not
    /// change the element itself.
    /// </summary>
    private readonly record struct Perspective(double? Distance, RelativePoint Origin);

    /// <summary>
    /// How an element is seen from the viewpoint of its parent: the distance to the viewer and the way from the viewpoint
    /// to the transform origin of the element.
    /// </summary>
    private readonly record struct Projection(double Distance, double OffsetX, double OffsetY);

    private static readonly AttachedProperty<Perspective?> PerspectiveProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, Perspective?>("Perspective");

    private static bool TryApplyPerspectiveToken(string token, ref Perspective? perspective)
    {
        var current = perspective ?? new Perspective(null, RelativePoint.Center);

        if (TryStripPrefix(token, "perspective-origin-", out var position))
        {
            if (!TryParseTransformOrigin(position, out var origin))
            {
                return false;
            }

            perspective = current with { Origin = origin };
            return true;
        }

        if (!TryStripPrefix(token, "perspective-", out var value))
        {
            return false;
        }

        double? distance = value switch
        {
            "dramatic" => 100,
            "near" => 300,
            "normal" => 500,
            "midrange" => 800,
            "distant" => 1200,
            _ => null,
        };

        if (distance is null && value != "none")
        {
            if (!TryParseArbitraryDouble(value, out var pixels) || pixels < 0)
            {
                return false;
            }

            distance = Math.Max(pixels, SmallestPerspective);
        }

        perspective = current with { Distance = distance };
        return true;
    }

    /// <summary>
    /// Looks up the perspective of the parent. Null when there is none, or while the element is not in its visual tree.
    /// </summary>
    private static Projection? ProjectionOf(AvaloniaObject element, RelativePoint? origin)
    {
        if (element is not Visual visual ||
            visual.Parent is not Visual parent ||
            parent.GetValue(PerspectiveProperty) is not { Distance: { } distance } perspective)
        {
            return null;
        }

        // Layout positions, without the transforms. A control has parts of its template between itself and its content.
        var position = default(Point);

        for (var current = visual; current != parent; current = current.GetVisualParent())
        {
            if (current is null)
            {
                return null;
            }

            position += current.Bounds.Position;
        }

        // The classes say where the viewpoint is on the screen, but the positions are in the coordinates of the parent.
        var viewpoint = perspective.Origin.ToPixels(parent.Bounds.Size);

        if (IsDrawnMirrored(parent))
        {
            viewpoint = viewpoint.WithX(parent.Bounds.Width - viewpoint.X);
        }

        var offset = position + (origin ?? visual.RenderTransformOrigin).ToPixels(visual.Bounds.Size) - viewpoint;
        return new Projection(distance, offset.X, offset.Y);
    }

    /// <summary>
    /// Reports everything that can change how a parent's perspective shows an element: their sizes, the place of the
    /// element, its transform origin, another parent, and the perspective itself.
    /// </summary>
    private sealed class PerspectiveWatcher : IDisposable
    {
        private readonly StyledElement _element;
        private readonly Action _changed;
        private AvaloniaObject? _parent;

        public PerspectiveWatcher(StyledElement element, Action changed)
        {
            _element = element;
            _changed = changed;
            element.PropertyChanged += OnElementChanged;
            WatchParent(element.Parent);
        }

        public void Dispose()
        {
            _element.PropertyChanged -= OnElementChanged;
            WatchParent(null);
        }

        private void WatchParent(AvaloniaObject? parent)
        {
            _parent?.PropertyChanged -= OnParentChanged;
            _parent = parent;
            _parent?.PropertyChanged += OnParentChanged;
        }

        private void OnElementChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == StyledElement.ParentProperty)
            {
                WatchParent(_element.Parent);
                _changed();
            }
            else if (e.Property == Visual.BoundsProperty || e.Property == Visual.RenderTransformOriginProperty)
            {
                _changed();
            }
        }

        private void OnParentChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == PerspectiveProperty || e.Property == Visual.BoundsProperty)
            {
                _changed();
            }
        }
    }
}
