using System.Globalization;
using System.Text.RegularExpressions;
using TwClass.Colors;

namespace TwClass.Theme;

/// <summary>
/// The types of the theme variables, and of what the CSS properties take.
/// </summary>
[Flags]
internal enum CssTypes
{
    None = 0,
    Color = 1,

    /// <summary>
    /// A length that is 0 or more. One in em is relative to the font size of the element that uses the variable.
    /// </summary>
    Length = 1 << 1,

    NegativeLength = 1 << 2,
    Integer = 1 << 3,
    Fraction = 1 << 4,
    Time = 1 << 5,
    Shadow = 1 << 6,
    Easing = 1 << 7,
    Fonts = 1 << 8,
    Ratio = 1 << 9,
    Animation = 1 << 10,
    Percentage = 1 << 11,
    NegativePercentage = 1 << 12,
    NegativeInteger = 1 << 13,
    NegativeFraction = 1 << 14,
    NegativeTime = 1 << 15,
    Angle = 1 << 16,

    /// <summary>
    /// Anything else, such as a keyword or a list. Whether a class can use it only shows with the value itself.
    /// </summary>
    Other = 1 << 17,

    AnyLength = Length | NegativeLength,
    Number = Integer | Fraction,
    AnyInteger = Integer | NegativeInteger,
    AnyNumber = Number | NegativeInteger | NegativeFraction,
    AnyPercentage = Percentage | NegativePercentage,
}

/// <summary>
/// The value of a theme variable as Tailwind writes it into the style sheet.
/// </summary>
internal readonly record struct CssValue(CssTypes Type, string Text)
{
    /// <summary>
    /// Whether the value is the result of a calculation. Where CSS does not take it, CSS then takes the nearest one instead.
    /// </summary>
    public bool IsComputed { get; init; }

    public string Description => Type switch
    {
        CssTypes.Color => "a color",
        CssTypes.Length => "a length",
        CssTypes.NegativeLength => "a negative length",
        CssTypes.Integer or CssTypes.Fraction => "a number",
        CssTypes.Time => "a time",
        // Lengths alone can be many other things too.
        CssTypes.Shadow when Text.Any(static character => character is '#' or '(') || Split(Text, ' ').Any(static part => part.Length > 0 && char.IsAsciiLetter(part[0])) => "a shadow",
        CssTypes.Easing => "an easing",
        CssTypes.Fonts => "a list of fonts",
        CssTypes.Ratio => "a ratio",
        CssTypes.Animation => "an animation",
        CssTypes.Percentage => "a percentage",
        CssTypes.NegativePercentage => "a negative percentage",
        CssTypes.NegativeInteger or CssTypes.NegativeFraction => "a negative number",
        CssTypes.NegativeTime => "a negative time",
        CssTypes.Angle => "an angle",
        _ => Text.Length == 0 ? "empty" : $"'{Text}'",
    };

    /// <summary>
    /// The value of a class with a minus sign in front. Two minus signs cancel each other out.
    /// </summary>
    public CssValue Negate() => this with
    {
        Text = CssMath.IsWhole(Text) ? $"calc({Text} * -1)" : Text.StartsWith('-') ? Text.Substring(1) : "-" + Text,
    };

    /// <summary>
    /// Finds the type of a value that an app wrote, and calculates it. A calculation with em, a percentage or a part of the window
    /// stays, because their size is not known here.
    /// </summary>
    public static CssValue Read(string text)
    {
        if (!CssMath.IsNeeded(text))
        {
            return FindType(text);
        }

        var folded = CssMath.Fold(text);
        var value = FindType(folded);

        if (value.Type == CssTypes.Other && CssMath.IsNeeded(folded))
        {
            var type = FindType(CssMath.Fold(folded, CssMath.UsualSizes(hasPercentages: true))).Type;
            value = value with { Type = type == CssTypes.NegativeLength ? CssTypes.Length : type };
        }

        return value with { IsComputed = CssMath.IsWhole(text) };
    }

    private static CssValue FindType(string text)
    {
        var match = Patterns.Number.Match(text);

        if (!match.Success)
        {
            var type = TailwindCssColorParser.TryParse(text, out _) || text.Equals("currentcolor", StringComparison.OrdinalIgnoreCase) ? CssTypes.Color
                : Patterns.Easing.IsMatch(text) ? CssTypes.Easing
                : Patterns.Ratio.IsMatch(text) ? CssTypes.Ratio
                : ReadShadows(text) is not null ? CssTypes.Shadow
                : CssAnimation.IsAnimation(text) ? CssTypes.Animation
                : CssTypes.Other;
            return new CssValue(type, text);
        }

        var isNegative = text[0] == '-';
        var isWhole = !match.Groups["fraction"].Success;
        var unit = match.Groups["unit"].Value.ToLowerInvariant();

        // The classes know no exponent, no plus sign and only small letters.
        var number = match.Groups["exponent"].Success
            ? CssMath.Write(double.Parse(text.Substring(0, text.Length - unit.Length), NumberStyles.Float, CultureInfo.InvariantCulture))
            : text.Substring(0, text.Length - unit.Length).TrimStart('+');
        return new CssValue(
            unit switch
            {
                "" when isWhole && !match.Groups["exponent"].Success => isNegative ? CssTypes.NegativeInteger : CssTypes.Integer,
                "" => isNegative ? CssTypes.NegativeFraction : CssTypes.Fraction,
                "%" => isNegative ? CssTypes.NegativePercentage : CssTypes.Percentage,
                "deg" or "grad" or "rad" or "turn" => CssTypes.Angle,
                "s" or "ms" => isNegative ? CssTypes.NegativeTime : CssTypes.Time,
                _ => isNegative ? CssTypes.NegativeLength : CssTypes.Length,
            },
            number + unit);
    }

    /// <summary>
    /// Finds the lengths of each shadow in a list and whether it is inside, or gives null when the text is something else. As
    /// in CSS, the color and the word inset can come before or after the lengths.
    /// </summary>
    public static IReadOnlyList<(bool IsInset, string[] Lengths)>? ReadShadows(string text)
    {
        var shadows = new List<(bool IsInset, string[] Lengths)>();

        foreach (var shadow in Split(text, ','))
        {
            var words = Split(shadow, ' ').Where(static word => word.Length > 0).ToArray();
            var start = words.TakeWhile(static word => !Patterns.Size.IsMatch(word)).Count();
            var lengths = words.Skip(start).TakeWhile(static word => Patterns.Size.IsMatch(word)).ToArray();
            var others = words.Take(start).Concat(words.Skip(start + lengths.Length)).ToList();
            var isInset = others.RemoveAll(static word => word.Equals("inset", StringComparison.OrdinalIgnoreCase));

            if (lengths.Length is < 2 or > 4 || (lengths.Length > 2 && lengths[2][0] == '-') || isInset > 1 || others.Count > 1 ||
                others.Exists(static word => Read(word).Type != CssTypes.Color))
            {
                return null;
            }

            shadows.Add((isInset == 1, lengths));
        }

        return shadows;
    }

    /// <summary>
    /// Whether the shadows of a class can be these: those of a text and a filter have no spread and are not inside, and
    /// Tailwind makes one filter of a variable.
    /// </summary>
    /// <param name="root">The start of the class, such as drop-shadow.</param>
    /// <param name="shadows">What <see cref="ReadShadows"/> found.</param>
    public static bool FitsShadow(string root, IReadOnlyList<(bool IsInset, string[] Lengths)> shadows) =>
        root is not ("text-shadow" or "drop-shadow") ||
        (shadows.All(static shadow => !shadow.IsInset && shadow.Lengths.Length < 4) && (root == "text-shadow" || shadows.Count == 1));

    /// <summary>
    /// Splits a list, but not between parentheses.
    /// </summary>
    public static IEnumerable<string> Split(string text, char separator)
    {
        var (depth, start) = (0, 0);

        for (var index = 0; index < text.Length; index++)
        {
            depth += text[index] switch
            {
                '(' => 1,
                ')' => -1,
                _ => 0,
            };

            if (text[index] == separator && depth == 0)
            {
                yield return text.Substring(start, index - start).Trim();
                start = index + 1;
            }
        }

        yield return text.Substring(start).Trim();
    }

    /// <summary>
    /// Only made when a class uses a variable of the app itself.
    /// </summary>
    private static class Patterns
    {
        private const string LengthUnit = "[a-z]*(?:px|em|ex|ch|ic|lh|vw|vh|vi|vb|vmin|vmax|cap)|cm|mm|q|in|pt|pc|cq(?:w|h|i|b|min|max)";
        private const string Length = $@"[+-]?(?:(?:\d+(?:\.\d+)?|\.\d+)(?:{LengthUnit})|0+(?:\.0+)?|\.0+)";

        public static readonly Regex Number = new(
            $@"\A[+-]?(?:\d+(?<fraction>\.\d+)?|(?<fraction>\.\d+))(?<exponent>e[+-]?\d+)?(?<unit>%|deg|grad|rad|turn|m?s|{LengthUnit})?\z",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static readonly Regex Ratio = new(@"\A\d*\.?\d+\s*/\s*\d*\.?\d+\z", RegexOptions.CultureInvariant);

        public static readonly Regex Easing = new(
            @"\A(?:linear|ease|ease-in|ease-out|ease-in-out|step-start|step-end|(?:cubic-bezier|steps|linear)\(.*\))\z",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary>
        /// One of the lengths of a shadow.
        /// </summary>
        public static readonly Regex Size = new($@"\A{Length}\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    }
}
