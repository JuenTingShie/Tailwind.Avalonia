namespace TwClass.ClassList;

/// <summary>
/// A theme and classes with variables that the build check and both editor extensions are tested with.
/// </summary>
/// <param name="Theme">The content of Tw.Theme.</param>
/// <param name="Classes">The content of Tw.Class.</param>
internal sealed record ProblemCase(string Name, string Theme, string Classes);
