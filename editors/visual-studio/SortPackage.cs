using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.ComponentModelHost;
using Microsoft.VisualStudio.Editor;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.TextManager.Interop;
using Task = System.Threading.Tasks.Task;

namespace TwClass.VisualStudio;

/// <summary>
/// The command that sorts classes, sorting when a file is saved, and the options. <see cref="SortPackageLoader"/> loads it
/// with the first AXAML file.
/// </summary>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[Guid(PackageId)]
[ProvideMenuResource("Menus.ctmenu", 1)]
[ProvideOptionPage(typeof(SortOptions), "TwClass", "Sorting", 0, 0, supportsAutomation: true)]
[ProvideOptionPage(typeof(SwatchOptions), "TwClass", "Color swatches", 0, 0, supportsAutomation: true)]
public sealed class SortPackage : AsyncPackage, IVsRunningDocTableEvents3
{
    /// <summary>
    /// The identifiers in SortPackage.vsct.
    /// </summary>
    public const string PackageId = "f0b5c1d4-6d3e-4d0b-9f38-2f1b8a7c5e61";
    private const string CommandSet = "8c0a7f2e-3b57-4c86-a1de-5b9f0d64c713";
    private const int SortClassesId = 0x0100;

    private IVsRunningDocumentTable? _documents;
    private uint _cookie;
    private IVsTextManager? _textManager;
    private IVsEditorAdaptersFactoryService? _adapters;
    private BufferSorter? _sorter;

    private SortOptions Options => (SortOptions)GetDialogPage(typeof(SortOptions));

    public int OnBeforeSave(uint docCookie)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (Options.SortsOnSave && FindView(docCookie) is { } view)
        {
            _sorter!.Sort(view, Options.MaxLength);
        }

        return VSConstants.S_OK;
    }

    public int OnAfterFirstDocumentLock(uint docCookie, uint dwRDTLockType, uint dwReadLocksRemaining, uint dwEditLocksRemaining) => VSConstants.S_OK;

    public int OnBeforeLastDocumentUnlock(uint docCookie, uint dwRDTLockType, uint dwReadLocksRemaining, uint dwEditLocksRemaining) => VSConstants.S_OK;

    public int OnAfterSave(uint docCookie) => VSConstants.S_OK;

    public int OnAfterAttributeChange(uint docCookie, uint grfAttribs) => VSConstants.S_OK;

    public int OnBeforeDocumentWindowShow(uint docCookie, int fFirstShow, IVsWindowFrame pFrame) => VSConstants.S_OK;

    public int OnAfterDocumentWindowHide(uint docCookie, IVsWindowFrame pFrame) => VSConstants.S_OK;

    public int OnAfterAttributeChangeEx(
        uint docCookie, uint grfAttribs, IVsHierarchy pHierOld, uint itemidOld, string pszMkDocumentOld, IVsHierarchy pHierNew, uint itemidNew, string pszMkDocumentNew) =>
        VSConstants.S_OK;

    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        // Reads the saved choice. Until then, the swatches are on.
        GetDialogPage(typeof(SwatchOptions));

        var components = (IComponentModel)(await GetServiceAsync(typeof(SComponentModel)))!;
        _adapters = components.GetService<IVsEditorAdaptersFactoryService>();
        _sorter = components.GetService<BufferSorter>();
        _textManager = (IVsTextManager)(await GetServiceAsync(typeof(SVsTextManager)))!;
        _documents = (IVsRunningDocumentTable)(await GetServiceAsync(typeof(SVsRunningDocumentTable)))!;
        ErrorHandler.ThrowOnFailure(_documents.AdviseRunningDocTableEvents(this, out _cookie));

        var command = new OleMenuCommand(HandleSort, new CommandID(new Guid(CommandSet), SortClassesId));
        command.BeforeQueryStatus += HandleQueryStatus;
        ((IMenuCommandService)(await GetServiceAsync(typeof(IMenuCommandService)))!).AddCommand(command);
    }

    protected override void Dispose(bool disposing)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (disposing && _cookie != 0)
        {
            _documents!.UnadviseRunningDocTableEvents(_cookie);
            _cookie = 0;
        }

        base.Dispose(disposing);
    }

    private void HandleQueryStatus(object sender, EventArgs args)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var command = (OleMenuCommand)sender;
        command.Visible = command.Enabled = FindActiveView() is not null;
    }

    private void HandleSort(object sender, EventArgs args)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (FindActiveView() is not { } view)
        {
            return;
        }

        var selection = view.Selection.StreamSelectionSpan.SnapshotSpan;
        _sorter!.Sort(view, Options.MaxLength, selection.IsEmpty ? null : selection.Span);
    }

    /// <summary>
    /// The editor that has the focus, when an AXAML file is open in it.
    /// </summary>
    private ITextView? FindActiveView()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return FindView(buffer: null, mustHaveFocus: true);
    }

    /// <summary>
    /// The editor of a document. Its options have the indentation, also when an .editorconfig sets it.
    /// </summary>
    private ITextView? FindView(uint document)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var data = IntPtr.Zero;

        try
        {
            return ErrorHandler.Succeeded(_documents!.GetDocumentInfo(document, out _, out _, out _, out _, out _, out _, out data)) && data != IntPtr.Zero &&
                Marshal.GetObjectForIUnknown(data) is IVsTextBuffer buffer
                    ? FindView(buffer, mustHaveFocus: false)
                    : null;
        }
        finally
        {
            if (data != IntPtr.Zero)
            {
                Marshal.Release(data);
            }
        }
    }

    private ITextView? FindView(IVsTextBuffer? buffer, bool mustHaveFocus)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        return ErrorHandler.Succeeded(_textManager!.GetActiveView(mustHaveFocus ? 1 : 0, buffer, out var active)) && active is not null &&
            _adapters!.GetWpfTextView(active) is { } view && _sorter!.CanSort(view)
                ? view
                : null;
    }
}
