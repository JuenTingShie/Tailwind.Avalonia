using System.ComponentModel.Composition;
using System.Threading;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;

namespace TwClass.VisualStudio;

/// <summary>
/// Sorts the classes in an open AXAML file.
/// </summary>
[Export]
internal sealed class BufferSorter
{
    private readonly ITextDocumentFactoryService _documents;

    [ImportingConstructor]
    public BufferSorter(ITextDocumentFactoryService documents) => _documents = documents;

    public bool CanSort(ITextView view) => AxamlFile.IsOpenIn(view, _documents);

    /// <summary>
    /// Sorts the whole file, or the classes that touch a selection. One undo takes all of it back.
    /// </summary>
    public void Sort(ITextView view, int maxLength, Span? selection = null)
    {
        var buffer = view.TextDataModel.DocumentBuffer;

        if (AxamlFile.GetPath(buffer, _documents) is not { } path)
        {
            return;
        }

        var snapshot = buffer.CurrentSnapshot;
        var axaml = snapshot.GetText();
        var (theme, _, _) = ThemeFiles.Shared.Find(path, axaml, CancellationToken.None);
        var options = view.Options;
        var indent = options.GetOptionValue(DefaultOptions.ConvertTabsToSpacesOptionId)
            ? new string(' ', options.GetOptionValue(DefaultOptions.IndentSizeOptionId))
            : "\t";
        var lineBreak = snapshot.GetLineFromLineNumber(0).GetLineBreakText() is { Length: > 0 } first
            ? first
            : options.GetOptionValue(DefaultOptions.NewLineCharacterOptionId);
        var range = selection is { } span ? (span.Start, span.End) : ((int, int)?)null;
        var changes = ClassSorter.Sort(axaml, theme, maxLength, indent, lineBreak, range);

        if (changes.Count == 0)
        {
            return;
        }

        using var edit = buffer.CreateEdit();

        foreach (var (start, length, text) in changes)
        {
            edit.Replace(start, length, text);
        }

        edit.Apply();
    }
}
