using Avalonia;
using Avalonia.Controls;

namespace TailwindCSS.Avalonia.Sample.Docs;

/// <summary>
/// One titled block inside a docs page: heading, optional summary, then content.
/// </summary>
public partial class DocsSection : ContentControl
{
    /// <summary>
    /// Heading text for the block.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Heading { get; set; }

    /// <summary>
    /// Optional paragraph rendered under the heading; hidden when empty.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Summary { get; set; }
}
