namespace TailwindCSS.Avalonia.ClassList;

/// <summary>
/// The finished class list, and what went wrong on the way.
/// </summary>
internal sealed record ClassListResult(string Json, int ClassCount, int VariantCount, IReadOnlyList<string> Warnings);
