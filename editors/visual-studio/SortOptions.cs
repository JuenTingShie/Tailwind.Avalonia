using System.ComponentModel;
using Microsoft.VisualStudio.Shell;

namespace TwClass.VisualStudio;

/// <summary>
/// Tools > Options > TwClass > Sorting.
/// </summary>
public sealed class SortOptions : DialogPage
{
    private int _maxLength = 100;

    [Category("Sorting")]
    [DisplayName("Sort when saving")]
    [Description("Sorts the classes in tw:Tw.Class each time an AXAML file is saved.")]
    [DefaultValue(false)]
    public bool SortsOnSave { get; set; }

    [Category("Sorting")]
    [DisplayName("Longest line")]
    [Description("Longer lists get a line for each variant (hover:, dark:). 0 always keeps all classes on one line.")]
    [DefaultValue(100)]
    public int MaxLength
    {
        get => _maxLength;
        set => _maxLength = Math.Max(value, 0);
    }
}
