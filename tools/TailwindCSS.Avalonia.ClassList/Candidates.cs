namespace TailwindCSS.Avalonia.ClassList;

/// <summary>
/// The classes and variants that Tailwind CSS itself knows, written by editors/class-list/candidates.mjs.
/// </summary>
internal sealed record Candidates(string Tailwind, string[] Variants, string[] Classes);
