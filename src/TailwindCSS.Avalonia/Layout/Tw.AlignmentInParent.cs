using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    private const string HorizontalAlignmentName = "HorizontalAlignment";
    private const string VerticalAlignmentName = "VerticalAlignment";

    /// <summary>
    /// What decides where an element goes in the space it gets: which margins are auto (not 0 on that side), and whether
    /// its size fills the space or follows its content.
    /// </summary>
    private readonly record struct SizeInParent(
        Thickness AutoMargins,
        bool FillsWidth,
        bool FillsHeight,
        bool FitsWidth,
        bool FitsHeight);

    /// <summary>
    /// Looks up a value that follows the layout, and keeps looking it up when the layout changes.
    /// </summary>
    private delegate double LayoutLookup(string propertyName, RelativeLength length);

    /// <summary>
    /// Adds the alignment for auto margins (mx-auto) and sizes that follow the content (w-fit).
    /// </summary>
    private static void AddAlignmentInParent(
        AvaloniaObject element,
        SizeInParent size,
        Dictionary<string, object> values,
        LayoutLookup measure)
    {
        var (margins, fillsWidth, fillsHeight, fitsWidth, fitsHeight) = size;

        if (margins == default && !fitsWidth && !fitsHeight)
        {
            return;
        }

        var parent = (element as Visual)?.GetVisualParent();
        var isFlexItem = parent is FlexPanel;
        var fromPanel = element.GetValue(AlignmentFromPanelProperty);
        var isInColumn = isFlexItem && measure(FlexAlignSelf, new RelativeLength(1, RelativeTo.FlexDirection)) == 1;

        // Between two auto margins, a block in CSS still fills its parent up to its largest width. A button does not, nor
        // does the child of a flex or grid container.
        var fillsBetweenMargins = fillsWidth || (!fitsWidth && parent is not (FlexPanel or Grid) && element is not (Button or ComboBox));

        // FlexPanel takes an alignment along its main axis for an auto margin, so w-fit must not set one there. Nothing
        // stretches in that direction anyway.
        if (margins.Left != 0 || margins.Right != 0)
        {
            values[HorizontalAlignmentName] =
                margins.Left == 0 ? HorizontalAlignment.Left
                : margins.Right == 0 ? HorizontalAlignment.Right
                : fillsBetweenMargins ? HorizontalAlignment.Stretch
                : HorizontalAlignment.Center;
            UseWholeLine(isCrossAxis: isInColumn);
        }
        else if (fitsWidth && fromPanel?.Horizontal is null or HorizontalAlignment.Stretch && (!isFlexItem || isInColumn) &&
            values.GetValueOrDefault(HorizontalAlignmentName) is null or HorizontalAlignment.Stretch)
        {
            values[HorizontalAlignmentName] = HorizontalAlignment.Left;
        }

        if (margins.Top != 0 || margins.Bottom != 0)
        {
            values[VerticalAlignmentName] =
                margins.Top == 0 ? VerticalAlignment.Top
                : margins.Bottom == 0 ? VerticalAlignment.Bottom
                : fillsHeight ? VerticalAlignment.Stretch
                : VerticalAlignment.Center;
            UseWholeLine(isCrossAxis: !isInColumn);
        }
        else if (fitsHeight && fromPanel?.Vertical is null or VerticalAlignment.Stretch && (!isFlexItem || !isInColumn) &&
            values.GetValueOrDefault(VerticalAlignmentName) is null or VerticalAlignment.Stretch)
        {
            values[VerticalAlignmentName] = VerticalAlignment.Top;
        }

        // Across the main axis, auto margins win over items-* and self-*. The element needs the whole line to move in.
        void UseWholeLine(bool isCrossAxis)
        {
            if (isFlexItem && isCrossAxis)
            {
                values[FlexAlignSelf] = FlexAlignItems.Stretch;
            }
        }
    }

    /// <summary>
    /// Whether the alignment that a class sets depends on the parent (see <see cref="AddAlignmentInParent"/>).
    /// </summary>
    private static bool AlignsInParent(ClassToken token) =>
        token.Utility is "container" or "absolute" or "sticky" ||
        (TryParseSpacingUtility(token.Utility, out var spacing) && spacing.IsAuto) ||
        (TryParseSizingUtility(token.Utility, out var sizing) && sizing.Fit);

    /// <summary>
    /// self-auto and its relatives leave the alignment to the parent, so they take back what earlier classes set.
    /// </summary>
    private static bool TryApplySelfAuto(string token, AvaloniaObject element, Dictionary<string, object> values)
    {
        if (token is not ("self-auto" or "justify-self-auto" or "place-self-auto"))
        {
            return false;
        }

        if (token != "justify-self-auto")
        {
            values.Remove(IsFlexItem(element) ? FlexAlignSelf : VerticalAlignmentName);
        }

        if (token != "self-auto" && !IsFlexItem(element))
        {
            values.Remove(HorizontalAlignmentName);
        }

        return true;
    }

    /// <summary>
    /// Fits a value to the element: the sides of a canvas to how it is drawn, and justify-* to a WrapPanel, which has a
    /// property of its own for it.
    /// </summary>
    private static KeywordAssignment ForElement(AvaloniaObject element, string token, KeywordAssignment assignment)
    {
        if (element is WrapPanel && token.StartsWith("justify-", StringComparison.Ordinal) &&
            assignment.Value is FlexJustifyContent justify)
        {
            WrapPanelItemsAlignment? alignment = justify switch
            {
                FlexJustifyContent.FlexStart => WrapPanelItemsAlignment.Start,
                FlexJustifyContent.Center => WrapPanelItemsAlignment.Center,
                FlexJustifyContent.FlexEnd => WrapPanelItemsAlignment.End,
                FlexJustifyContent.SpaceBetween => WrapPanelItemsAlignment.Justify,
                _ => null,
            };

            return alignment is { } value ? new KeywordAssignment("ItemsAlignment", value) : assignment;
        }

        return assignment with { PropertyName = OwnSideOf(element, assignment.PropertyName) };
    }

    private static bool IsInFlexColumn(Layoutable element) =>
        element.GetVisualParent() is FlexPanel { Direction: FlexDirection.Column or FlexDirection.ColumnReverse };
}
