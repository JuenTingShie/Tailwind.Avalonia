using Avalonia;
using Avalonia.VisualTree;

namespace Tailwind.Avalonia;

public partial class Tw
{
    private static void HandleClassChanged(AvaloniaObject element, AvaloniaPropertyChangedEventArgs args)
    {
        if (element is Visual visual)
        {
            EnsureAttachHandlerRegistered(visual);
        }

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
            visual.GetValue(ElementStateProperty)?.RescaleShadow();
            visual.GetValue(ElementStateProperty)?.RefreshRelativeSizes();
            ReapplyIfNeeded(visual, isAttaching: true);
        }
    }

    private static void HandleDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs args) =>
        (sender as Visual)?.GetValue(ElementStateProperty)?.ForgetTopLevel();

    private static void ReapplyIfNeeded(Visual visual, bool isAttaching = false)
    {
        if (visual.GetValue(ElementStateProperty) is not { } state)
        {
            return;
        }

        var tokens = ParseClassList(GetClass(visual));

        // Styles that were applied on attach have the same priority as a variant's values and win when they come later.
        if (ContainsLogicalUtilities(tokens) || (isAttaching && (state.HasVariants || NeedsSelfAlignmentUpdate(visual, tokens) || tokens.Any(AlignsInParent))))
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

    private static readonly string[] LogicalUtilityPrefixes = UtilityDescriptors.All
        .Where(descriptor => descriptor.Edge is SpacingEdge.Start or SpacingEdge.End)
        .Select(descriptor => descriptor.Prefix)
        .Concat(["inset-s-", "inset-e-"])
        .ToArray();

    private static bool ContainsLogicalUtilities(ClassToken[] tokens)
    {
        foreach (var (_, token, _) in tokens)
        {
            var candidate = token.StartsWith("-", StringComparison.Ordinal) ? token[1..] : token;

            if (LogicalUtilityPrefixes.Any(prefix => candidate.StartsWith(prefix, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }
}
