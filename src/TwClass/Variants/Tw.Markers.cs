using Avalonia;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The class that group-* variants look for on the elements around their own.
    /// </summary>
    private const string GroupMarker = "group";

    /// <summary>
    /// The class that peer-* variants look for on the siblings before their own element.
    /// </summary>
    private const string PeerMarker = "peer";

    /// <summary>
    /// The markers in the class list of an element, or null when it has none.
    /// </summary>
    private static readonly AttachedProperty<string[]?> MarkersProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, string[]?>("Markers");

    /// <summary>
    /// Whether a class sets nothing itself and only marks the element for others: group, peer, group/item, peer/item.
    /// </summary>
    private static bool IsMarker(string token) =>
        token is GroupMarker or PeerMarker ||
        ((TryStripPrefix(token, GroupMarker + "/", out var name) || TryStripPrefix(token, PeerMarker + "/", out name)) && IsNamedValue(name));

    private static bool HasMarker(AvaloniaObject element, string marker) =>
        element.GetValue(MarkersProperty) is { } markers && Array.IndexOf(markers, marker) >= 0;

    /// <summary>
    /// Keeps the markers of an element in line with its class list, and tells the elements that may look for them.
    /// </summary>
    private static void UpdateMarkers(AvaloniaObject element)
    {
        var before = element.GetValue(MarkersProperty) ?? [];
        var after = (GetClass(element) ?? string.Empty)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Where(IsMarker)
            .ToArray();

        if (before.SequenceEqual(after))
        {
            return;
        }

        element.SetValue(MarkersProperty, after.Length == 0 ? null : after);

        if (element is not ILogical logical)
        {
            return;
        }

        // The content of a popup is only in the logical tree, and the parts of a template only in the visual one.
        // What is inside a sibling can look at this element through peer-hover:*:underline.
        var related = logical.GetLogicalDescendants()
            .Concat(logical.LogicalParent?.GetLogicalDescendants() ?? [])
            .OfType<AvaloniaObject>()
            .Concat(element is Visual visual ? visual.GetVisualDescendants() : []);

        foreach (var other in related.ToArray())
        {
            other.GetValue(ElementStateProperty)?.RefreshRelatives();
        }
    }
}
