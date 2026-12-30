using System.Text.RegularExpressions;
using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// Knows which classes exist. The patterns of <see cref="ClassOrder" /> also match names such as text-unknown.
/// </summary>
internal sealed class KnownNames
{
    private static readonly Regex NumberAtEnd = new(@"(?<=-)[0-9]+(?:\.[0-9]+)?(?:(?<percent>%)|(?<slash>/)[0-9]+)?\z", RegexOptions.CultureInvariant);

    private readonly HashSet<string> _names;

    /// <summary>
    /// Names that take any number, with a 0 in its place: p-0, w-0/0, from-0%.
    /// </summary>
    private readonly HashSet<string> _numbers;

    public KnownNames(IReadOnlyCollection<Suggestion> classes)
    {
        _names = new HashSet<string>(classes.Select(static item => item.Text), StringComparer.Ordinal);

        // The number in bg-red-500 is a part of the name.
        _numbers = new HashSet<string>(
            classes.Where(static item => item.Color is null && NumberAtEnd.IsMatch(item.Text)).Select(static item => ToNumberName(item.Text)),
            StringComparer.Ordinal);
    }

    /// <summary>
    /// Whether a class without variants exists. An arbitrary value (w-[120px]) always counts.
    /// </summary>
    public bool Contains(string utility)
    {
        var slash = ClassOrder.IndexOfModifier(utility);
        var plain = slash < 0 ? utility : utility.Substring(0, slash);

        if (plain.EndsWith(")", StringComparison.Ordinal))
        {
            return VariableClass.Read(plain, out _) is not null;
        }

        return _names.Contains(utility) || _names.Contains(plain) || plain.EndsWith("]", StringComparison.Ordinal) || _numbers.Contains(ToNumberName(utility));
    }

    private static string ToNumberName(string name) =>
        NumberAtEnd.Replace(name, static match => "0" + match.Groups["percent"].Value + (match.Groups["slash"].Success ? "/0" : string.Empty));
}
