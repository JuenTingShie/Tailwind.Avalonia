using System.Globalization;

using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Tailwind.Avalonia.Sample.Docs;

/// <summary>
/// Scrollable filler made of numbered tiles, so a reader sees where the content is cut off and that it moves.
/// </summary>
public class NumberedTiles : UniformGrid, IDocsSnippetElement
{
    private const int TileColumns = 4;
    private const int TileRows = 4;

    public string SnippetTypeName => "UniformGrid";

    public NumberedTiles()
    {
        Columns = TileColumns;
        Rows = TileRows;

        for (var number = 1; number <= TileColumns * TileRows; number++)
        {
            var tile = new Border
            {
                Child = new DocsChip { OnColor = true, Text = number.ToString(CultureInfo.InvariantCulture) },
            };
            Tw.SetClass(tile, "m-1 rounded-md bg-sky-300");
            Children.Add(tile);
        }
    }
}
