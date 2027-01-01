using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TwClass.Theme;

/// <summary>
/// Calculates calc(), min(), max() and clamp() of CSS, as far as the result does not depend on the layout, and writes cm, mm,
/// Q, in, pc and pt in pixels. The library, the build check and the Visual Studio extension use this file. The VS Code
/// extension does the same in cssMath.ts; class-list/math-cases.json tests both.
/// </summary>
internal static class CssMath
{
    /// <summary>
    /// The font size that stands for any other one where only the type of a value with em counts, and the one of a browser.
    /// </summary>
    public const double UsualFontSize = 16;

    private const string Pixels = "px";

    /// <summary>
    /// The size of 1vw that stands for any other one where only the type of a value counts.
    /// </summary>
    private const double UsualPart = 10;

    // Chrome has no length above this one.
    private const double LargestLength = 33554400;

    private static readonly string[] FontUnits = ["em", "ex", "ch", "ic", "cap", "lh"];

    private static readonly string[] ViewportUnits = ["vw", "vh", "vi", "vb", "vmin", "vmax"];

    private static readonly Dictionary<string, (string Unit, double Factor)> Units = new(StringComparer.Ordinal)
    {
        ["rem"] = (Pixels, UsualFontSize),
        ["in"] = (Pixels, 96),
        ["cm"] = (Pixels, 96 / 2.54),
        ["mm"] = (Pixels, 96 / 25.4),
        ["q"] = (Pixels, 96 / 101.6),
        ["pc"] = (Pixels, 16),
        ["pt"] = (Pixels, 96 / 72.0),
        ["turn"] = ("deg", 360),
        ["grad"] = ("deg", 0.9),
        ["rad"] = ("deg", 180 / Math.PI),
        ["s"] = ("ms", 1000),
    };

    /// <summary>
    /// Whether <see cref="Fold"/> has something to do in a text.
    /// </summary>
    public static bool IsNeeded(string text) => Patterns.Part.Matches(text).Cast<Match>().Any(static match => match.Groups["start"].Success || match.Groups["unit"].Success);

    /// <summary>
    /// Whether a text is one calculation and nothing else.
    /// </summary>
    public static bool IsWhole(string text) =>
        Patterns.Part.Match(text) is { Index: 0 } match && match.Groups["start"].Success && FindEnd(text, match.Length - 1) == text.Length;

    /// <summary>
    /// Whether a text starts with a calculation.
    /// </summary>
    public static bool IsStart(string text) => Patterns.AnyFunction.Match(text) is { Success: true, Index: 0 };

    /// <summary>
    /// Whether a text has a calculation that is right in CSS, but that the library cannot do: one with a unit or a function that
    /// is not supported, such as 1rlh or round(), or one with a percentage for a class that does not take it.
    /// </summary>
    /// <param name="text">A value, in which an underscore can stand for a space.</param>
    /// <param name="hasPercentages">Whether the class can calculate with a percentage and a length.</param>
    public static bool IsOpen(string text, bool hasPercentages = false)
    {
        var sizeOf = UsualSizes(hasPercentages);

        foreach (Match match in Patterns.AnyFunction.Matches(text))
        {
            var end = FindEnd(text, match.Index + match.Length - 1);

            if (end > 0 && Evaluate(text.Substring(match.Index, end - match.Index), sizeOf) is { IsSingle: false })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Sizes that stand for any other ones where only the type of a value counts.
    /// </summary>
    public static Func<string, double?> UsualSizes(bool hasPercentages) => unit =>
        unit == "em" ? UsualFontSize
        : IsPartOfFont(unit) ? UsualPart
        : unit == "%" ? (hasPercentages ? UsualPart : null)
        : IsPartOfLayout(unit) ? UsualPart
        : null;

    /// <summary>
    /// Whether a unit follows the font of the element: em, ch, lh. Those of the root of a page, such as rch, do not exist here.
    /// </summary>
    public static bool IsPartOfFont(string unit) => Array.IndexOf(FontUnits, unit) >= 0;

    /// <summary>
    /// Whether a unit is a part of the window or of a container: vw, dvh, cqmin.
    /// </summary>
    private static bool IsPartOfLayout(string unit) => unit.StartsWith("cq", StringComparison.Ordinal) || Array.IndexOf(ViewportUnits, unit.TrimStart('s', 'l', 'd')) >= 0;

    /// <summary>
    /// Calculates a length. Returns null when the text is something else, or needs another size.
    /// </summary>
    /// <param name="text">One calculation, in which an underscore can stand for a space.</param>
    /// <param name="sizeOf">The pixels that 1 of a unit stands for, or null when that is not known.</param>
    public static double? Measure(string text, Func<string, double?> sizeOf) =>
        Evaluate(text, sizeOf) is { IsSingle: true } value && value.Terms.TryGetValue(Pixels, out var pixels) ? Limit(Pixels, pixels) : null;

    /// <summary>
    /// Writes the calculations of a class as CSS needs them. As in Tailwind, the spaces around the operators can be missing:
    /// calc(1rem+2px) becomes calc(1rem_+_2px).
    /// </summary>
    public static string AddSpaces(string text)
    {
        if (!Patterns.AnyFunction.IsMatch(text))
        {
            return text;
        }

        var result = new StringBuilder(text.Length + 8);
        var isMath = new Stack<bool>();

        for (var index = 0; index < text.Length; index++)
        {
            var current = text[index];

            if (current == '(')
            {
                var start = index;

                while (start > 0 && text[start - 1] is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
                {
                    start--;
                }

                // Parentheses without a name belong to the calculation around them.
                isMath.Push(start == index ? isMath.Count > 0 && isMath.Peek() : Patterns.FunctionName.IsMatch(text.Substring(start, index - start)));
            }
            else if (current == ')' && isMath.Count > 0)
            {
                isMath.Pop();
            }
            else if (current is '+' or '-' or '*' or '/' && isMath.Count > 0 && isMath.Peek() && IsOperator(text, index, result, out var hasSpace))
            {
                result.Append(hasSpace ? string.Empty : "_").Append(current).Append(index + 1 < text.Length && IsSpace(text[index + 1]) ? string.Empty : "_");
                continue;
            }

            result.Append(current);
        }

        return result.ToString();
    }

    private static bool IsOperator(string text, int index, StringBuilder before, out bool hasSpace)
    {
        var last = before.Length - 1;
        hasSpace = last >= 0 && IsSpace(before[last]);

        while (last > 0 && IsSpace(before[last]))
        {
            last--;
        }

        var previous = before[last];
        var next = index + 1 < text.Length ? text[index + 1] : ' ';

        // The sign of a number, also of its exponent, and a dash in a name are no operators.
        if (previous is '+' or '-' or '*' or '/' or '(' or ',' || (previous is 'e' or 'E' && last > 0 && IsDigit(before[last - 1]) && IsDigit(next)))
        {
            return false;
        }

        return hasSpace || IsDigit(previous) || IsDigit(next) || previous == ')' || next is '(' or '+' or '-' or '*' or '/' ||
            Patterns.EndOfNumber.IsMatch(before.ToString());
    }

    /// <summary>
    /// Replaces --spacing(4) by a calculation with the spacing unit of the theme.
    /// </summary>
    /// <param name="text">A class or the value of a variable.</param>
    /// <param name="unit">What stands for the unit: 4px or var(--spacing).</param>
    /// <param name="space">What stands for a space.</param>
    public static string ReplaceSpacing(string text, string unit, string space)
    {
        const string name = "--spacing(";

        for (var start = text.IndexOf(name, StringComparison.Ordinal); start >= 0; start = text.IndexOf(name, start + 1, StringComparison.Ordinal))
        {
            var end = FindEnd(text, start + name.Length - 1);
            var content = end < 0 ? string.Empty : text.Substring(start + name.Length, end - start - name.Length - 1);

            // Tailwind takes exactly one number.
            if (content.Trim(' ', '_').Length > 0 && CssValue.Split(content, ',').Count() == 1)
            {
                text = $"{text.Substring(0, start)}calc({unit}{space}*{space}{content}){text.Substring(end)}";
            }
        }

        return text;
    }

    /// <summary>
    /// Writes the result in the place of each calculation that has one, and pixels in the place of cm, mm, Q, in, pc and pt.
    /// </summary>
    /// <param name="text">A value, in which an underscore can stand for a space.</param>
    /// <param name="fontSize">The size of 1em in a calculation. Without it, only calc(1em * 2) has a result: 2em.</param>
    /// <param name="isPositive">Whether CSS takes 0 for a result that is smaller.</param>
    public static string Fold(string text, double? fontSize = null, bool isPositive = false) =>
        Fold(text, fontSize is null ? static _ => null : unit => unit == "em" ? fontSize : null, isPositive);

    /// <summary>
    /// Does the same with the sizes of other units.
    /// </summary>
    /// <param name="text">A value, in which an underscore can stand for a space.</param>
    /// <param name="sizeOf">The pixels that 1 of a unit in a calculation stands for, or null when that is not known.</param>
    /// <param name="isPositive">Whether CSS takes 0 for a result that is smaller.</param>
    public static string Fold(string text, Func<string, double?> sizeOf, bool isPositive = false)
    {
        var result = new StringBuilder();
        var position = 0;

        for (var match = Patterns.Part.Match(text); match.Success; match = Patterns.Part.Match(text, position))
        {
            result.Append(text, position, match.Index - position);
            position = match.Index + match.Length;
            var part = match.Value;

            if (match.Groups["unit"].Success)
            {
                part = Write(new Value(Pixels, Parse(match.Groups["number"].Value) * Units[match.Groups["unit"].Value.ToLowerInvariant()].Factor));
            }
            else if (match.Groups["start"].Success && FindEnd(text, position - 1) is > 0 and var end)
            {
                part = text.Substring(match.Index, end - match.Index);
                position = end;
                part = Evaluate(part, sizeOf) is { IsSingle: true } value ? Write(isPositive ? value.Map(static number => Math.Max(0, number)) : value) : part;
            }

            result.Append(part);
        }

        return result.Append(text, position, text.Length - position).ToString();
    }

    /// <summary>
    /// Writes a number without an exponent and with ten decimals at most.
    /// </summary>
    public static string Write(double number)
    {
        var text = number.ToString("0.##########", CultureInfo.InvariantCulture);
        return text == "-0" ? "0" : text;
    }

    /// <summary>
    /// Writes a length, which is never longer than a browser allows.
    /// </summary>
    public static string WritePixels(double pixels) => Write(new Value(Pixels, pixels));

    private static string Write(Value value)
    {
        var (unit, number) = value.Terms.Single();
        return Write(Limit(unit, number)) + unit;
    }

    private static double Limit(string unit, double number)
    {
        var largest = unit == Pixels ? LargestLength : int.MaxValue;
        return double.IsNaN(number) ? 0 : Math.Max(-largest, Math.Min(largest, number));
    }

    private static double Parse(string number) => double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture);

    /// <summary>
    /// Finds the position after the parenthesis that closes the one at a position, or -1.
    /// </summary>
    private static int FindEnd(string text, int open)
    {
        var depth = 0;

        for (var index = open; index < text.Length; index++)
        {
            depth += text[index] == '(' ? 1 : text[index] == ')' ? -1 : 0;

            if (depth == 0)
            {
                return index + 1;
            }
        }

        return -1;
    }

    private static bool IsSpace(char character) => character == '_' || char.IsWhiteSpace(character);

    private static bool IsDigit(char character) => character is >= '0' and <= '9';

    /// <summary>
    /// Calculates a function, or returns null when it is wrong in CSS.
    /// </summary>
    private static Value? Evaluate(string text, Func<string, double?> sizeOf)
    {
        var parser = new Parser(text, sizeOf);
        return parser.ReadValue() is { } value && parser.IsAtEnd ? value : null;
    }

    /// <summary>
    /// A sum with one number for each unit, where px stands for all fixed lengths, deg for all angles and ms for all times.
    /// </summary>
    private sealed class Value(Dictionary<string, double> terms, bool isOpen)
    {
        public Value(string unit, double number)
            : this(new Dictionary<string, double>(StringComparer.Ordinal) { [unit] = number }, false)
        {
        }

        public Dictionary<string, double> Terms { get; } = terms;

        /// <summary>
        /// Whether the result is not known, so that only the units of the terms count.
        /// </summary>
        public bool IsOpen { get; } = isOpen;

        public bool IsSingle => !IsOpen && Terms.Count == 1;

        public bool IsNumber => Terms.Count == 1 && Terms.ContainsKey(string.Empty);

        public Value Map(Func<double, double> map) => new(Terms.ToDictionary(static term => term.Key, term => map(term.Value), StringComparer.Ordinal), IsOpen);

        /// <summary>
        /// Adds two values, or returns null when CSS cannot add their types. A percentage can be a part of anything but a number.
        /// </summary>
        public Value? Add(Value other, double sign = 1)
        {
            var kinds = Terms.Keys.Concat(other.Terms.Keys).Select(KindOf).Distinct().ToArray();

            if (kinds.Length > 2 || (kinds.Length == 2 && (!kinds.Contains('%') || kinds.Contains('n'))))
            {
                return null;
            }

            var sum = new Dictionary<string, double>(Terms, StringComparer.Ordinal);

            foreach (var term in other.Terms)
            {
                sum[term.Key] = (sum.TryGetValue(term.Key, out var number) ? number : 0) + (sign * term.Value);
            }

            return new Value(sum, IsOpen || other.IsOpen);
        }

        private static char KindOf(string unit) => unit switch
        {
            "" => 'n',
            "%" => '%',
            "deg" => 'a',
            "ms" => 't',
            _ => 'l',
        };
    }

    /// <summary>
    /// Reads a calculation from left to right. Every method returns null for a mistake.
    /// </summary>
    private sealed class Parser(string text, Func<string, double?> sizeOf)
    {
        private int _position;

        public bool IsAtEnd => _position == text.Length;

        public Value? ReadValue()
        {
            SkipSpaces();

            if (TryTake('('))
            {
                return ReadSum() is { } inner && TryTake(')') ? inner : null;
            }

            var match = Patterns.Number.Match(text, _position);

            if (match.Success)
            {
                _position += match.Length;
                var unit = match.Groups["unit"].Value.ToLowerInvariant();
                var number = Parse(match.Groups["number"].Value);

                return Units.TryGetValue(unit, out var known) ? new Value(known.Unit, number * known.Factor)
                    : sizeOf(unit) is { } size ? new Value(Pixels, number * size)
                    : new Value(unit, number);
            }

            match = Patterns.Constant.Match(text, _position);

            if (match.Success)
            {
                _position += match.Length;
                return new Value(string.Empty, match.Value.ToLowerInvariant() switch
                {
                    "pi" => Math.PI,
                    "e" => Math.E,
                    "nan" => double.NaN,
                    "infinity" => double.PositiveInfinity,
                    _ => double.NegativeInfinity,
                });
            }

            match = Patterns.Function.Match(text, _position);
            return match.Success ? ReadFunction(match) : null;
        }

        private Value? ReadFunction(Match match)
        {
            var end = FindEnd(text, _position + match.Length - 1);
            var name = match.Groups["name"].Value.ToLowerInvariant();

            if (name is not ("calc" or "min" or "max" or "clamp"))
            {
                // Right in CSS, but the result is not known here.
                _position = Math.Max(end, _position);
                return end < 0 ? null : new Value(new Dictionary<string, double>(StringComparer.Ordinal), true);
            }

            _position += match.Length;
            var values = new List<Value?>();

            do
            {
                SkipSpaces();
                var none = name == "clamp" && values.Count != 1 ? Patterns.None.Match(text, _position) : Match.Empty;

                if (none.Success)
                {
                    _position += none.Length;
                    SkipSpaces();
                    values.Add(null);
                }
                else if (ReadSum() is { } value)
                {
                    values.Add(value);
                }
                else
                {
                    return null;
                }
            }
            while (TryTake(','));

            if (!TryTake(')') || (name == "calc" && values.Count != 1) || (name == "clamp" && values.Count != 3))
            {
                return null;
            }

            var known = values.Where(static value => value is not null).Select(static value => value!).ToList();
            var all = known[0];

            foreach (var value in known.Skip(1))
            {
                if (all.Add(value) is not { } sum)
                {
                    return null;
                }

                all = sum;
            }

            if (known.Count == 1)
            {
                return all;
            }

            if (all.IsOpen || all.Terms.Count != 1)
            {
                return new Value(all.Terms, true);
            }

            var unit = all.Terms.Keys.Single();
            var numbers = known.ConvertAll(static value => value.Terms.Values.Single());

            // As in CSS, the smallest value of clamp() wins over the largest one.
            return new Value(unit, name switch
            {
                "min" => numbers.Aggregate(Math.Min),
                "max" => numbers.Aggregate(Math.Max),
                _ when values[0] is null => Math.Min(numbers[0], numbers[1]),
                _ when values[2] is null => Math.Max(numbers[0], numbers[1]),
                _ => Math.Max(numbers[0], Math.Min(numbers[1], numbers[2])),
            });
        }

        private Value? ReadSum()
        {
            var sum = ReadProduct();

            while (sum is not null)
            {
                var start = _position;
                SkipSpaces();

                // CSS needs a space on both sides, because 1px -2px are two values.
                if (_position == start || _position + 1 >= text.Length || text[_position] is not ('+' or '-') || !IsSpace(text[_position + 1]))
                {
                    break;
                }

                var sign = text[_position] == '-' ? -1 : 1;
                _position++;
                sum = ReadProduct() is { } next ? sum.Add(next, sign) : null;
            }

            return sum;
        }

        private Value? ReadProduct()
        {
            var product = ReadValue();

            while (product is not null)
            {
                SkipSpacesBefore('*', '/');

                if (TryTake('*'))
                {
                    product = ReadValue() is { } factor ? Multiply(product, factor) : null;
                }
                else if (TryTake('/'))
                {
                    product = ReadValue() is { } divisor ? Divide(product, divisor) : null;
                }
                else
                {
                    break;
                }
            }

            return product;
        }

        private static Value? Multiply(Value left, Value right)
        {
            var (number, other) = left.IsNumber ? (left, right) : (right, left);
            return !IsFactor(number) ? null
                : number.IsOpen || other.IsOpen ? new Value(other.Terms, true)
                : other.Map(value => value * number.Terms[string.Empty]);
        }

        private static Value? Divide(Value left, Value right)
        {
            if (IsFactor(right))
            {
                return left.IsOpen || right.IsOpen ? new Value(left.Terms, true) : left.Map(value => value / right.Terms[string.Empty]);
            }

            // A length divided by a length is a number.
            return left.IsNumber || left.Add(right) is null ? null
                : left.IsSingle && right.IsSingle && left.Terms.Keys.Single() == right.Terms.Keys.Single()
                    ? new Value(string.Empty, left.Terms.Values.Single() / right.Terms.Values.Single())
                    : new Value(new Dictionary<string, double>(StringComparer.Ordinal) { [string.Empty] = 0 }, true);
        }

        // Nobody knows here what an unsupported function gives.
        private static bool IsFactor(Value value) => value.IsNumber || value.Terms.Count == 0;

        private bool TryTake(char character)
        {
            if (character is ')' or ',')
            {
                SkipSpaces();
            }

            var isNext = _position < text.Length && text[_position] == character;
            _position += isNext ? 1 : 0;
            return isNext;
        }

        private void SkipSpaces()
        {
            while (_position < text.Length && IsSpace(text[_position]))
            {
                _position++;
            }
        }

        // The sum has to see the space in front of its operator.
        private void SkipSpacesBefore(char first, char second)
        {
            var start = _position;
            SkipSpaces();

            if (_position == text.Length || (text[_position] != first && text[_position] != second))
            {
                _position = start;
            }
        }
    }

    /// <summary>
    /// Only made when a class or a theme has a value of its own.
    /// </summary>
    private static class Patterns
    {
        private const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
        private const string Names = "calc|min|max|clamp";
        private const string AllNames = Names + "|round|mod|rem|sin|cos|tan|asin|acos|atan2?|pow|sqrt|hypot|log|exp|abs|sign";
        private const string AllUnits = "px|cm|mm|q|in|pc|pt|r?(?:em|ex|ch|ic|lh|cap)|[sld]?v(?:w|h|i|b|min|max)|cq(?:w|h|i|b|min|max)|deg|grad|rad|turn|m?s";
        private const string PlainNumber = @"[+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:e[+-]?\d+)?";

        /// <summary>
        /// A string or an address, which stay as they are, the start of a calculation, or a length in a fixed unit.
        /// </summary>
        public static readonly Regex Part = new(
            $@"""[^""]*""|'[^']*'|url\([^)]*\)|(?<![a-z\d-])(?<start>(?:{Names})\()|(?<![a-z\d#.+%-])(?<number>{PlainNumber})(?<unit>cm|mm|q|in|pc|pt)(?![a-z\d%-])",
            Options);

        public static readonly Regex AnyFunction = new($@"(?<![a-z\d-])(?:{AllNames})\(", Options);

        public static readonly Regex FunctionName = new($@"\A(?:{AllNames})\z", RegexOptions.CultureInvariant);

        public static readonly Regex EndOfNumber = new(@"(?<![a-z\d-])[\d.]*\d(?:[a-z]+|%)\z", Options);

        public static readonly Regex Number = new($@"\G(?<number>{PlainNumber})(?<unit>%|{AllUnits})?(?![a-z\d%.-])", Options);

        public static readonly Regex Constant = new(@"\G(?:pi|e|nan|-?infinity)(?![a-z\d(-])", Options);

        public static readonly Regex None = new(@"\Gnone(?![a-z\d(-])", Options);

        public static readonly Regex Function = new($@"\G(?<name>{AllNames})\(", Options);
    }
}
