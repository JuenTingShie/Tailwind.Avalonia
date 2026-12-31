using System.Globalization;
using System.Text.RegularExpressions;

namespace TwClass.Theme;

/// <summary>
/// One animation of the CSS animation property. The build check and the Visual Studio extension compile this file too. The VS
/// Code extension does the same in cssAnimation.ts.
/// </summary>
/// <param name="Name">The name of its @keyframes.</param>
/// <param name="Duration">How long one round takes, in milliseconds.</param>
/// <param name="Delay">How long it waits before the first one, in milliseconds. Less than 0 skips the start.</param>
/// <param name="Rounds">How often it runs, which can be infinite.</param>
/// <param name="Easing">The CSS easing.</param>
/// <param name="Direction">normal, reverse, alternate or alternate-reverse.</param>
/// <param name="Fill">none, forwards, backwards or both.</param>
/// <param name="IsPaused">Whether it stands still.</param>
internal sealed record CssAnimation(string Name, double Duration, double Delay, double Rounds, string Easing, string Direction, string Fill, bool IsPaused)
{
    public const string None = "none";

    /// <summary>
    /// Reads the value of the animation property, or returns null when a browser would ignore it. As in CSS, the parts of an
    /// animation can come in any order: only the first time is the duration.
    /// </summary>
    public static IReadOnlyList<CssAnimation>? Parse(string text)
    {
        var animations = new List<CssAnimation>();

        foreach (var part in CssValue.Split(text, ','))
        {
            if (ParseOne(part) is not { } animation)
            {
                return null;
            }

            animations.Add(animation);
        }

        return animations;
    }

    /// <summary>
    /// Whether a value of an app can only be an animation: it has a time and a name. One word is none, which also ends the
    /// search in the words of an animation.
    /// </summary>
    public static bool IsAnimation(string text) =>
        CssValue.Split(text, ' ').Skip(1).Any() && Parse(text) is { } animations && animations.All(static animation => animation.Name != None && animation.Duration > 0);

    private static CssAnimation? ParseOne(string text)
    {
        string? name = null, easing = null, direction = null, fill = null, state = null;
        double? duration = null, delay = null, rounds = null;
        var hasWords = false;

        foreach (var word in CssValue.Split(Patterns.Space.Replace(text, " "), ' '))
        {
            if (word.Length == 0)
            {
                continue;
            }

            hasWords = true;
            var value = CssValue.Read(word);
            var keyword = word.ToLowerInvariant();

            if ((value.Type & (CssTypes.Time | CssTypes.NegativeTime)) != 0)
            {
                var isInMilliseconds = value.Text.EndsWith("ms", StringComparison.Ordinal);
                var time = double.Parse(value.Text[..(value.Text.Length - (isInMilliseconds ? 2 : 1))], CultureInfo.InvariantCulture) * (isInMilliseconds ? 1 : 1000);

                if (duration is null)
                {
                    duration = time;
                }
                else if (delay is null)
                {
                    delay = time;
                }
                else
                {
                    return null;
                }
            }
            else if (value.Type == CssTypes.Easing && easing is null)
            {
                easing = value.Text;
            }
            else if ((value.Type & CssTypes.Number) != 0 && rounds is null)
            {
                rounds = double.Parse(value.Text, CultureInfo.InvariantCulture);
            }
            else if (keyword == "infinite" && rounds is null)
            {
                rounds = double.PositiveInfinity;
            }
            else if (keyword is "normal" or "reverse" or "alternate" or "alternate-reverse" && direction is null)
            {
                direction = keyword;
            }
            else if (keyword is None or "forwards" or "backwards" or "both" && fill is null)
            {
                fill = keyword;
            }
            else if (keyword is "running" or "paused" && state is null)
            {
                state = keyword;
            }
            else if (name is null && Patterns.Name.IsMatch(word))
            {
                name = word.Trim('"', '\'');
            }
            else
            {
                return null;
            }
        }

        return hasWords && duration is not < 0
            ? new CssAnimation(name ?? None, duration ?? 0, delay ?? 0, rounds ?? 1, easing ?? "ease", direction ?? "normal", fill ?? None, state == "paused")
            : null;
    }

    /// <summary>
    /// Only made when a theme or a class has an animation.
    /// </summary>
    private static class Patterns
    {
        public static readonly Regex Space = new(@"\s+", RegexOptions.CultureInvariant);

        public static readonly Regex Name = new(
            @"\A(?!(?:initial|inherit|unset|revert|revert-layer|default)\z)(?:-?[a-z_][\w-]*|--[\w-]+|""[^""]+""|'[^']+')\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    }
}

/// <summary>
/// One step of @keyframes.
/// </summary>
/// <param name="Offset">Its place, from 0 to 1.</param>
/// <param name="Opacity">The opacity, or null when the step does not set it.</param>
/// <param name="Transform">The CSS transform, or null when the step does not set it.</param>
/// <param name="Easing">The CSS easing up to the next step, or null for that of the animation.</param>
internal sealed record CssKeyframe(double Offset, double? Opacity, string? Transform, string? Easing);

/// <summary>
/// The @keyframes with one name.
/// </summary>
/// <param name="Text">What it is made of. Two with the same text are the same.</param>
/// <param name="Steps">The steps in the order of their places, with one for each place.</param>
internal sealed record CssKeyframes(string Text, IReadOnlyList<CssKeyframe> Steps)
{
    public const string Start = "@keyframes";

    /// <summary>
    /// The @keyframes of Tailwind's default theme.
    /// </summary>
    public static IReadOnlyDictionary<string, CssKeyframes> Defaults { get; } = new Dictionary<string, CssKeyframes>(StringComparer.Ordinal)
    {
        ["spin"] = ReadDefault("to { transform: rotate(360deg); }"),
        ["ping"] = ReadDefault("75%, 100% { transform: scale(2); opacity: 0; }"),
        ["pulse"] = ReadDefault("50% { opacity: 0.5; }"),
        ["bounce"] = ReadDefault(
            "0%, 100% { transform: translateY(-25%); animation-timing-function: cubic-bezier(0.8, 0, 1, 1); } " +
            "50% { transform: none; animation-timing-function: cubic-bezier(0, 0, 0.2, 1); }"),
    };

    /// <summary>
    /// Reads what stands between the braces. As in CSS, a wrong part is left out and the others still count.
    /// </summary>
    /// <param name="body">The steps, without comments.</param>
    /// <param name="replaceVariables">
    /// Puts the values in the place of the variables, or returns null and what is wrong with them, without a period.
    /// </param>
    /// <param name="report">Takes a mistake and which part of the text it is about.</param>
    public static CssKeyframes Read(string body, Func<string, (string? Text, string Problem)> replaceVariables, ThemeProblemHandler report)
    {
        var steps = new SortedDictionary<double, CssKeyframe>();
        var parts = new List<string>();
        var position = 0;

        while (body[position..].Trim().Length > 0)
        {
            var open = body.IndexOf('{', position);

            if (open < 0)
            {
                Report("is not a step. A step looks like 50% { opacity: 0.5; }.", position, body.Length);
                break;
            }

            var close = body.IndexOf('}', open);
            var end = close < 0 ? body.Length : close;
            var places = ReadPlaces(position, open);
            var (opacity, transform, easing) = ReadStep(open + 1, end);

            foreach (var place in places)
            {
                var known = steps.TryGetValue(place, out var other) ? other : new CssKeyframe(place, null, null, null);
                steps[place] = new CssKeyframe(place, opacity ?? known.Opacity, transform ?? known.Transform, easing ?? known.Easing);
            }

            position = Math.Min(end + 1, body.Length);
        }

        foreach (var step in steps.Values)
        {
            parts.Add(FormattableString.Invariant($"{step.Offset}:{step.Opacity}:{step.Transform}:{step.Easing}"));
        }

        return new CssKeyframes(string.Join("|", parts), [.. steps.Values]);

        List<double> ReadPlaces(int start, int end)
        {
            var places = new List<double>();
            var isValid = true;

            foreach (var (from, to) in SplitAt(',', start, end))
            {
                var name = body[from..to].Trim().ToLowerInvariant();
                var value = CssValue.Read(name);
                var place = name == "from" ? 0
                    : name == "to" ? 1
                    : value.Type == CssTypes.Percentage ? double.Parse(value.Text[..(value.Text.Length - 1)], CultureInfo.InvariantCulture) / 100
                    : -1;

                if (place is < 0 or > 1)
                {
                    Report("is not the place of a step. Use from, to or a percentage from 0% to 100%.", from, to);
                    isValid = false;
                }

                places.Add(place);
            }

            return isValid ? places : [];
        }

        (double? Opacity, string? Transform, string? Easing) ReadStep(int start, int end)
        {
            double? opacity = null;
            string? transform = null, easing = null;

            foreach (var (from, to) in SplitAt(';', start, end))
            {
                var colon = body.IndexOf(':', from, to - from);

                if (body[from..to].Trim().Length == 0)
                {
                    continue;
                }

                if (colon < 0)
                {
                    Report("has no colon between the name and the value.", from, to);
                    continue;
                }

                var property = body[from..colon].Trim().ToLowerInvariant();

                if (property is not ("opacity" or "transform" or "animation-timing-function"))
                {
                    Report("is not supported in @keyframes. Only opacity, transform and animation-timing-function are.", from, colon);
                    continue;
                }

                var (text, problem) = replaceVariables(Patterns.Space.Replace(body[(colon + 1)..to].Trim(), " "));

                if (text is null)
                {
                    Report($"cannot be used: {problem}.", colon + 1, to);
                    continue;
                }

                var value = CssValue.Read(text);
                var isValid = false;

                if (property == "opacity" && (value.Type & (CssTypes.AnyNumber | CssTypes.AnyPercentage)) != 0)
                {
                    var isPercentage = value.Text.EndsWith("%", StringComparison.Ordinal);
                    var number = double.Parse(value.Text[..(value.Text.Length - (isPercentage ? 1 : 0))], CultureInfo.InvariantCulture) / (isPercentage ? 100 : 1);
                    (opacity, isValid) = (Math.Max(0, Math.Min(1, number)), true);
                }
                else if (property == "transform" && Patterns.Transform.IsMatch(text))
                {
                    (transform, isValid) = (text, true);
                }
                else if (property == "animation-timing-function" && value.Type == CssTypes.Easing)
                {
                    (easing, isValid) = (text, true);
                }

                if (!isValid)
                {
                    Report($"is not a value that {property} can have here.", colon + 1, to);
                }
            }

            return (opacity, transform, easing);
        }

        // A comma or a semicolon between parentheses belongs to the value.
        IEnumerable<(int From, int To)> SplitAt(char separator, int start, int end)
        {
            var (depth, from) = (0, start);

            for (var index = start; index < end; index++)
            {
                depth += body[index] == '(' ? 1 : body[index] == ')' ? -1 : 0;

                if (body[index] == separator && depth == 0)
                {
                    yield return (from, index);
                    from = index + 1;
                }
            }

            yield return (from, end);
        }

        void Report(string message, int start, int end)
        {
            var text = body[start..end];
            var trimmed = text.Trim();
            report($"'{trimmed}' {message}", start + text.Length - text.TrimStart().Length, trimmed.Length);
        }
    }

    private static CssKeyframes ReadDefault(string body) => Read(body, static text => (text, string.Empty), static (_, _, _) => { });

    /// <summary>
    /// Only made when a theme or a class has an animation.
    /// </summary>
    private static class Patterns
    {
        private const string Number = @"[+-]?(?:\d+(?:\.\d+)?|\.\d+)";
        private const string Length = $@"\s*(?:{Number}(?:px|rem|%)|[+-]?0(?:\.0+)?)\s*";
        private const string Depth = $@"\s*(?:{Number}(?:px|rem)|[+-]?0(?:\.0+)?)\s*";
        private const string Factor = $@"\s*{Number}%?\s*";
        private const string Angle = $@"\s*(?:{Number}(?:deg|g?rad|turn)|0)\s*";

        public static readonly Regex Space = new(@"\s+", RegexOptions.CultureInvariant);

        /// <summary>
        /// The functions that the class transform-[...] knows, with the values that they can have.
        /// </summary>
        public static readonly Regex Transform = new(
            $@"\A(?:none|(?:(?:translate\({Length}(?:,{Length})?|translate[xy]\({Length}|translatez\({Depth}|translate3d\({Length},{Length},{Depth}|" +
            $@"scale\({Factor}(?:,{Factor})?|scale[xyz]\({Factor}|scale3d\({Factor},{Factor},{Factor}|" +
            $@"rotate[xyz]?\({Angle}|rotate3d\((?:\s*{Number}\s*,){{3}}{Angle}|skew\({Angle}(?:,{Angle})?|skew[xy]\({Angle}|" +
            $@"perspective\((?:\s*none\s*|(?!\s*-){Depth})|matrix\((?:\s*{Number}\s*,){{5}}\s*{Number}\s*|matrix3d\((?:\s*{Number}\s*,){{15}}\s*{Number}\s*)\)\s*)+)\z",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    }
}
