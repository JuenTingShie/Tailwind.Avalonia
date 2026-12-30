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
    /// Finds what a class does with a variable, or null when it cannot have one.
    /// </summary>
    public static VariableUse? Find(string root, string hint) =>
        All.TryGetValue($"{root}:{hint}", out var use) || All.TryGetValue(root, out use) ? use : null;

    /// <summary>
    /// Whether there is a class with a minus sign in front.
    /// </summary>
    public static bool HasNegative(string root) => Negative.Contains(root);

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
        Add("p px py ps pe pbs pbe pt pr pb pl gap gap-x gap-y", "the spacing", CssTypes.Length, "{0}-0");
        Add("scroll-p scroll-px scroll-py scroll-ps scroll-pe scroll-pbs scroll-pbe scroll-pt scroll-pr scroll-pb scroll-pl", "the spacing", CssTypes.Length, "{0}-0");
        Add("m mx my ms me mbs mbe mt mr mb ml space-x space-y", "the spacing", CssTypes.AnyLength, "{0}-0");
        Add("scroll-m scroll-mx scroll-my scroll-ms scroll-me scroll-mbs scroll-mbe scroll-mt scroll-mr scroll-mb scroll-ml", "the spacing", CssTypes.AnyLength, "{0}-0");
        Add("w h size inline block min-w min-h min-inline min-block", "the size", CssTypes.Length, "{0}-auto");
        Add("max-w max-h max-inline max-block", "the size", CssTypes.Length, "{0}-none");
        Add("top right bottom left inset inset-x inset-y inset-s inset-e inset-bs inset-be", "the position", CssTypes.AnyLength, "{0}-auto");
        Add("aspect", "the ratio", CssTypes.Ratio | CssTypes.Number, "aspect-auto");
        Add("zoom", "the zoom", CssTypes.Number, "zoom-100");

        // Flex and grid
        Add("basis", "the size", CssTypes.Length, "basis-auto");
        Add("flex", "the flex factor", CssTypes.Number | CssTypes.Length, "flex-initial");
        Add("grow", "the flex factor", CssTypes.Number, "grow-0");
        Add("shrink", "the flex factor", CssTypes.Number, "shrink");
        Add("order", "the order", CssTypes.Integer, "order-[0]");
        Add("grid-cols grid-rows", "the tracks", CssTypes.Length, "{0}-none");
        Add("auto-cols auto-rows", "the tracks", CssTypes.Length, "{0}-auto");
        Add("col row col-start col-end row-start row-end", "the line", CssTypes.Integer, "{0}-auto");
        Add("col-span row-span", "the number of tracks", CssTypes.Integer, "{0}-auto");
        all["col-span"] = all["col-span"] with { Missing = "col-auto", Wrong = "col-auto" };
        all["row-span"] = all["row-span"] with { Missing = "row-auto", Wrong = "row-auto" };

        // Text
        Add("text", "the text color", CssTypes.Color, "text-inherit");
        Add("text", "the font size", CssTypes.Length, "text-[100%]", hints: "length percentage size absolute-size relative-size");
        Add("font", "the font weight", CssTypes.Number, " inherit FontWeight");
        Add("font", "the font", CssTypes.Fonts, " inherit FontFamily", hints: "family-name generic-name");
        Add("font-stretch", "the font width", CssTypes.None, "font-stretch-normal");
        Add("font-features", "the font features", CssTypes.None, " nothing");
        Add("leading", "the line height", CssTypes.Length | CssTypes.Number, " inherit LineHeight");
        Add("tracking", "the letter spacing", CssTypes.AnyLength, " inherit LetterSpacing");
        Add("indent", "the indent", CssTypes.AnyLength, " inherit TextIndent");
        Add("tab", "the tab size", CssTypes.Length | CssTypes.Number, " inherit TabWidth");
        Add("line-clamp", "the number of lines", CssTypes.Integer, "line-clamp-none");
        Add("decoration", "the line color", CssTypes.Color, "decoration-current");
        Add("decoration", "the line width", CssTypes.Length, "decoration-auto", hints: "length percentage");
        Add("underline-offset", "the offset", CssTypes.AnyLength, "underline-offset-auto");

        // Backgrounds and masks
        Add("bg", "the background color", CssTypes.Color, "bg-transparent");
        Add("bg", "the background size", CssTypes.Length, "bg-auto", hints: SizeHints, prefix: "bg-size-");
        Add("bg", "the background position", CssTypes.AnyLength, "bg-top-left", hints: PositionHints, prefix: "bg-position-");
        Add("bg", "the background image", CssTypes.None, "bg-none", hints: "image url");
        Add("bg-size", "the background size", CssTypes.Length, "bg-auto");
        Add("bg-position", "the background position", CssTypes.AnyLength, "bg-top-left");
        Add("from via to", "the color", CssTypes.Color, "{0}-transparent");
        // The gradients have no places in pixels.
        Add("from", "the place of the color", CssTypes.None, "from-0%", hints: "length percentage", unsupported: CssTypes.AnyLength);
        Add("via", "the place of the color", CssTypes.None, "via-50%", hints: "length percentage", unsupported: CssTypes.AnyLength);
        Add("to", "the place of the color", CssTypes.None, "to-100%", hints: "length percentage", unsupported: CssTypes.AnyLength);
        Add("mask", "the mask image", CssTypes.None, "mask-none");
        Add("mask", "the mask size", CssTypes.Length, "mask-auto", hints: SizeHints, prefix: "mask-size-");
        Add("mask", "the mask position", CssTypes.AnyLength, "mask-top-left", hints: PositionHints, prefix: "mask-position-");
        Add("mask-size", "the mask size", CssTypes.Length, "mask-auto");
        Add("mask-position", "the mask position", CssTypes.AnyLength, "mask-top-left");
        Add("mask-radial-at", "the center", CssTypes.AnyLength, " invalid {0}");
        Add("mask-linear mask-conic", "the angle", CssTypes.None, " invalid {0}", unsupported: CssTypes.Color);
        Add("mask-radial", "the size", CssTypes.None, " invalid {0}", unsupported: CssTypes.Color);

        // The gradients take a color as the first one of the list, which is not supported.
        Add("bg-linear bg-radial bg-conic", "the gradient", CssTypes.None, "bg-none", unsupported: CssTypes.Color);

        foreach (var side in new[] { "t", "r", "b", "l", "x", "y", "linear", "radial", "conic" })
        {
            // A conic gradient runs along an angle, where a length has no meaning.
            Add($"mask-{side}-from mask-{side}-to", "the place of the color", side == "conic" ? CssTypes.None : CssTypes.AnyLength, " invalid {0}");
            Add($"mask-{side}-from mask-{side}-to", "the color", CssTypes.Color, " invalid {0}-color", hints: "color");
        }

        // Borders and outlines. The initial width of a line is medium, which is 3px in browsers.
        Add("rounded rounded-s rounded-e rounded-t rounded-r rounded-b rounded-l rounded-ss rounded-se rounded-ee rounded-es", "the radius", CssTypes.Length, "{0}-none");
        Add("rounded-tl rounded-tr rounded-br rounded-bl", "the radius", CssTypes.Length, "{0}-none");

        const string borders = "border border-x border-y border-s border-e border-bs border-be border-t border-r border-b border-l";
        Add(borders, "the border color", CssTypes.Color, "{0}-current");
        Add(borders, "the border width", CssTypes.Length, "{0}-[3px]", hints: "length line-width");
        Add("divide", "the border color", CssTypes.Color, "divide-current");
        Add("divide-x divide-y", "the border width", CssTypes.Length, " {0}");
        Add("outline", "the outline color", CssTypes.Color, "outline-current");
        Add("outline", "the outline width", CssTypes.Length, "outline-[3px]", hints: "length percentage number");
        Add("outline-offset", "the offset", CssTypes.AnyLength, "outline-offset-0");
        Add("ring inset-ring", "the ring color", CssTypes.Color, "{0}-current", wrong: " invalid {0}-color");
        Add("ring inset-ring", "the ring width", CssTypes.AnyLength, " invalid {0}", hints: "length");

        // Effects
        Add("opacity", "the opacity", CssTypes.Number, "opacity-100");
        Add("shadow inset-shadow", "the shadow", CssTypes.Shadow, " invalid {0}");
        Add("text-shadow", "the shadow", CssTypes.Shadow, "text-shadow-none");
        Add("drop-shadow", "the shadow", CssTypes.Shadow, " initial drop-shadow-size", wrong: " invalid drop-shadow");
        Add("shadow inset-shadow text-shadow drop-shadow", "the shadow color", CssTypes.Color, " initial {0}", wrong: " invalid {0}-color", hints: "color");
        Add("blur", "the radius", CssTypes.Length, "blur-none", wrong: " invalid blur");
        Add("backdrop-blur", "the radius", CssTypes.Length, "backdrop-blur-none");
        Add("brightness contrast saturate", "the amount", CssTypes.Number, "{0}-100", wrong: " invalid {0}");
        Add("grayscale invert sepia", "the amount", CssTypes.Number, "{0}-0", wrong: " invalid {0}");
        Add("hue-rotate", "the angle", CssTypes.None, "hue-rotate-0", wrong: " invalid hue-rotate");

        // Transforms
        Add("rotate", "the angle", CssTypes.None, "rotate-none");
        Add("rotate-x rotate-y rotate-z skew skew-x skew-y", "the angle", CssTypes.None, "{0}-0", wrong: " invalid {0}");
        Add("scale", "the factor", CssTypes.Number, "scale-none");
        Add("scale-x scale-y scale-z", "the factor", CssTypes.Number, " invalid {0}");
        Add("translate translate-x translate-y translate-z", "the distance", CssTypes.AnyLength, " invalid {0}");
        Add("transform", "the transform", CssTypes.None, "transform-none");
        // One length would be together with the middle, which is a percentage.
        Add("origin", "the origin", CssTypes.None, "origin-center", unsupported: CssTypes.AnyLength);
        Add("perspective", "the distance", CssTypes.Length, "perspective-none");
        Add("perspective-origin", "the origin", CssTypes.None, "perspective-origin-center", unsupported: CssTypes.AnyLength);

        // Transitions
        Add("transition", "the list of properties", CssTypes.None, "transition-all");
        Add("duration", "the duration", CssTypes.Time, "duration-[0s]");
        Add("delay", "the delay", CssTypes.Time, "delay-[0s]");
        Add("ease", "the easing", CssTypes.Easing, "ease-[ease]");

        // The others
        Add("z", "the z-index", CssTypes.Integer, "z-auto");
        Add("object", "the position", CssTypes.AnyLength, "object-center");
        Add("caret", "the caret color", CssTypes.Color, "caret-current");
        Add("accent", "the accent color", CssTypes.Color, "accent-auto");
        Add("fill", "the fill color", CssTypes.Color, "fill-[#000]");
        Add("stroke", "the stroke color", CssTypes.Color, "stroke-none");
        Add("stroke", "the stroke width", CssTypes.Length | CssTypes.Number, "stroke-[1]", hints: "length percentage number");
        Add("scrollbar-thumb scrollbar-track", "the color", CssTypes.Color, "{0}-transparent");

        return all;

        void Add(
            string roots,
            string purpose,
            CssTypes accepts,
            string missing,
            string? wrong = null,
            string hints = "",
            string? prefix = null,
            CssTypes unsupported = CssTypes.None)
        {
            foreach (var root in roots.Split(' '))
            {
                var use = new VariableUse(purpose, accepts, prefix ?? (root + "-"), string.Format(missing, root), string.Format(wrong ?? missing, root))
                {
                    Unsupported = unsupported,
                };

                foreach (var hint in hints.Split(' '))
                {
                    all[hint.Length == 0 ? root : $"{root}:{hint}"] = use;
                }
            }
        }
    }
}
