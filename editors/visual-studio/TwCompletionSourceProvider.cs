using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Editor;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion.Data;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;

namespace Tailwind.Avalonia.VisualStudio;

[Export(typeof(IAsyncCompletionSourceProvider))]
[Name("Tailwind.Avalonia class completion")]
[ContentType(AxamlFile.ContentType)]
internal sealed class TwCompletionSourceProvider : IAsyncCompletionSourceProvider
{
    private readonly ITextDocumentFactoryService _documents;
    private readonly IVsEditorAdaptersFactoryService _adapters;
    private readonly ColorSwatches _swatches;

    [ImportingConstructor]
    public TwCompletionSourceProvider(
        ITextDocumentFactoryService documents,
        IVsEditorAdaptersFactoryService adapters,
        IAsyncCompletionBroker broker,
        ColorSwatches swatches)
    {
        _documents = documents;
        _adapters = adapters;
        _swatches = swatches;
        broker.CompletionTriggered += HandleCompletionTriggered;
    }

    public IAsyncCompletionSource? GetOrCreate(ITextView textView) =>
        AxamlFile.IsOpenIn(textView, _documents)
            ? textView.Properties.GetOrCreateSingletonProperty(() => new TwCompletionSource(_swatches))
            : null;

    private void HandleCompletionTriggered(object sender, CompletionTriggeredEventArgs args)
    {
        if (AxamlFile.IsOpenIn(args.TextView, _documents) &&
            TwCompletionSource.FindContext(args.TextView.Caret.Position.BufferPosition) is not null &&
            _adapters.GetViewAdapter(args.TextView) is { } adapter)
        {
            TwKeyFilter.Attach(adapter, args.CompletionSession);
        }
    }
}
