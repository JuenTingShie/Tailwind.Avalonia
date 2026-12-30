using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;

namespace TwClass.VisualStudio;

[Export(typeof(ITaggerProvider))]
[Export(typeof(IWpfTextViewCreationListener))]
[ContentType(AxamlFile.ContentType)]
[TextViewRole(PredefinedTextViewRoles.Document)]
[TagType(typeof(IErrorTag))]
internal sealed class ClassErrorTaggerProvider : ITaggerProvider, IWpfTextViewCreationListener
{
    private readonly ITextDocumentFactoryService _documents;

    [ImportingConstructor]
    public ClassErrorTaggerProvider(ITextDocumentFactoryService documents) => _documents = documents;

    /// <summary>
    /// Checks the classes again when the user comes back to an editor, because the theme can have changed in another file.
    /// </summary>
    public void TextViewCreated(IWpfTextView textView) => textView.GotAggregateFocus += static (sender, _) =>
    {
        if (((IWpfTextView)sender).TextBuffer.Properties.TryGetProperty<ClassErrorTagger>(typeof(ClassErrorTagger), out var tagger))
        {
            tagger.Check();
        }
    };

    public ITagger<T>? CreateTagger<T>(ITextBuffer buffer)
        where T : ITag =>
        AxamlFile.GetPath(buffer, _documents) is { } path
            ? buffer.Properties.GetOrCreateSingletonProperty(() => new ClassErrorTagger(buffer, path)) as ITagger<T>
            : null;
}
