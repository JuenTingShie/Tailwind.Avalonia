using System;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;

namespace Tailwind.Avalonia.VisualStudio;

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
        documents.TryGetTextDocument(view.TextDataModel.DocumentBuffer, out var document) &&
        document.FilePath?.EndsWith(".axaml", StringComparison.OrdinalIgnoreCase) == true;
}
