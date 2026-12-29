namespace TwClass.ClassList;

/// <summary>
/// The classes and variants that Tailwind CSS itself knows, and the name and value of each variable of its default theme.
/// Written by editors/class-list/candidates.mjs.
/// </summary>
internal sealed record Candidates(string Tailwind, string[][] Theme, string[] Variants, string[] Classes);
