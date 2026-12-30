using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;

namespace TwClass.VisualStudio;

[Export(typeof(IViewTaggerProvider))]
[ContentType(AxamlFile.ContentType)]
[TextViewRole(PredefinedTextViewRoles.Document)]
[TagType(typeof(IntraTextAdornmentTag))]
internal sealed class ColorSwatchTaggerProvider : IViewTaggerProvider
{
    private readonly ITextDocumentFactoryService _documents;

    [ImportingConstructor]
    public ColorSwatchTaggerProvider(ITextDocumentFactoryService documents) => _documents = documents;

    public ITagger<T>? CreateTagger<T>(ITextView textView, ITextBuffer buffer)
        where T : ITag =>
        textView is IWpfTextView view && buffer == view.TextBuffer && AxamlFile.GetPath(buffer, _documents) is { } path
            ? view.Properties.GetOrCreateSingletonProperty(() => new ColorSwatchTagger(view, buffer, path)) as ITagger<T>
            : null;
}
