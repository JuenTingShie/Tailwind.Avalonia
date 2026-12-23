using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion;
using Microsoft.VisualStudio.OLE.Interop;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.TextManager.Interop;

namespace Tailwind.Avalonia.VisualStudio;

/// <summary>
/// Sees the keys before every other extension while a class list is open.
/// </summary>
/// <remarks>
/// The Avalonia extensions based on the original AvaloniaVS take any open list for their own, and fail on Tab, Enter, a
/// space, a quote or a dot when the selected item is not theirs. So the list is committed or closed before they see the
/// key. The filter is added again for each list, because the last one added comes first.
/// </remarks>
internal sealed class TwKeyFilter : IOleCommandTarget
{
    private readonly IVsTextView _view;
    private readonly IAsyncCompletionSession _session;
    private IOleCommandTarget? _next;
    private bool _isHandlingKey;

    private TwKeyFilter(IVsTextView view, IAsyncCompletionSession session)
    {
        _view = view;
        _session = session;
    }

    public static void Attach(IVsTextView view, IAsyncCompletionSession session)
    {
        var filter = new TwKeyFilter(view, session);

        if (ErrorHandler.Succeeded(view.AddCommandFilter(filter, out filter._next)))
        {
            session.Dismissed += filter.HandleDismissed;
        }
    }

    public int QueryStatus(ref Guid group, uint count, OLECMD[] commands, IntPtr text)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return _next!.QueryStatus(ref group, count, commands, text);
    }

    public int Exec(ref Guid group, uint id, uint options, IntPtr input, IntPtr output)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        _isHandlingKey = true;

        try
        {
            return Handle(ref group, id, options, input, output);
        }
        finally
        {
            _isHandlingKey = false;

            if (_session.IsDismissed)
            {
                Remove();
            }
        }
    }

    private int Handle(ref Guid group, uint id, uint options, IntPtr input, IntPtr output)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (group == VSConstants.VSStd2K && !_session.IsDismissed)
        {
            switch ((VSConstants.VSStd2KCmdID)id)
            {
                case VSConstants.VSStd2KCmdID.TAB when TryCommit('\t'):
                case VSConstants.VSStd2KCmdID.RETURN when TryCommit('\n'):
                    return VSConstants.S_OK;

                case VSConstants.VSStd2KCmdID.TAB:
                case VSConstants.VSStd2KCmdID.RETURN:
                case VSConstants.VSStd2KCmdID.TYPECHAR when !ContinuesName((char)(ushort)Marshal.GetObjectForNativeVariant(input)):
                    // Typing the character then opens the next list, when one belongs there.
                    _session.Dismiss();
                    break;
            }
        }

        return _next!.Exec(ref group, id, options, input, output);
    }

    private static bool ContinuesName(char character) => char.IsLetterOrDigit(character) || character == '-';

    private bool TryCommit(char character)
    {
        var items = _session.GetComputedItems(CancellationToken.None);

        // Enter is a line break until something is typed that selects an item.
        if (items?.SelectedItem is null || (character == '\n' && (items.UsesSoftSelection || !HasTypedName())))
        {
            return false;
        }

        _session.Commit(character, CancellationToken.None);
        return true;
    }

    private bool HasTypedName() =>
        !_session.ApplicableToSpan.GetSpan(_session.TextView.TextSnapshot).IsEmpty;

    private void HandleDismissed(object sender, EventArgs args)
    {
        // Once removed, the filter can no longer pass on the key that closed the list.
        if (!_isHandlingKey)
        {
            Remove();
        }
    }

    private void Remove()
    {
        _session.Dismissed -= HandleDismissed;
        _view.RemoveCommandFilter(this);
    }
}
