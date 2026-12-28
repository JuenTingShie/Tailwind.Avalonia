using System;
using System.Collections.Generic;
using System.Linq;

using Avalonia;
using Avalonia.Collections;
using Avalonia.Metadata;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia.Sample.Docs;

/// <summary>
/// Class-to-AXAML reference table with built-in row collapsing. Every docs page
/// used to carry its own presenter plus a click handler for this; the control
/// now owns both.
/// </summary>
public partial class DocsUtilityTable : TemplatedControl
{
    private bool _isExpanded;
    private Button? _toggleButton;

    static DocsUtilityTable()
    {
        CollapsedRowCountProperty.Changed.AddClassHandler<DocsUtilityTable>((table, _) => table.Refresh());
    }

    /// <summary>
    /// Initializes the table and re-slices it whenever rows are added in AXAML.
    /// </summary>
    public DocsUtilityTable()
    {
        Rows.CollectionChanged += (_, _) => Refresh();
    }

    /// <summary>
    /// Full row set for the utility family, declared as AXAML children.
    /// </summary>
    [Content]
    public AvaloniaList<UtilityReferenceRow> Rows { get; } = [];

    /// <summary>
    /// How many rows stay visible before the reader opts into the rest.
    /// </summary>
    [GeneratedStyledProperty(DefaultValue = 5)]
    public partial int CollapsedRowCount { get; set; }

    /// <summary>
    /// Rows the template currently renders.
    /// </summary>
    [GeneratedDirectProperty]
    public partial IReadOnlyList<UtilityReferenceRow> VisibleRows { get; private set; } = [];

    /// <summary>
    /// Text on the expand/collapse control, phrased with the real row count.
    /// </summary>
    [GeneratedDirectProperty]
    public partial string ToggleLabel { get; private set; } = string.Empty;

    /// <summary>
    /// False when every row already fits, which hides the toggle entirely.
    /// </summary>
    [GeneratedDirectProperty]
    public partial bool CanToggle { get; private set; }

    /// <summary>
    /// Below this width the class and its styles stack instead of sitting in two columns.
    /// </summary>
    public const double StackBelowWidth = 560;

    /// <summary>
    /// Part of the table's width that the class column takes when the two sit side by side.
    /// </summary>
    private const double ClassColumnShare = 0.35;

    protected override Size MeasureOverride(Size availableSize)
    {
        var stacked = availableSize.Width < StackBelowWidth;
        PseudoClasses.Set(":stacked", stacked);
        var size = base.MeasureOverride(availableSize);

        // Template styles do not reach the rows, which come from a DataTemplate, so the class cell is
        // docked here: left beside its styles in one shared column, or on top of them when stacked.
        var dock = stacked ? Dock.Top : Dock.Left;
        var width = stacked ? double.NaN : Math.Round(availableSize.Width * ClassColumnShare);
        var margin = stacked ? new Thickness(0, 0, 0, 4) : new Thickness(0, 0, 24, 0);
        var changed = false;

        foreach (var cell in this.GetVisualDescendants().OfType<TextBlock>())
        {
            if ((cell.Classes.Contains("docs-tableClass") || cell.Classes.Contains("docs-referenceClassHeading")) &&
                (DockPanel.GetDock(cell) != dock || cell.Margin != margin || !cell.Width.Equals(width)))
            {
                DockPanel.SetDock(cell, dock);
                cell.Margin = margin;
                cell.Width = width;
                changed = true;
            }
        }

        return changed ? base.MeasureOverride(availableSize) : size;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _toggleButton?.Click -= ToggleClicked;

        _toggleButton = e.NameScope.Find<Button>("PART_ToggleButton");

        _toggleButton?.Click += ToggleClicked;

        Refresh();
    }

    private void ToggleClicked(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        _isExpanded = !_isExpanded;
        Refresh();
    }

    // Recompute the rendered slice, the toggle label, and whether a toggle is warranted.
    private void Refresh()
    {
        IReadOnlyList<UtilityReferenceRow> allRows = Rows;
        var collapsedCount = CollapsedRowCount < 0 ? 0 : CollapsedRowCount;
        var isCollapsible = allRows.Count > collapsedCount;

        CanToggle = isCollapsible;

        if (!isCollapsible)
        {
            _isExpanded = false;
        }

        VisibleRows = _isExpanded || !isCollapsible
            ? allRows
            : allRows.Take(collapsedCount).ToArray();

        ToggleLabel = _isExpanded
            ? "Show fewer"
            : $"Show all {allRows.Count} classes";

        PseudoClasses.Set(":expanded", _isExpanded);
    }
}
