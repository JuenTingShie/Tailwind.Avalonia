using System;
using System.Runtime.InteropServices.JavaScript;

namespace Tailwind.Avalonia.Sample.Browser;

/// <summary>
/// Keeps the address bar and the page in step: every page has a link such as <c>#layout/flex-items</c>. A hash
/// never reaches the server, so the links also work on GitHub Pages.
/// </summary>
internal static partial class PageLinks
{
    /// <summary>
    /// The page the address bar names, or an empty string.
    /// </summary>
    public static string Current =>
        JSHost.GlobalThis.GetPropertyAsJSObject("location")?.GetPropertyAsString("hash")?.TrimStart('#') ?? string.Empty;

    public static void Connect(SampleShell shell)
    {
        shell.PageOpened += static address =>
        {
            if (address != Current)
            {
                PushState(null, string.Empty, "#" + address);
            }
        };

        // Also raised when somebody edits the hash by hand.
        AddEventListener("popstate", () => shell.Open(Current));
    }

    [JSImport("globalThis.history.pushState")]
    private static partial void PushState(JSObject? state, string unused, string url);

    [JSImport("globalThis.addEventListener")]
    private static partial void AddEventListener(string type, [JSMarshalAs<JSType.Function>] Action listener);
}
