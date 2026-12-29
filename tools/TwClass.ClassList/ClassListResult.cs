namespace TwClass.ClassList;

/// <summary>
/// The finished class list, and the line of each class and variant in it.
/// </summary>
internal sealed record ClassListResult(string Json, Dictionary<string, string> Classes, Dictionary<string, string> Variants);
