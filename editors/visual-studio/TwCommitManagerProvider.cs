using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;

namespace Tailwind.Avalonia.VisualStudio;

[Export(typeof(IAsyncCompletionCommitManagerProvider))]
[Name("Tailwind.Avalonia class commit")]
[ContentType(AxamlFile.ContentType)]
internal sealed class TwCommitManagerProvider : IAsyncCompletionCommitManagerProvider
{
    private readonly ITextDocumentFactoryService _documents;
    private readonly IAsyncCompletionBroker _broker;

    [ImportingConstructor]
    public TwCommitManagerProvider(ITextDocumentFactoryService documents, IAsyncCompletionBroker broker)
    {
        _documents = documents;
        _broker = broker;
    }

    public IAsyncCompletionCommitManager? GetOrCreate(ITextView textView) =>
        AxamlFile.IsOpenIn(textView, _documents)
            ? textView.Properties.GetOrCreateSingletonProperty(() => new TwCommitManager(_broker))
            : null;
}
