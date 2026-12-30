using System;
using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Metadata;

namespace TwClass.Sample.Docs;

/// <summary>
/// A small table in the text of a page: a name in each row, and what there is to say about it.
/// </summary>
public partial class DocsTable : ContentControl
{
    [GeneratedStyledProperty]
    public partial string? NameHeading { get; set; }

    [GeneratedStyledProperty]
    public partial string? TextHeading { get; set; }

    [Content]
    public List<DocsTableRow> Rows { get; } = [];

    protected override Type StyleKeyOverride => typeof(ContentControl);

    protected override void OnInitialized()
    {
        base.OnInitialized();

        var rows = new StackPanel
        {
            Children = { new Border { Classes = { "docs-referenceHeader" }, Child = Columns(Heading(NameHeading), Heading(TextHeading)) } },
        };

        foreach (var row in Rows)
        {
            rows.Children.Add(new Border
            {
                Classes = { "docs-referenceRow" },
                Child = Columns(
                    new TextBlock { Classes = { "docs-tableClass" }, Text = row.Title, LineHeight = 23 },
                    new TextBlock { Classes = { "docs-noteBody" }, Text = row.Text }),
            });
        }

        Content = new Border { Classes = { "docs-surface" }, Child = new Border { Classes = { "docs-surfaceClip" }, Child = rows } };
    }

    private static TextBlock Heading(string? text) => new() { Classes = { "docs-referenceHeading" }, Text = text };

    // The names are of about the same length, so a fixed column lines up the rows and also leaves room on a phone.
    private static Grid Columns(TextBlock name, TextBlock text)
    {
        name.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(text, 1);
        return new Grid { ColumnDefinitions = new ColumnDefinitions("96,*"), ColumnSpacing = 16, Children = { name, text } };
    }
}

public sealed class DocsTableRow
{
    /// <summary>
    /// The name in the first column. The search finds the page by it.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;
}
