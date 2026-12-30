namespace TwClass.VisualStudio;

/// <summary>
/// The class around the name of a theme variable, without its variants.
/// </summary>
internal sealed class VariablePlace
{
    public VariablePlace(string before, string closing, string rest)
    {
        Before = before;
        Closing = closing;
        Rest = rest;
    }

    /// <summary>
    /// What stands before the name: bg-( or shadow-[0_0_4px_var(.
    /// </summary>
    public string Before { get; }

    /// <summary>
    /// The brackets that are still missing after the name.
    /// </summary>
    public string Closing { get; }

    /// <summary>
    /// What stands after the name when the class is complete, with the brackets that are missing now.
    /// </summary>
    public string Rest { get; }
}
