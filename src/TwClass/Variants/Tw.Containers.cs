using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// Key that <see cref="FindKeywordProperty"/> resolves to Avalonia's attached Container.Sizing property.
    /// </summary>
    private const string ContainerSizingName = "Container.Sizing";

    /// <summary>
    /// Key that <see cref="FindKeywordProperty"/> resolves to Avalonia's attached Container.Name property.
    /// </summary>
    private const string ContainerNameName = "Container.Name";

    /// <summary>
    /// Parses @container, @container-size and @container-normal, which can end in a name: @container/main.
    /// </summary>
    private static bool TryParseContainerUtility(string token, out KeywordAssignment[] assignments)
    {
        assignments = [];
        var parts = token.Split('/', 2);
        ContainerSizing? sizing = parts[0] switch
        {
            "@container" => ContainerSizing.Width,
            "@container-size" => ContainerSizing.WidthAndHeight,
            "@container-normal" => ContainerSizing.Normal,
            _ => null,
        };

        var isArbitrary = TryUnwrapArbitrary(parts[^1], out var content);

        if (sizing is null || (parts.Length > 1 && !isArbitrary && !IsNamedValue(parts[1])))
        {
            return false;
        }

        assignments = parts.Length == 1
            ? [new KeywordAssignment(ContainerSizingName, sizing)]
            : [new KeywordAssignment(ContainerSizingName, sizing), new KeywordAssignment(ContainerNameName, isArbitrary ? content : parts[1])];
        return true;
    }

    /// <summary>
    /// The nearest element around this one that is a container for the direction, or null.
    /// </summary>
    /// <param name="element">
    /// The element inside the container.
    /// </param>
    /// <param name="name">
    /// The name of the container. Empty for any.
    /// </param>
    /// <param name="isHorizontal">
    /// Whether the width has to be known, or else the height.
    /// </param>
    private static Layoutable? FindContainer(StyledElement element, string name, bool isHorizontal)
    {
        for (var ancestor = element.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            // Avalonia makes every window a container by default. In CSS the page is one only when it asks for it.
            if (ancestor is Layoutable layoutable &&
                layoutable.IsSet(Container.SizingProperty) &&
                (Container.GetSizing(layoutable), isHorizontal) is
                    (ContainerSizing.WidthAndHeight, _) or (ContainerSizing.Width, true) or (ContainerSizing.Height, false) &&
                (name.Length == 0 || Container.GetName(layoutable) == name))
            {
                return layoutable;
            }
        }

        return null;
    }

    /// <summary>
    /// The space inside the padding and border of a container, or null when it is not known.
    /// </summary>
    /// <remarks>
    /// A container takes the space it is offered, whatever is in it. Where that has no limit, such as in a horizontal
    /// StackPanel, its size would depend on the content that asks for it.
    /// </remarks>
    private static double? SpaceInContainer(Layoutable container, bool isHorizontal)
    {
        var outer = container is TopLevel topLevel ? Along(topLevel.ClientSize, isHorizontal) : SpaceOf(container, isHorizontal);
        var space = outer -
            Along(container.GetValue(Decorator.PaddingProperty), isHorizontal) -
            Along(container.GetValue(Border.BorderThicknessProperty), isHorizontal);
        return double.IsFinite(space) ? Math.Max(space, 0) : null;
    }

    /// <summary>
    /// Follows the widths of the containers around an element.
    /// </summary>
    private sealed class ContainerWatcher : IDisposable
    {
        private readonly StyledElement _element;
        private readonly ConditionsChanged _changed;

        /// <summary>
        /// By the name of the container. The width is null while there is no such container or it has no size yet.
        /// </summary>
        private readonly Dictionary<string, double?> _widths;

        /// <summary>
        /// The element itself, or the one around it when it is not part of the layout, such as a Run.
        /// </summary>
        private Layoutable? _host;

        /// <param name="element">
        /// The element to look around.
        /// </param>
        /// <param name="names">
        /// The names of the containers that matter. Empty for the nearest one.
        /// </param>
        /// <param name="changed">
        /// Called when a width changed. The first width resets the element, which is only now laid out.
        /// </param>
        public ContainerWatcher(StyledElement element, IEnumerable<string> names, ConditionsChanged changed)
        {
            _element = element;
            _changed = changed;
            _widths = names.Distinct().ToDictionary(static name => name, static _ => (double?)null, StringComparer.Ordinal);
            Reset();
        }

        public double? WidthOf(string name) => _widths[name];

        /// <summary>
        /// Starts over after the element came to another place.
        /// </summary>
        public void Reset()
        {
            WatchLayout();
            Measure(out _);
        }

        public void Dispose() => _host?.LayoutUpdated -= OnLayoutUpdated;

        private void WatchLayout()
        {
            _host?.LayoutUpdated -= OnLayoutUpdated;
            var host = _element;

            while (host is not null and not Layoutable)
            {
                host = host.Parent;
            }

            _host = host as Layoutable;
            _host?.LayoutUpdated += OnLayoutUpdated;
        }

        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            if (!Measure(out var isFirst))
            {
                return;
            }

            // The other children of a grid follow at once, so that they get their cells once and not after each of them.
            GridPlacer.PlaceAfter(() =>
            {
                _changed(isFirst);

                foreach (var child in (_host?.GetVisualParent() as Grid)?.Children.ToArray() ?? [])
                {
                    child.GetValue(ElementStateProperty)?.FollowContainers();
                }
            });
        }

        /// <summary>
        /// Looks at the widths before the layout tells the element.
        /// </summary>
        public void Follow()
        {
            if (Measure(out var isFirst))
            {
                _changed(isFirst);
            }
        }

        private bool Measure(out bool isFirst)
        {
            isFirst = _widths.Values.All(static width => width is null);
            var isChanged = false;

            foreach (var name in _widths.Keys.ToArray())
            {
                var width = FindContainer(_element, name, isHorizontal: true) is { } container
                    ? SpaceInContainer(container, isHorizontal: true)
                    : null;
                isChanged |= width != _widths[name];
                _widths[name] = width;
            }

            return isChanged;
        }
    }
}
