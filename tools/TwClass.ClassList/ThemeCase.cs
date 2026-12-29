namespace TwClass.ClassList;

/// <summary>
/// A theme that both editor extensions are tested with.
/// </summary>
/// <param name="Text">The content of Tw.Theme.</param>
/// <param name="Classes">Which classes and variants to compare, as a regular expression, or null for none.</param>
internal sealed record ThemeCase(string Name, string Text, string? Classes);
