using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion.Data;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;

namespace TwClass.VisualStudio;

/// <summary>
/// Opens the next list after a variant or the name of a theme variable is chosen. <see cref="TwKeyFilter"/> decides which keys choose an item.
/// </summary>
internal sealed class TwCommitManager : IAsyncCompletionCommitManager
{
    private readonly IAsyncCompletionBroker _broker;

    public TwCommitManager(IAsyncCompletionBroker broker) => _broker = broker;

    public IEnumerable<char> PotentialCommitCharacters => [];

    public bool ShouldCommitCompletion(IAsyncCompletionSession session, SnapshotPoint location, char typedChar, CancellationToken token) =>
        false;

    public CommitResult TryCommit(
        IAsyncCompletionSession session, ITextBuffer buffer, CompletionItem item, char typedChar, CancellationToken token)
    {
        if (item.Source is not TwCompletionSource || !TwCompletionSource.IsOpen(item))
        {
            return CommitResult.Unhandled;
        }

        // A variant needs a class after it, and a name needs a value, so the list of those opens right away.
        buffer.Replace(session.ApplicableToSpan.GetSpan(buffer.CurrentSnapshot), item.InsertText);
#pragma warning disable VSSDK007 // Nothing has to wait for the next list, and FileAndForget reports a failure.
        ThreadHelper.JoinableTaskFactory.RunAsync(() => OpenNextListAsync(session.TextView)).FileAndForget("tw-class/open-list");
#pragma warning restore VSSDK007
        return CommitResult.Handled;
    }

    private async Task OpenNextListAsync(ITextView view)
    {
        // The current list closes after TryCommit returns.
        await Task.Yield();
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        if (view.IsClosed)
        {
            return;
        }

        var caret = view.Caret.Position.BufferPosition;
        var trigger = new CompletionTrigger(CompletionTriggerReason.Invoke, caret.Snapshot);
        _broker.TriggerCompletion(view, trigger, caret, CancellationToken.None)?.OpenOrUpdate(trigger, caret, CancellationToken.None);
    }
}
