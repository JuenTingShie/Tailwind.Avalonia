using System.Globalization;
using System.Text.RegularExpressions;

namespace TwClass.Theme;

/// <summary>
/// What a class with a variable does with it: which CSS property gets the value.
/// </summary>
/// <param name="Purpose">
/// What the value is, for messages.
/// </param>
/// <param name="Accepts">
/// The types that the CSS property takes.
/// </param>
/// <param name="Prefix">
/// The start of the class that takes the same value in brackets.
/// </param>
/// <param name="Missing">
/// The class that has the result of a variable that does not exist. In CSS the property then has its inherited or initial
/// value.
/// </param>
/// <param name="Wrong">
/// The class that has the result of a variable of another type. It only differs where several classes share a CSS property.
/// One that starts with a space is for the library only, because nobody can write it in a class list (see
/// Tw.VariableResults.cs).
/// </param>
internal sealed record VariableUse(string Purpose, CssTypes Accepts, string Prefix, string Missing, string Wrong)
{
    /// <summary>
    /// The types that are right in CSS, but not supported here.
    /// </summary>
    public CssTypes Unsupported { get; init; }

    /// <summary>
    /// How many values the property takes, with spaces between them.
    /// </summary>
    public int Parts { get; init; } = 1;

    /// <summary>
    /// The other values that are right in CSS, as a regular expression.
    /// </summary>
    public string? Also { get; init; }

    /// <summary>
    /// The numbers that the property takes.
    /// </summary>
    public (double Min, double Max) Range { get; init; } = (0, double.MaxValue);

    /// <summary>
    /// Whether 0 needs a unit, because Tailwind calculates with the value.
    /// </summary>
    public bool IsCalculated { get; init; }

    /// <summary>
    /// Whether the value can be empty, because it is only one part of what Tailwind writes.
    /// </summary>
    public bool CanBeEmpty { get; init; }

    /// <summary>
    /// Whether the library can calculate with a percentage and a length for it: calc(100% - 1rem).
    /// </summary>
    public bool HasPercentages { get; init; }

    /// <summary>
    /// How a gradient can start before its colors, as a regular expression.
    /// </summary>
    public string? Gradient { get; init; }

    /// <summary>
    /// The lists of colors and places that the property takes, as a regular expression for <see cref="KindsOf"/>.
    /// </summary>
    public string? Stops { get; init; }

    /// <summary>
    /// The lists that are right in CSS, but not supported here.
    /// </summary>
    public string? OtherStops { get; init; }

    /// <summary>
    /// The types of a place in such a list.
    /// </summary>
    public CssTypes Places { get; init; }

    /// <summary>
    /// Whether the value is right in CSS. The library may still not support it.
    /// </summary>
    public bool Takes(CssValue value) => IsSupported(value) || IsOtherList(value);

    /// <summary>
    /// Whether the value is a list of colors and places that is right in CSS, but not supported here.
    /// </summary>
    public bool IsOtherList(CssValue value) => OtherStops is not null && !IsSupported(value) && IsMatch(KindsOf(value.Text), OtherStops);

    /// <summary>
    /// Whether text with variables in it is right. It can also be only the start of a gradient that gets its colors from other
    /// classes: bg-radial-[at_var(--x)_var(--y)].
    /// </summary>
    public bool TakesText(string css) => Takes(CssValue.Read(css)) || IsStartOfGradient(css);

    public bool IsStartOfGradient(string css) => Gradient is not null && !css.Contains(',') && IsMatch(css, Gradient);

    /// <summary>
    /// The value that CSS takes for the result of a calculation: the nearest whole number for an order, and 0 for a padding that
    /// would be smaller. Any other value stays as it is.
    /// </summary>
    public CssValue Settle(CssValue value)
    {
        if (!value.IsComputed || CssMath.IsNeeded(value.Text))
        {
            return value;
        }

        var types = Accepts | Unsupported;

        if ((value.Type & CssTypes.AnyNumber) != 0 && (types & CssTypes.AnyNumber) != 0)
        {
            var number = double.Parse(value.Text, CultureInfo.InvariantCulture);
            number = (types & CssTypes.Fraction) == 0 ? Math.Floor(number + 0.5) : number;
            number = (types & CssTypes.NegativeInteger) == 0 ? Math.Min(Math.Max(number, Range.Min), Range.Max) : number;
            return CssValue.Read(CssMath.Write(number)) with { IsComputed = true };
        }

        var (positive, smallest) = value.Type switch
        {
            CssTypes.NegativeLength => (CssTypes.Length, "0px"),
            CssTypes.NegativePercentage => (CssTypes.Percentage, "0%"),
            CssTypes.NegativeTime => (CssTypes.Time, "0s"),
            _ => (CssTypes.None, string.Empty),
        };

        return (types & positive) != 0 && (types & value.Type) == 0 ? new CssValue(positive, smallest) { IsComputed = true } : value;
    }

    private bool IsSupported(CssValue value)
    {
        value = Settle(value);

        if (value.Text.Length == 0)
        {
            return CanBeEmpty;
        }

        return TakesPart(value) ||
            (Parts > 1 && CssValue.Split(value.Text, ' ').ToArray() is { Length: > 1 } parts && parts.Length <= Parts && parts.All(part => TakesPart(CssValue.Read(part)) || (Also is not null && part != "none" && IsMatch(part, Also)))) ||
            (Also is not null && IsMatch(value.Text, Also)) ||
            (Stops is not null && IsMatch(KindsOf(value.Text), Stops));
    }

    private static bool IsMatch(string text, string pattern) =>
        Regex.IsMatch(text, $@"\A(?:{pattern})\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>
    /// Describes a list with a letter for each part: a, b or c for a color with none, one or two places, h for a place alone,
    /// p for two of them, s for the start of a gradient, t for an angle that only is a start after the word from, and x for
    /// anything else.
    /// </summary>
    private string KindsOf(string text) => string.Concat(CssValue.Split(text, ',').Select(KindOf));

    private char KindOf(string part, int index)
    {
        var words = CssValue.Split(part, ' ').ToArray();

        if (index == 0 && Gradient is not null)
        {
            if (IsMatch(part, Gradient))
            {
                return 's';
            }

            if (IsPlace(words[0], CssTypes.Angle) && (words.Length == 1 || IsMatch(string.Join(" ", words.Skip(1)), Gradient)))
            {
                return 't';
            }
        }

        var isColor = CssValue.Read(words[0]).Type == CssTypes.Color;
        var places = words.Skip(isColor ? 1 : 0).ToArray();

        return !Array.TrueForAll(places, word => IsPlace(word, Places)) ? 'x' : (isColor, places.Length) switch
        {
            (true, 0) => 'a',
            (true, 1) => 'b',
            (true, 2) => 'c',
            (false, 1) => 'h',
            (false, 2) => 'p',
            _ => 'x',
        };
    }

    private static bool IsPlace(string word, CssTypes types)
    {
        var value = CssValue.Read(word);
        return (value.Type & types) != 0 || IsMatch(word, @"[+-]?0|(?:calc|min|max|clamp)\(.*\)");
    }

    private bool TakesPart(CssValue value)
    {
        if ((value.Type & Accepts) != 0)
        {
            return (value.Type & CssTypes.Number) == 0 ||
                (double.Parse(value.Text, CultureInfo.InvariantCulture) is var number && number >= Range.Min && number <= Range.Max);
        }

        // Only 0 can be a length or an angle without a unit, but not as the result of a calculation.
        return !IsCalculated && !value.IsComputed && ((Accepts | Unsupported) & (CssTypes.Length | CssTypes.Angle)) != 0 && (value.Type & CssTypes.Number) != 0 &&
            double.Parse(value.Text, CultureInfo.InvariantCulture) == 0;
    }
}

/// <summary>
/// The classes that can have a variable. As in Tailwind, a type hint before the variable decides what it is for when a class
/// has more than one meaning, and any other hint is ignored: text-(length:--name) is a font size, p-(length:--name) the same
/// as p-(--name).
/// </summary>
internal static class VariableUses
{
    private const string SizeHints = "length bg-size size";
    private const string PositionHints = "percentage position";

    // The other values of the CSS properties, for the variables of an app.
    private const string Size = @"(?:0|[+-]?[\d.]+(?:%|[a-z]*(?:px|em|ex|ch|ic|cap|lh|vw|vh|vi|vb|vmin|vmax)|cm|mm|q|in|pt|pc))";
    private const string Word = @"-?[a-z_][\w-]*";
    private const string LineNumber = @"-?[1-9]\d*";
    private const string ContentSizes = @"(?:min|max|fit)-content|fit-content\(.*\)|stretch";
    private const string Track = $@"(?:minmax|fit-content|calc|min|max|clamp)\(.*\)|\[.*\]|[\d.]+fr|{Size}|auto|min-content|max-content";
    private const string AutoTracks = $@"(?:(?:{Track})(?:\s+|\z))+";
    private const string Tracks = $@"none|(?:(?:repeat\(.*\)|{Track})(?:\s+|\z))+";
    private const string Line = $@"(?:{Word}|(?:span\s+)?(?:{LineNumber}|{Word}\s+{LineNumber}|{LineNumber}\s+{Word})|span\s+{Word})";
    private const string LineWidths = "thin|medium|thick";
    private const string Place = $@"(?:left|right|top|bottom|center|{Size})";
    private const string Places = $@"{Place}(?:\s+{Place}){{0,3}}";
    private const string PictureSize = $@"(?:cover|contain|(?:auto|(?!-){Size})(?:\s+(?:auto|(?!-){Size}))?)";

    // One for each picture.
    private const string PicturePlaces = $@"{Places}(?:\s*,\s*{Places})*";
    private const string PictureSizes = $@"{PictureSize}(?:\s*,\s*{PictureSize})*";
    private const string Pictures = @"none|(?:url|[a-z-]*gradient|image-set)\(.*\)";

    // Avalonia has no @font-face, so the address of a font file is a name too.
    private const string FontName = $@"(?:""[^""]*""|'[^']*'|[a-z][\w+.-]*://[^\s,;""'#]+\#[^,;""'#]+|{Word}(?:\s+{Word})*)";
    private const string FontNames = $@"{FontName}(?:\s*,\s*{FontName})*";
    private const string Cursors = "auto|default|none|context-menu|help|pointer|progress|wait|cell|crosshair|text|vertical-text|alias|copy|move|no-drop|" +
        "not-allowed|grab|grabbing|all-scroll|(?:col|row|n|e|s|w|ne|nw|se|sw|ew|ns|nesw|nwse)-resize|zoom-in|zoom-out";
    private const string Names = $@"{Word}(?:\s*,\s*{Word})*";
    private const string Times = @"-?[\d.]+m?s(?:\s*,\s*-?[\d.]+m?s)+";
    private const string Functions = @"none|(?:(?:matrix|translate|scale|rotate|skew|perspective)(?:3d|[xyz])?\([^()]*\)\s*)+";
    private const string Angle = @"[+-]?[\d.]+(?:deg|g?rad|turn)";
    private const string LinearStart = $@"(?:to|in)\s.*|{Angle}(?:\s+in\s.*)?";
    private const string RadialStart = $@"(?:circle|ellipse|closest-|farthest-|at\s|in\s).*|(?!-){Size}(?:\s+(?!-){Size})?(?:\s+(?:circle|ellipse|at|in)\b.*)?";
    private const string ConicStart = @"(?:from|at|in)\s.*";

    // Colors with places between them, where one more can follow from another class. The library draws two or more colors.
    private const string Stops = "(?:[abc]h?)+";
    private const string DrawnStops = "s?(?:[abc]h?)+[abc]";

    /// <summary>
    /// The classes that know what their percentage is a part of, by the start and the hint.
    /// </summary>
    private const string LaidOutRoots = "p px py ps pe pbs pbe pt pr pb pl m mx my ms me mbs mbe mt mr mb ml " +
        "w h size inline block min-w min-h min-inline min-block max-w max-h max-inline max-block " +
        "inset inset-x inset-y top right bottom left inset-s inset-e inset-bs inset-be basis flex grid-cols grid-rows auto-cols auto-rows " +
        "text:length text:percentage text:size text:absolute-size text:relative-size leading indent " +
        "rounded rounded-s rounded-e rounded-t rounded-r rounded-b rounded-l rounded-ss rounded-se rounded-ee rounded-es " +
        "rounded-tl rounded-tr rounded-br rounded-bl translate translate-x translate-y";

    private static readonly string[] BorderRoots =
        ["border", "border-x", "border-y", "border-s", "border-e", "border-bs", "border-be", "border-t", "border-r", "border-b", "border-l"];

    /// <summary>
    /// By the start of the class without its last dash, and the hint after a colon where that makes a difference.
    /// </summary>
    private static readonly Dictionary<string, VariableUse> All = Create();

    private static readonly HashSet<string> Negative = new(StringComparer.Ordinal)
    {
        "m", "mx", "my", "ms", "me", "mbs", "mbe", "mt", "mr", "mb", "ml", "space-x", "space-y",
        "scroll-m", "scroll-mx", "scroll-my", "scroll-ms", "scroll-me", "scroll-mbs", "scroll-mbe", "scroll-mt", "scroll-mr", "scroll-mb", "scroll-ml",
        "top", "right", "bottom", "left", "inset", "inset-x", "inset-y", "inset-s", "inset-e", "inset-bs", "inset-be",
        "col", "col-start", "col-end", "row", "row-start", "row-end", "order", "z", "indent", "tracking", "underline-offset", "outline-offset",
        "bg-linear", "bg-conic", "mask-linear", "mask-conic", "hue-rotate", "rotate", "rotate-x", "rotate-y", "rotate-z",
        "skew", "skew-x", "skew-y", "scale", "scale-x", "scale-y", "scale-z", "translate", "translate-x", "translate-y", "translate-z",
    };

    /// <summary>
    /// For the variable that belongs to a font. No class takes these.
    /// </summary>
    public static VariableUse FontVariations { get; } = new("the font variations", CssTypes.None, string.Empty, string.Empty, string.Empty)
    {
        Also = @"normal|(?:(?:""[ -!#-~]{4}""|'[ -&(-~]{4}')\s+[+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:\s*,\s*(?=\S)|\z))+",
    };

    /// <summary>
    /// Every use, for the class list tool.
    /// </summary>
    public static IReadOnlyDictionary<string, VariableUse> Known => All;

    /// <summary>
    /// The classes that can have a minus sign in front, for the class list tool.
    /// </summary>
    public static IEnumerable<string> NegativeRoots => Negative;

    /// <summary>
    /// Finds what a class does with a variable, or null when it cannot have one.
    /// </summary>
    public static VariableUse? Find(string root, string hint) =>
        All.TryGetValue($"{root}:{hint}", out var use) || All.TryGetValue(root, out use) ? use : null;

    /// <summary>
    /// Whether there is a class with a minus sign in front.
    /// </summary>
    public static bool HasNegative(string root) => Negative.Contains(root);

    /// <summary>
    /// Whether this is the start of the classes for the line around an element, or on some of its sides.
    /// </summary>
    public static bool IsBorder(string root) => Array.IndexOf(BorderRoots, root) >= 0;

    /// <summary>
    /// Finds the start of a class with a value without brackets: border-t for border-t-red-500.
    /// </summary>
    public static string? FindRoot(string utility)
    {
        for (var dash = utility.LastIndexOf('-'); dash > 0; dash = utility.LastIndexOf('-', dash - 1))
        {
            if (All.ContainsKey(utility[..dash]))
            {
                return utility[..dash];
            }
        }

        return null;
    }

    /// <summary>
    /// The hint with which a class takes a value of this type, and what that is for.
    /// </summary>
    public static (string Hint, string Purpose)? FindHint(string root, CssTypes type)
    {
        if (All.TryGetValue(root, out var plain) && (plain.Accepts & type) != 0)
        {
            return (string.Empty, plain.Purpose);
        }

        foreach (var hint in new[] { "color", "length", "position", "family-name" })
        {
            if (All.TryGetValue($"{root}:{hint}", out var use) && (use.Accepts & type) != 0)
            {
                return (hint, use.Purpose);
            }
        }

        return null;
    }

    private static Dictionary<string, VariableUse> Create()
    {
        var all = new Dictionary<string, VariableUse>(StringComparer.Ordinal);

        // Spacing and sizes
        Add("p scroll-p", "the spacing", CssTypes.Length | CssTypes.Percentage, "{0}-0", parts: 4);
        Add("px py scroll-px scroll-py", "the spacing", CssTypes.Length | CssTypes.Percentage, "{0}-0", parts: 2);
        Add("ps pe pbs pbe pt pr pb pl", "the spacing", CssTypes.Length | CssTypes.Percentage, "{0}-0");
        Add("scroll-ps scroll-pe scroll-pbs scroll-pbe scroll-pt scroll-pr scroll-pb scroll-pl", "the spacing", CssTypes.Length | CssTypes.Percentage, "{0}-0");
        Add("m", "the spacing", CssTypes.AnyLength | CssTypes.AnyPercentage, "{0}-0", parts: 4, also: "auto");
        Add("mx my", "the spacing", CssTypes.AnyLength | CssTypes.AnyPercentage, "{0}-0", parts: 2, also: "auto");
        Add("ms me mbs mbe mt mr mb ml", "the spacing", CssTypes.AnyLength | CssTypes.AnyPercentage, "{0}-0", also: "auto");
        Add("gap", "the spacing", CssTypes.Length, "{0}-0", parts: 2, unsupported: CssTypes.Percentage);
        Add("gap-x gap-y", "the spacing", CssTypes.Length, "{0}-0", unsupported: CssTypes.Percentage);
        Add("space-x space-y", "the spacing", CssTypes.AnyLength, "{0}-0", unsupported: CssTypes.AnyPercentage, isCalculated: true);
        Add("scroll-m", "the spacing", CssTypes.AnyLength, "{0}-0", parts: 4);
        Add("scroll-mx scroll-my", "the spacing", CssTypes.AnyLength, "{0}-0", parts: 2);
        Add("scroll-ms scroll-me scroll-mbs scroll-mbe scroll-mt scroll-mr scroll-mb scroll-ml", "the spacing", CssTypes.AnyLength, "{0}-0");
        Add("w h size inline block min-w min-h min-inline min-block", "the size", CssTypes.Length | CssTypes.Percentage, "{0}-auto", also: "auto|" + ContentSizes);
        Add("max-w max-h max-inline max-block", "the size", CssTypes.Length | CssTypes.Percentage, "{0}-none", also: "none|" + ContentSizes);
        Add("inset", "the position", CssTypes.AnyLength | CssTypes.AnyPercentage, "{0}-auto", parts: 4, also: "auto");
        Add("inset-x inset-y", "the position", CssTypes.AnyLength | CssTypes.AnyPercentage, "{0}-auto", parts: 2, also: "auto");
        Add("top right bottom left inset-s inset-e inset-bs inset-be", "the position", CssTypes.AnyLength | CssTypes.AnyPercentage, "{0}-auto", also: "auto");
        Add("aspect", "the ratio", CssTypes.Ratio | CssTypes.Number, "aspect-auto", also: "auto");
        Add("zoom", "the zoom", CssTypes.Number | CssTypes.Percentage, "zoom-100", also: "normal");

        // Flex and grid
        Add("basis", "the size", CssTypes.Length | CssTypes.Percentage, "basis-auto", also: "auto|content|" + ContentSizes);
        Add("flex", "the flex factor", CssTypes.Number | CssTypes.Length | CssTypes.Percentage, "flex-initial", also: $@"none|(?:[\d.]+\s+){{0,2}}(?:auto|content|[\d.]+|{Size}|{ContentSizes})");
        Add("grow", "the flex factor", CssTypes.Number, "grow-0");
        Add("shrink", "the flex factor", CssTypes.Number, "shrink");
        Add("order", "the order", CssTypes.AnyInteger, "order-[0]");
        Add("grid-cols grid-rows", "the tracks", CssTypes.Length | CssTypes.Percentage, "{0}-none", also: Tracks);
        Add("auto-cols auto-rows", "the tracks", CssTypes.Length | CssTypes.Percentage, "{0}-auto", also: AutoTracks);
        Add("col row", "the line", CssTypes.AnyInteger, "{0}-auto", also: $@"{Line}(?:\s*/\s*{Line})?", min: 1);
        Add("col-start col-end row-start row-end", "the line", CssTypes.AnyInteger, "{0}-auto", also: Line, min: 1);
        Add("col-span row-span", "the number of tracks", CssTypes.Integer, "{0}-auto", also: $"(?!(?:auto|span)$){Word}", min: 1);
        all["col-span"] = all["col-span"] with { Missing = "col-auto", Wrong = "col-auto" };
        all["row-span"] = all["row-span"] with { Missing = "row-auto", Wrong = "row-auto" };

        // Text
        Add("text", "the text color", CssTypes.Color, "text-inherit");
        Add("text", "the font size", CssTypes.Length | CssTypes.Percentage, "text-[100%]", also: "(?:xx?-)?(?:small|large)|medium|xxx-large|smaller|larger|math", hints: "length percentage size absolute-size relative-size");
        Add("font", "the font weight", CssTypes.Number, " inherit FontWeight", also: "normal|bold|bolder|lighter", min: 1, max: 1000);
        Add("font", "the font", CssTypes.Fonts, " inherit FontFamily", also: FontNames, hints: "family-name generic-name");
        Add("font-stretch", "the font width", CssTypes.Percentage, "font-stretch-normal", also: "normal|(?:ultra-|extra-|semi-)?(?:condensed|expanded)");
        Add("font-features", "the font features", CssTypes.None, " nothing", also: @"normal|(?:(?:""[^""]{4}""|'[^']{4}')(?:\s+(?:on|off|\d+))?(?:\s*,\s*|\z))+");
        Add("leading", "the line height", CssTypes.Length | CssTypes.Number | CssTypes.Percentage, " inherit LineHeight", also: "normal");
        Add("tracking", "the letter spacing", CssTypes.AnyLength | CssTypes.AnyPercentage, " inherit LetterSpacing", also: "normal");
        Add("indent", "the indent", CssTypes.AnyLength | CssTypes.AnyPercentage, " inherit TextIndent");
        Add("tab", "the tab size", CssTypes.Length | CssTypes.Number, " inherit TabWidth");
        Add("line-clamp", "the number of lines", CssTypes.Integer, "line-clamp-none", also: "none", min: 1);
        Add("decoration", "the line color", CssTypes.Color, "decoration-current");
        Add("decoration", "the line width", CssTypes.AnyLength | CssTypes.AnyPercentage, "decoration-auto", also: "auto|from-font", hints: "length percentage");
        Add("underline-offset", "the offset", CssTypes.AnyLength | CssTypes.AnyPercentage, "underline-offset-auto", also: "auto");

        // Backgrounds and masks
        Add("bg", "the background color", CssTypes.Color, "bg-transparent");
        Add("bg", "the background size", CssTypes.Length | CssTypes.Percentage, "bg-auto", also: PictureSizes, hints: SizeHints, prefix: "bg-size-");
        Add("bg", "the background position", CssTypes.AnyLength | CssTypes.AnyPercentage, "bg-top-left", also: PicturePlaces, hints: PositionHints, prefix: "bg-position-");
        Add("bg", "the background image", CssTypes.None, "bg-none", also: Pictures, hints: "image url");
        Add("bg-size", "the background size", CssTypes.Length | CssTypes.Percentage, "bg-auto", also: PictureSizes);
        Add("bg-position", "the background position", CssTypes.AnyLength | CssTypes.AnyPercentage, "bg-top-left", also: PicturePlaces);
        Add("from via to", "the color", CssTypes.Color, "{0}-transparent");
        // The gradients have no places in pixels.
        Add("from", "the place of the color", CssTypes.AnyPercentage, "from-0%", hints: "length percentage", unsupported: CssTypes.AnyLength);
        Add("via", "the place of the color", CssTypes.AnyPercentage, "via-50%", hints: "length percentage", unsupported: CssTypes.AnyLength);
        Add("to", "the place of the color", CssTypes.AnyPercentage, "to-100%", hints: "length percentage", unsupported: CssTypes.AnyLength);
        Add("mask", "the mask image", CssTypes.None, "mask-none", also: Pictures);
        Add("mask", "the mask size", CssTypes.Length | CssTypes.Percentage, "mask-auto", also: PictureSizes, hints: SizeHints, prefix: "mask-size-");
        Add("mask", "the mask position", CssTypes.AnyLength | CssTypes.AnyPercentage, "mask-top-left", also: PicturePlaces, hints: PositionHints, prefix: "mask-position-");
        Add("mask-size", "the mask size", CssTypes.Length | CssTypes.Percentage, "mask-auto", also: PictureSizes);
        Add("mask-position", "the mask position", CssTypes.AnyLength | CssTypes.AnyPercentage, "mask-top-left", also: PicturePlaces);
        Add("mask-radial-at", "the center", CssTypes.AnyLength | CssTypes.AnyPercentage, " invalid {0}", also: Places, gradient: Places, otherStops: "s" + Stops);
        Add("mask-linear mask-conic", "the angle", CssTypes.Angle, " invalid {0}", unsupported: CssTypes.Color, gradient: LinearStart, stops: DrawnStops, otherStops: $"[st]?{Stops}|[st]");

        // Tailwind writes the word from in front of the value when there are other classes for the mask.
        all["mask-conic"] = all["mask-conic"] with { Gradient = ConicStart, OtherStops = $"[st]?{Stops}|t", Places = CssTypes.Angle | CssTypes.AnyPercentage };
        Add("mask-radial", "the size", CssTypes.Length, " invalid {0}", also: $@"{Size}\s+{Size}|{RadialStart}", unsupported: CssTypes.Color, canBeEmpty: true, gradient: RadialStart, stops: DrawnStops, otherStops: "s?" + Stops);

        // The gradients take a color as the first one of the list, or only the start of the list, which is not supported.
        Add("bg-linear bg-radial bg-conic", "the gradient", CssTypes.None, "bg-none", unsupported: CssTypes.Color | CssTypes.Angle, gradient: LinearStart, stops: DrawnStops, otherStops: $"[st]?{Stops}|[st]");
        all["bg-radial"] = all["bg-radial"] with { Gradient = RadialStart, OtherStops = $"s?{Stops}|s" };
        all["bg-conic"] = all["bg-conic"] with { Gradient = ConicStart, OtherStops = $"s?{Stops}|s", Places = CssTypes.Angle | CssTypes.AnyPercentage };

        foreach (var side in new[] { "t", "r", "b", "l", "x", "y", "linear", "radial", "conic" })
        {
            // A conic gradient runs along an angle, where a length has no meaning.
            var places = side == "conic" ? CssTypes.Angle | CssTypes.AnyPercentage : CssTypes.AnyLength | CssTypes.AnyPercentage;

            // Tailwind writes the first color, its place, the last color and its place into one list, so a value can bring more
            // of that list along: the place of the first color can be 10%, red, blue.
            AddStop("from", @"[hp](?:h?[abc])*h?", @"(?:[abc]h?)*[ab]");
            AddStop("to", @"[hp](?:h?[abc])*", @"h?(?:[abc]h?)*[ab]");

            void AddStop(string end, string afterColor, string beforePlace)
            {
                Add($"mask-{side}-{end}", "the place of the color", places, " invalid {0}", parts: 2, canBeEmpty: true, otherStops: afterColor, places: places);
                Add($"mask-{side}-{end}", "the color", CssTypes.Color, " invalid {0}-color", hints: "color", otherStops: beforePlace, places: places);
            }
        }

        // Borders and outlines. The initial width of a line is medium, which is 3px in browsers.
        Add("rounded rounded-s rounded-e rounded-t rounded-r rounded-b rounded-l rounded-ss rounded-se rounded-ee rounded-es", "the radius", CssTypes.Length | CssTypes.Percentage, "{0}-none", parts: 2);
        all["rounded"] = all["rounded"] with { Parts = 4 };
        Add("rounded-tl rounded-tr rounded-br rounded-bl", "the radius", CssTypes.Length | CssTypes.Percentage, "{0}-none", parts: 2);

        var borders = string.Join(" ", BorderRoots);
        Add(borders, "the border color", CssTypes.Color, "{0}-current");
        Add(borders, "the border width", CssTypes.Length, "{0}-[3px]", also: LineWidths, hints: "length line-width");
        all["border:length"] = all["border:line-width"] = all["border:length"] with { Parts = 4 };
        Add("divide", "the border color", CssTypes.Color, "divide-current");
        Add("divide-x divide-y", "the border width", CssTypes.AnyLength, " {0}", isCalculated: true);
        Add("outline", "the outline color", CssTypes.Color, "outline-current");
        Add("outline", "the outline width", CssTypes.Length, "outline-[3px]", also: LineWidths, hints: "length percentage number");
        Add("outline-offset", "the offset", CssTypes.AnyLength, "outline-offset-0");
        Add("ring inset-ring", "the ring color", CssTypes.Color, "{0}-current", wrong: " invalid {0}-color");
        Add("ring inset-ring", "the ring width", CssTypes.AnyLength, " invalid {0}", hints: "length", isCalculated: true);
        all["inset-ring:length"] = all["inset-ring:length"] with { IsCalculated = false, CanBeEmpty = true };

        // Effects
        Add("opacity", "the opacity", CssTypes.AnyNumber | CssTypes.AnyPercentage, "opacity-100");
        Add("shadow inset-shadow", "the shadow", CssTypes.Shadow, " invalid {0}");
        Add("text-shadow", "the shadow", CssTypes.Shadow, "text-shadow-none", also: "none");
        Add("drop-shadow", "the shadow", CssTypes.Shadow, "drop-shadow-none", wrong: " invalid drop-shadow");
        Add("shadow inset-shadow text-shadow drop-shadow", "the shadow color", CssTypes.Color, " initial {0}", wrong: " invalid {0}-color", hints: "color");
        Add("blur", "the radius", CssTypes.Length, "blur-none", wrong: " invalid blur", canBeEmpty: true);
        Add("backdrop-blur", "the radius", CssTypes.Length, "backdrop-blur-none", canBeEmpty: true);
        Add("brightness contrast saturate", "the amount", CssTypes.Number | CssTypes.Percentage, "{0}-100", wrong: " invalid {0}", canBeEmpty: true);
        Add("grayscale invert sepia", "the amount", CssTypes.Number | CssTypes.Percentage, "{0}-0", wrong: " invalid {0}", canBeEmpty: true);
        Add("hue-rotate", "the angle", CssTypes.Angle, "hue-rotate-0", wrong: " invalid hue-rotate", canBeEmpty: true);

        // Transforms
        Add("rotate", "the angle", CssTypes.Angle, "rotate-none", also: $@"none|(?:[xyz]|[\d.-]+\s+[\d.-]+\s+[\d.-]+)\s+{Angle}", isCalculated: true);
        Add("rotate-x rotate-y rotate-z skew skew-x skew-y", "the angle", CssTypes.Angle, "{0}-0", wrong: " invalid {0}");
        Add("scale", "the factor", CssTypes.AnyNumber | CssTypes.AnyPercentage, "scale-none", parts: 3, also: "none");
        Add("scale-x scale-y scale-z", "the factor", CssTypes.AnyNumber | CssTypes.AnyPercentage, " invalid {0}", parts: 2, canBeEmpty: true);
        all["scale-z"] = all["scale-z"] with { Parts = 1 };
        Add("translate", "the distance", CssTypes.AnyLength | CssTypes.AnyPercentage, " invalid {0}");
        Add("translate-x translate-y", "the distance", CssTypes.AnyLength | CssTypes.AnyPercentage, " invalid {0}", parts: 2, canBeEmpty: true);
        Add("translate-z", "the distance", CssTypes.AnyLength, " invalid {0}", canBeEmpty: true);
        Add("transform", "the transform", CssTypes.None, "transform-none", also: Functions);
        // One length would be together with the middle, which is a percentage.
        Add("origin", "the origin", CssTypes.AnyPercentage, "origin-center", also: Places, unsupported: CssTypes.AnyLength);
        Add("perspective", "the distance", CssTypes.Length, "perspective-none", also: "none");
        Add("perspective-origin", "the origin", CssTypes.AnyPercentage, "perspective-origin-center", also: Places, unsupported: CssTypes.AnyLength);

        // Transitions
        Add("transition", "the list of properties", CssTypes.None, "transition-all", also: Names);
        Add("duration", "the duration", CssTypes.Time, "duration-[0s]", also: Times);
        Add("delay", "the delay", CssTypes.Time | CssTypes.NegativeTime, "delay-[0s]", also: Times);
        Add("ease", "the easing", CssTypes.Easing, "ease-[ease]");
        Add("animate", "the animation", CssTypes.Animation, "animate-none", also: "none");

        // The others
        Add("z", "the z-index", CssTypes.AnyInteger, "z-auto", also: "auto");
        Add("object", "the position", CssTypes.AnyLength | CssTypes.AnyPercentage, "object-center", also: Places);
        Add("cursor", "the cursor", CssTypes.None, "cursor-auto", also: Cursors);
        Add("caret", "the caret color", CssTypes.Color, "caret-current", also: "auto");
        Add("accent", "the accent color", CssTypes.Color, "accent-auto", also: "auto");
        Add("fill", "the fill color", CssTypes.Color, "fill-[#000]", also: "none");
        Add("stroke", "the stroke color", CssTypes.Color, "stroke-none", also: "none");
        Add("stroke", "the stroke width", CssTypes.Length | CssTypes.Number | CssTypes.Percentage, "stroke-[1]", hints: "length percentage number");
        Add("scrollbar-thumb scrollbar-track", "the color", CssTypes.Color, "{0}-transparent");

        foreach (var root in LaidOutRoots.Split(' '))
        {
            all[root] = all[root] with { HasPercentages = true };
        }

        return all;

        void Add(
            string roots,
            string purpose,
            CssTypes accepts,
            string missing,
            string? wrong = null,
            string hints = "",
            string? prefix = null,
            CssTypes unsupported = CssTypes.None,
            int parts = 1,
            string? also = null,
            double min = 0,
            double max = double.MaxValue,
            bool isCalculated = false,
            bool canBeEmpty = false,
            string? gradient = null,
            string? stops = null,
            string? otherStops = null,
            CssTypes places = CssTypes.AnyLength | CssTypes.AnyPercentage)
        {
            foreach (var root in roots.Split(' '))
            {
                var use = new VariableUse(purpose, accepts, prefix ?? (root + "-"), string.Format(missing, root), string.Format(wrong ?? missing, root))
                {
                    Unsupported = unsupported,
                    Parts = parts,
                    Also = also,
                    Range = (min, max),
                    IsCalculated = isCalculated,
                    CanBeEmpty = canBeEmpty,
                    Gradient = gradient,
                    Stops = stops,
                    OtherStops = otherStops,
                    Places = otherStops is null ? CssTypes.None : places,
                };

                foreach (var hint in hints.Split(' '))
                {
                    all[hint.Length == 0 ? root : $"{root}:{hint}"] = use;
                }
            }
        }
    }
}
