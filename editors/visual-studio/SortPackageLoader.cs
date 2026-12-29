using System.ComponentModel.Composition;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;
using Task = System.Threading.Tasks.Task;

namespace TwClass.VisualStudio;

/// <summary>
/// Loads the package with the first AXAML file, so that it costs nothing in other projects.
/// </summary>
[Export(typeof(IWpfTextViewCreationListener))]
[ContentType(AxamlFile.ContentType)]
[TextViewRole(PredefinedTextViewRoles.Document)]
internal sealed class SortPackageLoader : IWpfTextViewCreationListener
{
    private readonly ITextDocumentFactoryService _documents;
    private bool _isLoaded;

    [ImportingConstructor]
    public SortPackageLoader(ITextDocumentFactoryService documents) => _documents = documents;

    public void TextViewCreated(IWpfTextView textView)
    {
        if (_isLoaded || !AxamlFile.IsOpenIn(textView, _documents))
        {
            return;
        }

        _isLoaded = true;

        LoadAsync().FileAndForget("twclass/load");
    }

    private static async Task LoadAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var package = new Guid(SortPackage.PackageId);

        if (await AsyncServiceProvider.GlobalProvider.GetServiceAsync(typeof(SVsShell)) is IVsShell7 shell)
        {
            await shell.LoadPackageAsync(ref package);
        }
    }
}
