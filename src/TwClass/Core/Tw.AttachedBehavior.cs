using Avalonia;
using Avalonia.VisualTree;

namespace TwClass;

public partial class Tw
{
    private static void HandleClassChanged(AvaloniaObject element, AvaloniaPropertyChangedEventArgs args)
    {
        UpdateMarkers(element);
        ApplyClasses(element);
    }

    private static void HandleFlowDirectionChanged(Visual visual, AvaloniaPropertyChangedEventArgs args)
    {
        ReapplyIfNeeded(visual);

        // Children that inherit the direction get their own event. One with its own direction does not, but its margin
        // lies in the coordinates of this element, which may have just been mirrored.
        foreach (var child in visual.GetVisualChildren())
        {
            if (child.IsSet(Visual.FlowDirectionProperty))
            {
                ReapplyIfNeeded(child);
            }
        }
    }

    private static void HandleAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (sender is Visual visual)
        {
            visual.GetValue(ElementStateProperty)?.OnAttached();
            visual.GetValue(ElementStateProperty)?.Rescale();
            visual.GetValue(ElementStateProperty)?.RefreshRelativeSizes();
            ReapplyIfNeeded(visual, isAttaching: true);
        }
    }

    private static void HandleDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs args) =>
        (sender as Visual)?.GetValue(ElementStateProperty)?.OnDetached();

    private static void ReapplyIfNeeded(Visual visual, bool isAttaching = false)
    {
        if (visual.GetValue(ElementStateProperty) is not { } state)
        {
            return;
        }

        var tokens = state.Tokens;

        // Styles that were applied on attach have the same priority as a variant's values and win when they come later.
        if (state.HasOtherSides || (isAttaching && (state.HasVariants || state.HasDrawnBorder || NeedsSelfAlignmentUpdate(visual, tokens) || tokens.Any(AlignsInParent))))
        {
            state.Update(UpdateReason.SurroundingsChanged);
        }
    }
    private static void EnsureAttachHandlerRegistered(Visual visual)
    {
        if (visual.GetValue(AttachHandlerRegisteredProperty))
        {
            return;
        }

        visual.AttachedToVisualTree += HandleAttachedToVisualTree;
        visual.DetachedFromVisualTree += HandleDetachedFromVisualTree;
        visual.SetValue(AttachHandlerRegisteredProperty, true);
    }

    /// <summary>
    /// The start of every class that has a left and a right, without the dash before the value: those for one side, and
    /// those that move, turn or paint something. Without a value, a border has its default width.
    /// </summary>
    private static readonly string[] SideUtilities = UtilityDescriptors.All
        .Where(static descriptor => IsSide(descriptor.Edge))
        .SelectMany(static descriptor => new[] { descriptor.Prefix, "scroll-" + descriptor.Prefix })
        .Concat(BorderWidthUtilityDescriptors.All
            .Where(static descriptor => IsSide(descriptor.Edge))
            .Select(static descriptor => descriptor.Prefix))
        .Concat(CornerRadiusUtilityDescriptors.All
            .Where(static descriptor => descriptor.Edge is not (CornerRadiusEdge.All or CornerRadiusEdge.Top or CornerRadiusEdge.Bottom))
            .Select(static descriptor => descriptor.Prefix))
        .Concat(["left", "right", "inset-s", "inset-e"])
        .Concat(["translate", "rotate", "skew", "transform", "origin", "animate", "object"])
        .Concat(["bg", "mask", "drop-shadow"])
        .Select(static prefix => prefix.TrimEnd('-'))
        .ToArray();

    private static bool IsSide(SpacingEdge edge) =>
        edge is SpacingEdge.Left or SpacingEdge.Right or SpacingEdge.Start or SpacingEdge.End;

    private static bool ContainsSideUtilities(ClassToken[] tokens)
    {
        foreach (var (_, token, _) in tokens)
        {
            var candidate = token.AsSpan(token.StartsWith('-') ? 1 : 0);

            foreach (var name in SideUtilities)
            {
                if (candidate.StartsWith(name, StringComparison.Ordinal) &&
                    (candidate.Length == name.Length || candidate[name.Length] == '-'))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
