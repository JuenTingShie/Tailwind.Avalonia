using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;

namespace TwClass.VisualStudio;

/// <summary>
/// Which editors this extension takes part in.
/// </summary>
internal static class AxamlFile
{
    /// <summary>
    /// The content type to export for. The one of .axaml files depends on which Avalonia extension is installed, so the
    /// parts export for its base type and look at the file name.
    /// </summary>
    public const string ContentType = "code";

    public static bool IsOpenIn(ITextView view, ITextDocumentFactoryService documents) =>
        GetPath(view.TextDataModel.DocumentBuffer, documents) is not null;

    /// <summary>
    /// The path of an AXAML file, or null for every other file.
    /// </summary>
    public static string? GetPath(ITextBuffer buffer, ITextDocumentFactoryService documents) =>
        documents.TryGetTextDocument(buffer, out var document) &&
        document.FilePath?.EndsWith(".axaml", StringComparison.OrdinalIgnoreCase) == true
            ? document.FilePath
            : null;
}
