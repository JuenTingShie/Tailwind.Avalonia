using Avalonia;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace Tailwind.Avalonia;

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
        TryStripPrefix(token, GroupMarker + "/", out _) ||
        TryStripPrefix(token, PeerMarker + "/", out _);

    private static bool HasMarker(AvaloniaObject element, string marker) =>
        element.GetValue(MarkersProperty) is { } markers && Array.IndexOf(markers, marker) >= 0;

    /// <summary>
    /// Parses group-hover, peer-checked and the forms with a name, such as group-hover/item.
    /// </summary>
    private static bool TryParseRelation(string variant, string marker, ConditionKind kind, out Condition condition)
    {
        condition = default;

        if (!TryStripPrefix(variant, marker + "-", out var rest))
        {
            return false;
        }

        var nameStart = rest.IndexOf('/');
        var stateName = nameStart < 0 ? rest : rest[..nameStart];
        var name = nameStart < 0 ? string.Empty : rest[nameStart..];

        // A slash without a name is not valid.
        if (!StateVariants.TryGetValue(stateName, out var state) || name.Length == 1)
        {
            return false;
        }

        condition = new Condition(kind, state, Marker: marker + name);
        return true;
    }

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
        var related = logical.GetLogicalDescendants()
            .Concat(logical.LogicalParent?.LogicalChildren ?? Enumerable.Empty<ILogical>())
            .OfType<AvaloniaObject>()
            .Concat(element is Visual visual ? visual.GetVisualDescendants() : []);

        foreach (var other in related.ToArray())
        {
            other.GetValue(ElementStateProperty)?.RefreshRelatives();
        }
    }
}
