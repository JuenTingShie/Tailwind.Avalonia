using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    private static readonly string[] CanvasSides = ["Canvas.Left", "Canvas.Top", "Canvas.Right", "Canvas.Bottom"];

    /// <summary>
    /// Whether the children of a panel lie on top of each other, so that one can be placed without moving the others.
    /// </summary>
    private static bool CanPlaceAbsolutely(Visual? parent) => parent is Grid || parent?.GetType() == typeof(Panel);

    /// <summary>
    /// Places an element with the class absolute in the Panel or Grid around it. The result is added to its margin.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="size">What the other classes say about its place.</param>
    /// <param name="isWidthKnown">Whether it has a width of its own, so that it does not stretch between two sides.</param>
    /// <param name="isHeightKnown">Whether it has a height of its own.</param>
    /// <param name="values">Has the offsets, and gets the alignment.</param>
    /// <param name="isRelative">Whether an offset is a part of the parent.</param>
    private static Thickness AddAbsolutePlacement(
        Layoutable element,
        SizeInParent size,
        bool isWidthKnown,
        bool isHeightKnown,
        Dictionary<string, object> values,
        Predicate<string> isRelative)
    {
        var parent = (Panel)element.GetVisualParent()!;
        var margins = size.AutoMargins;

        var (left, right) = Place(
            "Canvas.Left", "Canvas.Right", parent.Bounds.Width, isWidthKnown || size.FitsWidth, size.FillsWidth,
            margins.Left != 0 || margins.Right != 0, HorizontalAlignmentName, HorizontalAlignment.Left, HorizontalAlignment.Right, HorizontalAlignment.Stretch);
        var (top, bottom) = Place(
            "Canvas.Top", "Canvas.Bottom", parent.Bounds.Height, isHeightKnown || size.FitsHeight, size.FillsHeight,
            margins.Top != 0 || margins.Bottom != 0, VerticalAlignmentName, VerticalAlignment.Top, VerticalAlignment.Bottom, VerticalAlignment.Stretch);

        if (parent is Grid)
        {
            UseWholeGrid(GridColumn, GridColumnSpan, Grid.ColumnProperty);
            UseWholeGrid(GridRow, GridRowSpan, Grid.RowProperty);
        }

        return new Thickness(left, top, right, bottom);

        (double Start, double End) Place(
            string startName, string endName, double space, bool isSizeKnown, bool fills,
            bool hasAutoMargin, string alignmentName, object atStart, object atEnd, object stretched)
        {
            var start = OffsetOf(startName);
            var end = OffsetOf(endName);

            // Two parts that leave no space would make the parent larger with every layout.
            if (start + end >= space && isRelative(startName) && isRelative(endName))
            {
                end = null;
            }

            if (start is { } fromStart && end is { } fromEnd)
            {
                // Between two sides, auto margins move an element that has a size, and CSS goes by the first side without.
                if (!isSizeKnown)
                {
                    values[alignmentName] = stretched;
                }
                else if (!hasAutoMargin)
                {
                    values[alignmentName] = atStart;
                }

                return (fromStart, fromEnd);
            }

            if ((start ?? end) is not { } offset)
            {
                values.TryAdd(alignmentName, atStart);
                return default;
            }

            values[alignmentName] = fills ? stretched : start is null ? atEnd : atStart;

            // The margin on the other side keeps an offset that follows the parent from making the parent larger.
            var opposite = isRelative(start is null ? endName : startName) && !fills ? -offset : 0;
            return start is null ? (opposite, offset) : (offset, opposite);
        }

        double? OffsetOf(string name) => values.GetValueOrDefault(name) is double offset && double.IsFinite(offset) ? offset : null;

        // Without a cell of its own, an absolute element in CSS belongs to the grid and not to the first cell.
        void UseWholeGrid(string trackName, string spanName, AttachedProperty<int> track)
        {
            var hasOwnTrack = HasOwnTrack(element, track) && element.GetValue(ElementStateProperty)?.HasApplied(trackName) != true;

            if (!hasOwnTrack && !values.ContainsKey(trackName))
            {
                values.TryAdd(spanName, int.MaxValue);
            }
        }
    }
}
