using System.ComponentModel;
using Microsoft.VisualStudio.Shell;

namespace TwClass.VisualStudio;

/// <summary>
/// Tools > Options > TwClass > Color swatches.
/// </summary>
public sealed class SwatchOptions : DialogPage
{
    /// <summary>
    /// Occurs when the user turns the swatches on or off.
    /// </summary>
    internal static event EventHandler? Changed;

    /// <summary>
    /// Whether the editors show swatches. The editor parts have no access to the page.
    /// </summary>
    internal static bool AreShown { get; private set; } = true;

    [Category("Color swatches")]
    [DisplayName("Show in the text")]
    [Description("Shows a square before each color in tw:Tw.Class and tw:Tw.Theme. The completion list always has them.")]
    [DefaultValue(true)]
    public bool ShowsInText { get; set; } = true;

    public override void LoadSettingsFromStorage()
    {
        base.LoadSettingsFromStorage();
        Publish();
    }

    public override void SaveSettingsToStorage()
    {
        base.SaveSettingsToStorage();
        Publish();
    }

    private void Publish()
    {
        if (AreShown != ShowsInText)
        {
            AreShown = ShowsInText;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
