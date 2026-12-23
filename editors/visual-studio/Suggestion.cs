namespace Tailwind.Avalonia.VisualStudio;

/// <summary>
/// Something that can stand at the caret: a class name, or a variant with its colon.
/// </summary>
internal sealed class Suggestion
{
    public Suggestion(string text, string detail, string? color, bool isVariant)
    {
        Text = text;
        Detail = detail;
        Color = color;
        IsVariant = isVariant;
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
}
