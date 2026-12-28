using Avalonia;
using Avalonia.Controls;

namespace TailwindCSS.Avalonia.Sample.Docs;

/// <summary>
/// Callout box used for support notes. Tone comes from a style class:
/// no class for neutral, <c>supported</c> for the implemented-here banner,
/// <c>gap</c> for Tailwind classes that do not work here.
/// </summary>
public partial class DocsNote : ContentControl
{
    /// <summary>
    /// Headline for the callout.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Text shown under the title, one paragraph per line; hidden when empty. Richer
    /// callouts put their markup in <see cref="ContentControl.Content"/> instead.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Body { get; set; }
}
