using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Utilities;

namespace TwClass.VisualStudio;

[Export(typeof(ITaggerProvider))]
[ContentType(AxamlFile.ContentType)]
[TagType(typeof(IErrorTag))]
internal sealed class ThemeErrorTaggerProvider : ITaggerProvider
{
    private readonly ITextDocumentFactoryService _documents;

    [ImportingConstructor]
    public ThemeErrorTaggerProvider(ITextDocumentFactoryService documents) => _documents = documents;

    public ITagger<T>? CreateTagger<T>(ITextBuffer buffer)
        where T : ITag =>
        AxamlFile.GetPath(buffer, _documents) is not null
            ? buffer.Properties.GetOrCreateSingletonProperty(() => new ThemeErrorTagger(buffer)) as ITagger<T>
            : null;
}
