namespace TwClass.VisualStudio;

/// <summary>
/// Something that can stand at the caret: a class name, a variant with its colon, or a part of a theme.
/// </summary>
internal sealed class Suggestion
{
    public Suggestion(string text, string detail, string? color, bool isVariant = false, bool isOpen = false)
    {
        Text = text;
        Detail = detail;
        Color = color;
        IsVariant = isVariant;
        IsOpen = isVariant || isOpen;
    }

    public string Text { get; }

    /// <summary>
    /// The Avalonia properties the class sets. Empty when the class only works together with others.
    /// </summary>
    public string Detail { get; }

    /// <summary>
    /// The color of a color class, as #rrggbb or #rrggbbaa.
    /// </summary>
    public string? Color { get; }

    public bool IsVariant { get; }

    /// <summary>
    /// Whether something else has to follow, so that the next list opens.
    /// </summary>
    public bool IsOpen { get; }
}
