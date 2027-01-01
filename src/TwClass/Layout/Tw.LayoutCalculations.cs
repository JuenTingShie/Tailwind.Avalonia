using System.Globalization;
using System.Text.RegularExpressions;
using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The width of the window in the list of relative sizes, for the units of a class. It is not a property of its own, and
    /// neither are the next ones.
    /// </summary>
    private const string ViewportWidthName = "100vw";

    private const string ViewportHeightName = "100vh";

    private const string ContainerWidthName = "100cqw";

    private const string ContainerHeightName = "100cqh";

    /// <summary>
    /// The space for basis-* in the list of relative sizes.
    /// </summary>
    private const string FlexBasisName = "Flex.Basis";

    /// <summary>
    /// A calculation with a percentage, such as calc(100% - 1rem). Two are equal when they have the same text.
    /// </summary>
    private sealed class LayoutCalculation(string text) : IEquatable<LayoutCalculation>
    {
        // Every layout asks again, mostly with the same size.
        private (double Whole, double Pixels)? _last;

        private string Text { get; } = text;

        public LayoutCalculation Negate() => new($"calc({Text} * -1)");

        /// <summary>
        /// The result in pixels when 100% is this size.
        /// </summary>
        public double Of(double whole)
        {
            if (_last is not { } last || !last.Whole.Equals(whole))
            {
                _last = last = (whole, CssMath.Measure(Text, unit => unit == "%" ? whole / 100 : null) ?? 0);
            }

            return last.Pixels;
        }

        public bool Equals(LayoutCalculation? other) => other is not null && Text == other.Text;

        public override bool Equals(object? obj) => Equals(obj as LayoutCalculation);

        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Text);
    }

    /// <summary>
    /// A number with a unit that is a part of the window or of a container, or a string or an address, which can contain
    /// something that looks like one.
    /// </summary>
    [GeneratedRegex(
        @"url\([^)]*\)|""[^""]*""|'[^']*'|(?<![a-z\d#.%+-])(?<number>[+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:e[+-]?\d+)?)(?<unit>[sld]?v(?:w|h|i|b|min|max)|cq(?:w|h|i|b|min|max))(?![a-z\d%-])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LayoutLength();

    /// <summary>
    /// Whether a class has to wait for the size of the window or of a container. Those for a size alone, such as w-[50vw],
    /// have a way of their own (see <see cref="RelativeLength"/>).
    /// </summary>
    private static bool HasLayoutUnit(string utility) =>
        utility.Contains('[') &&
        LayoutLength().Matches(utility).Any(static match => match.Groups["unit"].Success) &&
        !TryParseSizingUtility(utility, out _);

    /// <summary>
    /// Writes the lengths in vw, cqw and so on of a class in pixels, or returns null while a size is not known.
    /// </summary>
    /// <param name="utility">The class without its variants.</param>
    /// <param name="sizeOf">The size of the window or the container by its name in the list of relative sizes.</param>
    private static string? ReplaceLayoutUnits(string utility, Func<string, double> sizeOf)
    {
        var isKnown = true;
        var result = LayoutLength().Replace(utility, match =>
        {
            if (!match.Groups["unit"].Success)
            {
                return match.Value;
            }

            var pixels = double.Parse(match.Groups["number"].Value, NumberStyles.Float, CultureInfo.InvariantCulture) / 100 * SizeOfUnit(match.Groups["unit"].Value.ToLowerInvariant());
            isKnown &= double.IsFinite(pixels);
            return CssMath.Write(pixels) + "px";
        });

        return isKnown ? string.Join(PartSeparator, result.Split(PartSeparator).Select(static part => Calculate(part))) : null;

        // The large, small and dynamic viewports are the same here. A line of text always runs from side to side.
        double SizeOfUnit(string unit)
        {
            var (width, height) = unit.StartsWith("cq", StringComparison.Ordinal) ? (ContainerWidthName, ContainerHeightName) : (ViewportWidthName, ViewportHeightName);

            return unit.EndsWith("min", StringComparison.Ordinal) ? Math.Min(sizeOf(width), sizeOf(height))
                : unit.EndsWith("max", StringComparison.Ordinal) ? Math.Max(sizeOf(width), sizeOf(height))
                : sizeOf(unit[^1] is 'w' or 'i' ? width : height);
        }
    }

    /// <summary>
    /// Whether this is the size of the window or of a container in the list of relative sizes.
    /// </summary>
    private static bool IsSizeOfUnits(string propertyName) =>
        propertyName is ViewportWidthName or ViewportHeightName or ContainerWidthName or ContainerHeightName;

    private static RelativeTo BasisOfUnits(string propertyName) => propertyName switch
    {
        ViewportWidthName => RelativeTo.ViewportWidth,
        ViewportHeightName => RelativeTo.ViewportHeight,
        ContainerWidthName => RelativeTo.ContainerWidth,
        _ => RelativeTo.ContainerHeight,
    };

    /// <summary>
    /// Parses a calculation in brackets that needs the size of something: [calc(100%_-_1rem)].
    /// </summary>
    private static bool TryParseCalculation(string value, RelativeTo basis, out RelativeLength length)
    {
        var isCalculation = TryUnwrapArbitrary(value, out var content) && IsLengthWithPercentage(content);
        length = isCalculation ? new RelativeLength(1, basis, new LayoutCalculation(content)) : default;
        return isCalculation;
    }

    private static bool IsLengthWithPercentage(string text) =>
        text.Contains('%') && CssMath.IsWhole(text) && CssMath.Measure(text, static unit => unit == "%" ? 1 : null) is not null;

    /// <summary>
    /// Whether a class has parentheses that are not those of a calculation.
    /// </summary>
    private static bool HasOtherParentheses(string token) => token.Contains('(') && !CssMath.IsNeeded(token);

    /// <summary>
    /// What a percentage in a calculation of this class is a part of, as far as the class does not work with
    /// <see cref="RelativeLength"/>. Null for every other class.
    /// </summary>
    private static (string PropertyName, RelativeTo Basis)? FindPercentageBasis(string token)
    {
        var start = token.IndexOf("-[", StringComparison.Ordinal);

        if (start < 0)
        {
            return null;
        }

        var root = token[(token.StartsWith('-') ? 1 : 0)..(start + 1)];

        if (root is "basis-" or "flex-")
        {
            return (FlexBasisName, RelativeTo.FlexSpace);
        }

        foreach (var descriptor in UtilityDescriptors.All)
        {
            if (descriptor.Prefix == root)
            {
                return (descriptor.Target == SpacingTarget.Margin ? "Margin" : "Padding", RelativeTo.Parent);
            }
        }

        return CornerRadiusUtilityDescriptors.All.Any(descriptor => descriptor.Prefix == root) ? (CornerRadiusName, RelativeTo.ShorterSide) : null;
    }

    /// <summary>
    /// Puts auto in the place of a calculation with a percentage, which CSS does while the size of the flex container is not
    /// known.
    /// </summary>
    private static string ReplaceByAuto(string token)
    {
        var start = token.IndexOf('[') + 1;
        var parts = SplitOutsideParentheses(token[start..^1], '_').Select(static part => IsLengthWithPercentage(part) ? "auto" : part);
        return $"{token[..start]}{string.Join('_', parts)}]";
    }
}
