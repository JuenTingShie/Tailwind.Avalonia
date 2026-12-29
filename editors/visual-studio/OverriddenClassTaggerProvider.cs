using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;

namespace TwClass.VisualStudio;

[Export(typeof(ITaggerProvider))]
[ContentType(AxamlFile.ContentType)]
[TagType(typeof(IErrorTag))]
internal sealed class OverriddenClassTaggerProvider : ITaggerProvider
{
    private readonly ITextDocumentFactoryService _documents;

    [ImportingConstructor]
    public OverriddenClassTaggerProvider(ITextDocumentFactoryService documents) => _documents = documents;

    public ITagger<T>? CreateTagger<T>(ITextBuffer buffer)
        where T : ITag =>
        AxamlFile.GetPath(buffer, _documents) is { } path
            ? buffer.Properties.GetOrCreateSingletonProperty(() => new OverriddenClassTagger(buffer, path)) as ITagger<T>
            : null;
}
