using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Media;
using TwClass.Colors;
using TwClass.Spacing;

namespace TwClass.Theme;

/// <summary>
/// Takes a mistake in the text of a theme, and which part of the text it is about.
/// </summary>
internal delegate void ThemeProblemHandler(string message, int start, int length);

/// <summary>
/// The theme variables that decide which classes and variants there are, and what they mean. Lengths are in pixels.
/// </summary>
internal sealed class ThemeVariables
{
    private const string Initial = "initial";

    private static readonly Dictionary<string, object> Defaults = CreateDefaults();

    private readonly Dictionary<string, double> _spacings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _breakpoints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _containers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Color> _colors = new(StringComparer.Ordinal);

    /// <summary>
    /// Every variable: a <see cref="Color"/>, a length in pixels, or a <see cref="CssValue"/> for the other types.
    /// </summary>
    private readonly Dictionary<string, object> _values;

    /// <summary>
    /// The variables whose value can be anything, with their text: those with names that Tailwind has no classes for, such as
    /// --my-color, and those with a value that is wrong for their classes.
    /// </summary>
    private readonly Dictionary<string, string> _own;

    /// <summary>
    /// The variables whose classes are not the ones that the library has for the default theme: they do what a class with the
    /// variable itself does, such as rounded-(--radius-card) for rounded-card.
    /// </summary>
    private readonly HashSet<string> _changed = new(StringComparer.Ordinal);

    /// <summary>
    /// The default variables that the theme takes away, and whose classes the library would know without them.
    /// </summary>
    private readonly HashSet<string> _removed = new(StringComparer.Ordinal);

    /// <summary>
    /// The shadows with a variable in the place of a whole shadow. See <see cref="FixedLayersOf"/>.
    /// </summary>
    private readonly Dictionary<string, string> _fixedLayers;

    /// <summary>
    /// The @keyframes of the theme, by name. Those of the default theme are there too, unless the theme has others with the
    /// same name.
    /// </summary>
    private readonly Dictionary<string, CssKeyframes> _keyframes;

    private ThemeVariables(
        Dictionary<string, object> values,
        Dictionary<string, string> own,
        Dictionary<string, string>? fixedLayers = null,
        Dictionary<string, CssKeyframes>? keyframes = null)
    {
        _keyframes = keyframes ?? [];
        _values = values;
        _own = own;
        _fixedLayers = fixedLayers ?? [];

        foreach (var (name, value) in values)
        {
            // The library finds plain colors, spacings and widths in the lists below, and only knows the default values of the others.
            var isListed = name.StartsWith(ThemeNamespace.Color, StringComparison.Ordinal) || IsSize(name);

            if (isListed ? value is CssValue : ThemeNamespace.Find(name) is not null && !(Defaults.TryGetValue(name, out var original) && original.Equals(value)))
            {
                _changed.Add(name);
            }

            if (value is Color color)
            {
                _colors[name[ThemeNamespace.Color.Length..]] = color;
            }
            else if (value is double pixels)
            {
                if (name == ThemeNamespace.SpacingUnit)
                {
                    SpacingUnit = pixels;
                }

                AddSize(_breakpoints, ThemeNamespace.Breakpoint, name, pixels);
                AddSize(_containers, ThemeNamespace.Container, name, pixels);
                AddSize(_spacings, ThemeNamespace.Spacing, name, pixels);
            }
        }

        _changed.UnionWith(own.Keys.Where(static name => ThemeNamespace.Find(name) is not null));
        _removed.UnionWith(Defaults.Keys.Where(name =>
            !values.ContainsKey(name) && !own.ContainsKey(name) && ThemeNamespace.Find(name) is not null &&
            !name.StartsWith(ThemeNamespace.Color, StringComparison.Ordinal) && !IsSize(name)));
        ChangesText = _changed.Concat(_removed).Concat(own.Keys).Any(static name =>
            name.StartsWith(ThemeNamespace.Text, StringComparison.Ordinal) || name.StartsWith(ThemeNamespace.Font, StringComparison.Ordinal));
        ChangesShadows = _changed.Concat(_removed).Any(static name => ThemeNamespace.Find(name) is { IsShadow: true });

        HasOtherNamespaces = _changed.Any(static name => ThemeNamespace.Find(name) is { IsOther: true });
        ChangesOpacity = _changed.Any(static name => name.StartsWith(ThemeNamespace.Opacity, StringComparison.Ordinal));

        static bool IsSize(string name) => name == ThemeNamespace.SpacingUnit ||
            Array.Exists([ThemeNamespace.Spacing, ThemeNamespace.Container, ThemeNamespace.Breakpoint], start => name.StartsWith(start, StringComparison.Ordinal));

        static void AddSize(Dictionary<string, double> sizes, string prefix, string name, double pixels)
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal))
            {
                sizes[name[prefix.Length..]] = pixels;
            }
        }
    }

    /// <summary>
    /// The theme of the application, or else Tailwind's default theme.
    /// </summary>
    public static ThemeVariables Current { get; set; } = new(Defaults, []);

    /// <summary>
    /// The variables of Tailwind's default theme that no class of TwClass uses. For the class list tool.
    /// </summary>
    public static IEnumerable<(string Name, CssValue Value)> DefaultsWithoutClasses =>
        Defaults.Where(static item => IsOwnName(item.Key)).Select(static item => (item.Key, Describe(item.Value)));

    /// <summary>
    /// Every variable, in no particular order.
    /// </summary>
    public IEnumerable<string> Names => _values.Keys.Concat(_own.Keys);

    /// <summary>
    /// The widths of sm to 2xl.
    /// </summary>
    public IReadOnlyDictionary<string, double> Breakpoints => _breakpoints;

    /// <summary>
    /// The sizes 3xs to 7xl that @md, w-md, max-w-md and basis-md refer to.
    /// </summary>
    public IReadOnlyDictionary<string, double> Containers => _containers;

    public IReadOnlyDictionary<string, Color> Colors => _colors;

    /// <summary>
    /// The --spacing-* variables, which Tailwind's default theme has none of.
    /// </summary>
    public IReadOnlyDictionary<string, double> Spacings => _spacings;

    /// <summary>
    /// What p-1 stands for, or null when the theme has no --spacing.
    /// </summary>
    public double? SpacingUnit { get; }

    /// <summary>
    /// Whether classes without a variable can mean something else than what the library has for the default theme, apart from
    /// the lists above.
    /// </summary>
    public bool ChangesClasses => _changed.Count > 0 || _removed.Count > 0;

    /// <summary>
    /// Whether it changes a font size, a font or a font weight, or a variable that belongs to one. Most themes do not, and
    /// their classes need no closer look.
    /// </summary>
    public bool ChangesText { get; }

    /// <summary>
    /// Whether it changes a shadow. The names of those can be the same as the names of colors.
    /// </summary>
    public bool ChangesShadows { get; }

    /// <summary>
    /// Whether it has a variable that Tailwind's documentation does not list, such as --border-width-thick. Few themes do.
    /// </summary>
    public bool HasOtherNamespaces { get; }

    /// <summary>
    /// Whether it has names for opacities, which can stand after the slash of a color too.
    /// </summary>
    public bool ChangesOpacity { get; }

    /// <summary>
    /// Which shadows in the list of a variable keep their color with a color class or an opacity, with a 1 for each of those
    /// and a 0 for the others. As in Tailwind, these are the ones that come from another variable as a whole:
    /// --shadow-card: var(--shadow-md). Empty when there are none.
    /// </summary>
    public string FixedLayersOf(string name) => _fixedLayers.TryGetValue(name, out var layers) ? layers : string.Empty;

    /// <summary>
    /// The @keyframes with a name, or null when neither the theme nor the default theme has them.
    /// </summary>
    public CssKeyframes? FindKeyframes(string name) => FindKeyframes(name, _keyframes);

    private static CssKeyframes? FindKeyframes(string name, Dictionary<string, CssKeyframes> own) =>
        own.TryGetValue(name, out var found) || CssKeyframes.Defaults.TryGetValue(name, out found) ? found : null;

    /// <summary>
    /// The text of an animation of Tailwind's default theme, or null for another name.
    /// </summary>
    public static string? FindDefaultAnimation(string name) =>
        Defaults.TryGetValue(ThemeNamespace.Animate + name, out var value) ? ((CssValue)value).Text : null;

    /// <summary>
    /// Whether the classes of a variable have to read it.
    /// </summary>
    public bool IsChanged(string name) => _changed.Contains(name);

    /// <summary>
    /// Whether the theme takes a default variable away, and with it the classes that the library has for it.
    /// </summary>
    public bool IsRemoved(string name) => _removed.Contains(name);

    /// <summary>
    /// Whether the value is one that the classes of the variable cannot have. For the editors and the class list tool.
    /// </summary>
    public bool IsWrong(string name) => !IsOwnName(name) && _own.ContainsKey(name);

    /// <summary>
    /// Whether a variable can have this value. For the editors.
    /// </summary>
    public static bool CanBe(string name, CssValue value) => TryParseValue(name, value.Text, out _);

    /// <summary>
    /// Finds the variable of a class, such as --radius-card for rounded-card. As in Tailwind, one with an underscore is for a
    /// class with a dot. Null when neither the theme nor the default theme has it.
    /// </summary>
    public string? FindName(string prefix, string value)
    {
        var name = prefix + value;
        return Has(name) ? name
            // Tailwind looks up shadows only with the name as it is.
            : value.Contains('.') && !prefix.EndsWith(ThemeNamespace.Shadow[1..], StringComparison.Ordinal) && Has(prefix + value.Replace('.', '_')) ? prefix + value.Replace('.', '_')
            : null;

        // --text-shadow-md is no size for text-shadow-md, and --text-sm--line-height belongs to another one.
        bool Has(string other) => (Contains(other) || _removed.Contains(other)) && ThemeNamespace.Find(other) is { Suffix.Length: 0 } found && found.Prefix == prefix;
    }

    /// <summary>
    /// Finds the variable for what stands after the slash of a color, or null when it has none: --opacity-half for bg-red-500/half.
    /// </summary>
    public string? FindOpacity(string modifier) =>
        ChangesOpacity && modifier.AsSpan().IndexOfAny('[', '(') < 0 ? FindName(ThemeNamespace.Opacity, modifier) : null;

    /// <summary>
    /// Whether the theme has the variable. Its value can still be wrong.
    /// </summary>
    public bool Contains(string name) => _values.ContainsKey(name) || _own.ContainsKey(name);

    /// <summary>
    /// The fonts of Tailwind's default theme that have this text: sans, serif or mono.
    /// </summary>
    public static string? FindDefaultFonts(string text) =>
        Array.Find(["sans", "serif", "mono"], name => ((CssValue)Defaults[ThemeNamespace.Font + name]).Text == text);

    /// <summary>
    /// Finds the value that a class gets for var(--name), or says why there is none.
    /// </summary>
    /// <param name="colorText">Writes a color of the theme in another way than #rrggbb, or returns null.</param>
    public bool TryGetValue(string name, out CssValue value, out string problem, Func<string, string?>? colorText = null)
    {
        problem = string.Empty;

        if (_values.TryGetValue(name, out var known))
        {
            value = Describe(known);
            return true;
        }

        var text = TextOf(
            name,
            [],
            _own,
            other => _values.TryGetValue(other, out var found) ? colorText?.Invoke(other) ?? Describe(found).Text : null,
            out var missing);
        value = text is null ? default : CssValue.Read(text);

        if (text is null)
        {
            problem = missing is null ? $"'{name}' refers to itself"
                : missing == name ? $"the theme has no '{name}'"
                : $"'{name}' refers to '{missing}', which the theme does not have";
        }

        return text is not null;
    }

    /// <summary>
    /// Finds a --spacing-* variable. As in Tailwind, one with an underscore is for a class with a dot.
    /// </summary>
    public bool TryGetSpacing(string name, out double pixels) =>
        _spacings.TryGetValue(name, out pixels) || (name.Contains('.') && _spacings.TryGetValue(name.Replace('.', '_'), out pixels));

    /// <summary>
    /// Reads the content of an @theme block on top of Tailwind's default theme. A mistake is reported. As in CSS, a variable
    /// with a wrong value still has it, and its classes do what they do with any wrong value. TwClass.Analyzers compiles this
    /// file too, to report mistakes during the build.
    /// </summary>
    public static ThemeVariables Parse(string? css, ThemeProblemHandler report)
    {
        if (css is null || css.Trim().Length == 0)
        {
            return new ThemeVariables(Defaults, []);
        }

        var values = new Dictionary<string, object>(Defaults, StringComparer.Ordinal);

        // References are looked up at the end, so that they see the last value of a variable.
        var references = new Dictionary<string, (string Target, TextPart Part)>(StringComparer.Ordinal);

        // What an own variable is for is not known here, so its value is only checked where a class uses it.
        var own = new Dictionary<string, string>(StringComparer.Ordinal);
        var ownParts = new Dictionary<string, TextPart>(StringComparer.Ordinal);

        // Values that the classes of the variable cannot have.
        var wrong = new Dictionary<string, string>(StringComparer.Ordinal);

        // Where the values of the animations are, whose @keyframes can come later.
        var animations = new Dictionary<string, TextPart>(StringComparer.Ordinal);
        var blocks = new List<TextPart>();

        foreach (var declaration in SplitDeclarations(css, report))
        {
            if (IsKeyframes(declaration.Text))
            {
                blocks.Add(declaration);
                continue;
            }

            var colon = declaration.Text.IndexOf(':');

            if (colon < 0)
            {
                Report($"'{declaration.Text}' has no colon between the name and the value.", declaration);
                continue;
            }

            var name = declaration.Slice(0, colon);

            if (FindMistakeInName(name.Text) is { } mistake)
            {
                Report(mistake, name);
            }
            else
            {
                Declare(name.Text, declaration.Slice(colon + 1, declaration.Text.Length));
            }
        }

        foreach (var name in own.Keys)
        {
            if (TextOf(name, [], own, KnownText, out var missing) is null && missing is null)
            {
                Report($"'{name}' refers to itself.", ownParts[name]);
            }
        }

        var found = references.Keys.ToDictionary(static name => name, name => TryFollow(name, out var value) ? value : null, StringComparer.Ordinal);

        foreach (var (name, value) in found)
        {
            if (value is null)
            {
                wrong[name] = ReplaceSpacing(references[name].Part.Text);
            }
            else
            {
                values[name] = value;
            }
        }

        var fixedLayers = found.Keys
            .Where(static name => ThemeNamespace.Find(name) is { IsShadow: true })
            .Select(name => (Name: name, Layers: FindFixedLayers(name, references[name].Part.Text)))
            .Where(static item => item.Layers.Contains('1'))
            .ToDictionary(static item => item.Name, static item => item.Layers, StringComparer.Ordinal);

        foreach (var (name, text) in wrong)
        {
            own[name] = Patterns.LineBreak.Replace(text, " ");
        }

        var keyframes = new Dictionary<string, CssKeyframes>(StringComparer.Ordinal);

        foreach (var block in blocks)
        {
            ReadKeyframes(block);
        }

        foreach (var (name, part) in animations)
        {
            if (values.TryGetValue(name, out var value) && !wrong.ContainsKey(name) &&
                CssAnimation.Parse(((CssValue)value).Text)!.FirstOrDefault(animation => animation.Name != CssAnimation.None && FindKeyframes(animation.Name, keyframes) is null) is { } missing)
            {
                Report($"'{name}' needs '{CssKeyframes.Start} {missing.Name}', which the theme does not have.", part);
            }
        }

        return new ThemeVariables(wrong.Count == 0 ? values : Without(values, wrong.ContainsKey), own, fixedLayers, keyframes);

        // As in CSS, the last ones with a name take the place of the others.
        void ReadKeyframes(TextPart block)
        {
            var open = block.Text.IndexOf('{');
            var name = block.Slice(CssKeyframes.Start.Length, open < 0 ? block.Text.Length : open);
            var isClosed = block.Text.Count(static character => character == '{') == block.Text.Count(static character => character == '}');

            if (open < 0 || !isClosed)
            {
                Report($"'{CssKeyframes.Start} {name.Text}' has no {(open < 0 ? "steps between '{' and '}'" : "'}' at its end")}.", name.Text.Length > 0 ? name : block.Slice(0, CssKeyframes.Start.Length));
            }

            if (open < 0)
            {
                return;
            }

            if (CssAnimation.Parse(name.Text) is not [{ Duration: 0, Rounds: 1 } animation] || animation.Name == CssAnimation.None)
            {
                Report(name.Text.Length == 0 ? $"'{CssKeyframes.Start}' has no name." : $"'{name.Text}' is not a valid name for '{CssKeyframes.Start}'.", name.Text.Length > 0 ? name : block.Slice(0, CssKeyframes.Start.Length));
                return;
            }

            keyframes[animation.Name] = CssKeyframes.Read(
                block.Text[(open + 1)..(block.Text.Length - (isClosed ? 1 : 0))],
                Substitute,
                (message, start, length) => report(message, block.Start + open + 1 + start, length));
        }

        (string? Text, string Problem) Substitute(string text)
        {
            var problem = string.Empty;
            var result = Patterns.Reference.Replace(ReplaceSpacing(text), match =>
            {
                var name = match.Groups["name"].Value;

                if (TextOf(name, [], own, KnownText, out var missing) is { } found)
                {
                    return found;
                }

                problem = missing is null ? $"'{name}' refers to itself"
                    : missing == name ? $"the theme has no '{name}'"
                    : $"'{name}' refers to '{missing}', which the theme does not have";
                return string.Empty;
            });

            return (problem.Length == 0 ? CssMath.Fold(result) : null, problem);
        }

        // A variable can stand for several shadows.
        string FindFixedLayers(string name, string text) => string.Concat(CssValue.Split(text, ',').Select(shadow =>
        {
            var whole = Patterns.Reference.Replace(shadow, match => TextOf(match.Groups["name"].Value, [name], own, KnownText, out _) ?? string.Empty);
            return new string(HasColorPlace(shadow) ? '0' : '1', CssValue.Split(whole, ',').Count());
        }));

        void Report(string message, TextPart part) => report(message, part.Start, part.Text.Length);

        void Declare(string name, TextPart part)
        {
            var value = ReplaceSpacing(part.Text);

            if (name.StartsWith(ThemeNamespace.Animate, StringComparison.Ordinal))
            {
                animations[name] = part;
            }

            if (name.EndsWith('*'))
            {
                if (value != Initial)
                {
                    Report($"'{name}' only takes the value initial, not '{value}'.", part);
                    return;
                }

                // As in Tailwind, --spacing-* also takes --spacing away.
                var start = name == "--*" ? "--" : name[..^2];
                Remove(other => other.StartsWith(start, StringComparison.Ordinal) && !ThemeNamespace.IsForOthers(other, start + "-"));
            }
            else if (value == Initial)
            {
                Remove(other => other == name);
            }
            else if (IsOwnName(name))
            {
                own[name] = Patterns.LineBreak.Replace(value, " ");
                ownParts[name] = part;

                // CSS takes the next declaration for a part of the value.
                if (Patterns.NextDeclaration.IsMatch(value))
                {
                    Report($"'{name}' has no semicolon after its value.", part);
                }
            }
            else if (Patterns.Reference.IsMatch(value))
            {
                // Without a target, the variable is only a part of the value.
                references[name] = (TryGetReference(value, out var target) ? target : string.Empty, part);
                wrong.Remove(name);
            }
            else if (TryParseValue(name, value, out var parsed))
            {
                values[name] = parsed;
                references.Remove(name);
                wrong.Remove(name);
            }
            else
            {
                var hasNext = value.Contains("--", StringComparison.Ordinal) && value.Contains(':');
                Report(hasNext ? $"'{name}' has no semicolon after its value." : DescribeMistake(name, value), part);
                wrong[name] = value;
                references.Remove(name);
            }
        }

        void Remove(Func<string, bool> isRemoved)
        {
            values = Without(values, isRemoved);
            references = Without(references, isRemoved);
            own = Without(own, isRemoved);
            wrong = Without(wrong, isRemoved);
        }

        bool TryFollow(string name, [NotNullWhen(true)] out object? value)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal) { name };
            var (target, part) = references[name];
            value = null;

            if (target.Length == 0)
            {
                if (TextOf(name, [], own, KnownText, out var missingPart) is not { } whole)
                {
                    Report(missingPart is null ? $"'{name}' refers to itself." : $"'{name}' refers to '{missingPart}', which the theme does not have.", part);
                    return false;
                }

                if (!TryParseValue(name, whole, out value))
                {
                    Report(DescribeMistake(name, whole), part);
                    return false;
                }

                return true;
            }

            while (FindReference(target) is { } following)
            {
                if (!visited.Add(target))
                {
                    Report($"'{name}' refers to itself.", part);
                    return false;
                }

                target = following;
            }

            if (wrong.TryGetValue(target, out var wrongText))
            {
                // The mistake is already reported.
                return TryParseValue(name, wrongText, out value);
            }

            if (own.ContainsKey(target) || references.ContainsKey(target))
            {
                if (TextOf(target, [name], own, KnownText, out var missing) is not { } text)
                {
                    Report(missing is null ? $"'{name}' refers to itself." : $"'{name}' refers to '{missing}', which the theme does not have.", part);
                    return false;
                }

                if (!TryParseValue(name, text, out value))
                {
                    Report($"'{name}' refers to '{target}', and {DescribeMistake(name, text)}", part);
                    return false;
                }

                return true;
            }

            if (!values.TryGetValue(target, out value))
            {
                Report($"'{name}' refers to '{target}', which the theme does not have.", part);
                return false;
            }

            var (original, description) = (value, Describe(value));

            if (!TryParseValue(name, description.Text, out value))
            {
                // Two shadows can be of another kind.
                Report($"'{name}' refers to '{target}', " + (description.Type == CssTypes.Shadow && ThemeNamespace.Find(name)!.IsShadow ? $"and {DescribeMistake(name, description.Text)}" : $"which is {description.Description}."), part);
                return false;
            }

            // The text can be rounded.
            value = value.GetType() == original.GetType() ? original : value;
            return true;
        }

        string? FindReference(string name) =>
            references.TryGetValue(name, out var reference) ? (reference.Target.Length > 0 ? reference.Target : null)
                : own.TryGetValue(name, out var text) && TryGetReference(text, out var target) ? target
                : null;

        // The references are not in the values yet.
        string? KnownText(string name) =>
            references.TryGetValue(name, out var reference) ? ReplaceSpacing(reference.Part.Text)
                : wrong.TryGetValue(name, out var text) ? text
                : values.TryGetValue(name, out var value) ? Describe(value).Text
                : null;
    }

    /// <summary>
    /// The text of a variable, with the values in the place of the variables in it. Null when one of them does not exist,
    /// or, without a missing one, when the variable is a part of itself.
    /// </summary>
    private static string? TextOf(
        string name, HashSet<string> visited, Dictionary<string, string> own, Func<string, string?> knownText, out string? missing)
    {
        missing = null;

        if (!visited.Add(name))
        {
            return null;
        }

        if ((own.TryGetValue(name, out var text) ? text : knownText(name)) is not { } found)
        {
            missing = name;
            return null;
        }

        string? problem = null;
        var isValid = true;
        var result = Patterns.Reference.Replace(found, match =>
        {
            // Each one has its own way back: the same variable can be there twice.
            var part = isValid ? TextOf(match.Groups["name"].Value, [.. visited], own, knownText, out problem) : null;
            isValid = part is not null;
            return part ?? string.Empty;
        });

        missing = problem;
        return isValid ? result : null;
    }

    /// <summary>
    /// Whether Tailwind finds the place of the color in the text of a shadow, where a color class can put another one.
    /// </summary>
    private static bool HasColorPlace(string shadow)
    {
        var words = CssValue.Split(Patterns.Space.Replace(shadow, " "), ' ')
            .Where(static word => word.Length > 0 && !word.Equals("inset", StringComparison.OrdinalIgnoreCase)).ToArray();
        var lengths = words.Count(Patterns.StartOfLength.IsMatch);
        return Array.Exists(words, static word => Patterns.StartOfColor.IsMatch(word) || CssValue.Read(word).Type == CssTypes.Color) ||
            (lengths >= 2 && words.Length - lengths <= 1);
    }

    private static CssValue Describe(object value) => value switch
    {
        Color { A: byte.MaxValue } color => new CssValue(CssTypes.Color, FormattableString.Invariant($"#{color.R:x2}{color.G:x2}{color.B:x2}")),
        Color color => new CssValue(CssTypes.Color, FormattableString.Invariant($"#{color.R:x2}{color.G:x2}{color.B:x2}{color.A:x2}")),
        double pixels => new CssValue(CssTypes.Length, pixels.ToString("0.##########", CultureInfo.InvariantCulture) + "px"),
        _ => (CssValue)value,
    };

    private static string DescribeMistake(string name, string value)
    {
        var start = ThemeNamespace.Find(name)!;
        var isUnit = (start.Use is { } use && (use.Accepts & CssTypes.Length) != 0 && (CssValue.Read(value).Type & (CssTypes.AnyLength | CssTypes.Number)) != 0) || start.IsLength || (start.IsShadow && CssValue.ReadShadows(value) is { } shadows && CssValue.FitsShadow(start.Root!, shadows));
        return $"'{value}' is not {start.Kind} that '{name}' can have." + (isUnit ? " Use px or rem." : string.Empty);
    }

    /// <summary>
    /// Leaves variables out. A dictionary puts the next ones in the places of those it removes, so this makes a new one: the
    /// editors list new classes in the order in which the theme has their variables.
    /// </summary>
    private static Dictionary<string, T> Without<T>(Dictionary<string, T> variables, Func<string, bool> isRemoved) =>
        variables.Where(item => !isRemoved(item.Key)).ToDictionary(static item => item.Key, static item => item.Value, StringComparer.Ordinal);

    private static string? FindMistakeInName(string name)
    {
        if (!name.StartsWith("--", StringComparison.Ordinal))
        {
            return $"'{name}' does not start with '--'.";
        }

        if (name == "--*" || ThemeNamespace.IsUnsupported(name))
        {
            return name == "--*" ? null
                : Patterns.DefaultFont.IsMatch(name) ? $"'{name}' is not supported. Set the font on the window instead."
                : $"'{name}' is not supported.";
        }

        if (ThemeNamespace.Find(name) is { } known)
        {
            var rest = name[known.Prefix.Length..^known.Suffix.Length];
            var isValid = known.IsSingle || rest == "*" || IsVariableName(rest.EndsWith("-*", StringComparison.Ordinal) ? rest[..^2] : rest);
            return isValid ? null : $"'{name}' is not a valid name.";
        }

        return Patterns.OwnName.IsMatch(name) ? null : $"'{name}' is not a valid name.";
    }

    /// <summary>
    /// Whether a name without a mistake is one that Tailwind has no classes for.
    /// </summary>
    public static bool IsOwnName(string name) => ThemeNamespace.Find(name) is null;

    /// <summary>
    /// Whether two variables are for the same kind of value. The shadows only differ in what they can have.
    /// </summary>
    public static bool IsSameKind(string name, string other)
    {
        var (one, two) = (ThemeNamespace.Find(name), ThemeNamespace.Find(other));
        return one?.Kind == two?.Kind || (one is { IsShadow: true } && two is { IsShadow: true });
    }

    // Two dashes stand for a part of another variable, such as --text-sm--line-height.
    private static bool IsVariableName(string name) =>
        name.Length > 0 && !name.Contains("--", StringComparison.Ordinal) &&
        name.All(static character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    private static bool TryGetReference(string value, out string target)
    {
        var isReference = value.StartsWith("var(", StringComparison.Ordinal) && value.EndsWith(')');
        target = isReference ? value[4..^1].Trim() : string.Empty;
        return isReference && target.Length > 2 && !target.EndsWith('*') && Patterns.OwnName.IsMatch(target);
    }

    // As in Tailwind, --spacing(4) is four times the variable, which the theme can still change.
    private static string ReplaceSpacing(string value) =>
        value.Contains("--spacing(", StringComparison.Ordinal) ? CssMath.ReplaceSpacing(value, $"var({ThemeNamespace.SpacingUnit})", " ") : value;

    private static bool TryParseValue(string name, string value, [NotNullWhen(true)] out object? parsed)
    {
        parsed = null;
        var start = ThemeNamespace.Find(name)!;

        if (start.Prefix == ThemeNamespace.Color)
        {
            parsed = TailwindCssColorParser.TryParse(value, out var color) ? color
                : value.Equals("currentcolor", StringComparison.OrdinalIgnoreCase) ? CssValue.Read(value)
                : null;
            return parsed is not null;
        }

        // Tailwind calculates with these, and the result is only a length when it has a unit.
        if (value == "0" && (name == ThemeNamespace.SpacingUnit || (start.Use is { IsCalculated: true, Accepts: var types } && (types & CssTypes.Length) != 0)))
        {
            return false;
        }

        if (start.IsShadow)
        {
            var text = Patterns.Space.Replace(CssMath.Fold(value), " ");

            if (start.Prefix == ThemeNamespace.TextShadow && text.Equals("none", StringComparison.OrdinalIgnoreCase))
            {
                parsed = new CssValue(CssTypes.Other, "none");
            }
            // Only the types count, and the sizes do not change them.
            else if (CssValue.ReadShadows(CssMath.Fold(text, CssMath.UsualSizes(hasPercentages: false))) is { } shadows && CssValue.FitsShadow(start.Root!, shadows) &&
                shadows.All(static shadow => Array.TrueForAll(shadow.Lengths, Patterns.KnownSize.IsMatch)))
            {
                parsed = new CssValue(CssTypes.Shadow, text);
            }

            return parsed is not null;
        }

        // Any word can be the name of @keyframes.
        if (start.Prefix == ThemeNamespace.Animate)
        {
            value = CssMath.Fold(value);
            parsed = CssAnimation.Parse(value) is null ? null : new CssValue(CssTypes.Animation, Patterns.Space.Replace(value, " "));
            return parsed is not null;
        }

        var css = CssValue.Read(start.Root is null ? CssMath.Fold(value, CssMath.UsualFontSize) : value);
        css = start.Use?.Settle(css) ?? css;

        if (start.IsLength && !(css.IsComputed && css.Text == "0") && TryParseLength(css.Text, start.Root is null, out var pixels))
        {
            parsed = pixels;
        }
        else if (start.Use is { } use && use.Takes(css) && !CssMath.IsOpen(css.Text, use.HasPercentages) &&
            ((css.Type & CssTypes.AnyLength) == 0 || Patterns.KnownUnit.IsMatch(css.Text) || CssMath.IsWhole(css.Text)) &&
            !(start.IsOneValue && css.Text.Contains(' ') && !CssMath.IsWhole(css.Text)))
        {
            // The library has other fonts for the default ones, so it has to know them.
            parsed = start is { Prefix: ThemeNamespace.Font, Suffix.Length: 0 } && FindDefaultFonts(css.Text) is { } fonts ? Defaults[ThemeNamespace.Font + fonts] : css;
        }

        return parsed is not null;
    }

    /// <summary>
    /// Parses a length that is the same everywhere. The em of a breakpoint is the font size that the user chose, like rem.
    /// </summary>
    private static bool TryParseLength(string value, bool isBreakpoint, out double pixels)
    {
        var (number, factor) = value.EndsWith("rem", StringComparison.OrdinalIgnoreCase) ? (value[..^3], 16.0)
            : isBreakpoint && value.EndsWith("em", StringComparison.OrdinalIgnoreCase) ? (value[..^2], 16.0)
            : value.EndsWith("px", StringComparison.OrdinalIgnoreCase) ? (value[..^2], 1.0)
            : (value == "0" ? value : string.Empty, 1.0);
        var isNumber = double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out pixels) &&
            number[^1] != '.';
        pixels *= factor;
        return isNumber && double.IsFinite(pixels);
    }

    private static bool IsKeyframes(string text) =>
        text.StartsWith(CssKeyframes.Start, StringComparison.OrdinalIgnoreCase) && (text.Length == CssKeyframes.Start.Length || !char.IsAsciiLetterOrDigit(text[CssKeyframes.Start.Length]));

    /// <summary>
    /// Splits the text at each semicolon and after each @keyframes, without the comments.
    /// </summary>
    private static IEnumerable<TextPart> SplitDeclarations(string css, ThemeProblemHandler report)
    {
        const string commentStart = "/*";
        const string commentEnd = "*/";

        while (css.IndexOf(commentStart, StringComparison.Ordinal) is >= 0 and var start)
        {
            var end = css.IndexOf(commentEnd, start + commentStart.Length, StringComparison.Ordinal);

            if (end < 0)
            {
                report("A comment has no end.", start, commentStart.Length);
            }

            // Spaces keep everything after the comment in its place.
            var after = end < 0 ? css.Length : end + commentEnd.Length;
            css = css[..start] + new string(' ', after - start) + css[after..];
        }

        // A semicolon in a string or an address does not end the value.
        var plain = Patterns.Literal.Replace(css, static match => new string(' ', match.Length));

        for (var position = 0; position < css.Length;)
        {
            var start = position + plain[position..].TakeWhile(char.IsWhiteSpace).Count();
            int end;

            if (IsKeyframes(plain[start..]))
            {
                end = FindEndOfBlock(plain, start);
                position = end;
            }
            else
            {
                end = plain.IndexOf(';', position);
                var next = plain.IndexOf(CssKeyframes.Start, position, StringComparison.OrdinalIgnoreCase);
                var isWithoutSemicolon = next >= 0 && (end < 0 || next < end);
                end = isWithoutSemicolon ? next : end < 0 ? css.Length : end;
                position = isWithoutSemicolon ? end : end + 1;
            }

            var part = new TextPart(css, 0).Slice(start < end ? start : end, end);

            if (part.Text.Length > 0)
            {
                yield return part;
            }
        }

        // Without a brace, only up to the next semicolon.
        static int FindEndOfBlock(string text, int start)
        {
            var open = text.IndexOf('{', start);
            var semicolon = text.IndexOf(';', start);

            if (open < 0 || (semicolon >= 0 && semicolon < open))
            {
                return semicolon < 0 ? text.Length : semicolon;
            }

            var depth = 0;

            for (var index = open; index < text.Length; index++)
            {
                depth += text[index] == '{' ? 1 : text[index] == '}' ? -1 : 0;

                if (depth == 0)
                {
                    return index + 1;
                }
            }

            return text.Length;
        }
    }

    /// <summary>
    /// A part of the text of the theme, and where it starts.
    /// </summary>
    private readonly record struct TextPart(string Text, int Start)
    {
        /// <summary>
        /// The part between two positions, without the white space around it.
        /// </summary>
        public TextPart Slice(int start, int end)
        {
            var text = Text[start..end];
            return new TextPart(text.Trim(), Start + start + text.Length - text.TrimStart().Length);
        }
    }

    private static Dictionary<string, object> CreateDefaults()
    {
        var values = new Dictionary<string, object>(StringComparer.Ordinal) { [ThemeNamespace.SpacingUnit] = SpacingScale.BaseUnit };

        foreach (var (name, rem) in new[] { ("sm", 40), ("md", 48), ("lg", 64), ("xl", 80), ("2xl", 96) })
        {
            values[ThemeNamespace.Breakpoint + name] = rem * 16.0;
        }

        foreach (var (name, rem) in new[]
        {
            ("3xs", 16), ("2xs", 18), ("xs", 20), ("sm", 24), ("md", 28), ("lg", 32), ("xl", 36), ("2xl", 42), ("3xl", 48),
            ("4xl", 56), ("5xl", 64), ("6xl", 72), ("7xl", 80),
        })
        {
            values[ThemeNamespace.Container + name] = rem * 16.0;
        }

        foreach (var (name, color) in TailwindColorPalette.Defaults)
        {
            values[ThemeNamespace.Color + name] = color;
        }

        AddLengths("--text-", 16, ("xs", 0.75), ("sm", 0.875), ("base", 1), ("lg", 1.125), ("xl", 1.25), ("2xl", 1.5), ("3xl", 1.875),
            ("4xl", 2.25), ("5xl", 3), ("6xl", 3.75), ("7xl", 4.5), ("8xl", 6), ("9xl", 8));
        AddLengths("--radius-", 16, ("xs", 0.125), ("sm", 0.25), ("md", 0.375), ("lg", 0.5), ("xl", 0.75), ("2xl", 1), ("3xl", 1.5), ("4xl", 2));
        AddLengths("--blur-", 1, ("xs", 4), ("sm", 8), ("md", 12), ("lg", 16), ("xl", 24), ("2xl", 40), ("3xl", 64));
        AddLengths("--perspective-", 1, ("dramatic", 100), ("near", 300), ("normal", 500), ("midrange", 800), ("distant", 1200));

        // Tailwind has a calculation for most of the line heights: calc(1 / 0.75).
        Add(CssTypes.Fraction, "--text-", ("xs--line-height", "1.3333333333"), ("sm--line-height", "1.4285714286"), ("base--line-height", "1.5"),
            ("lg--line-height", "1.5555555556"), ("xl--line-height", "1.4"), ("2xl--line-height", "1.3333333333"), ("3xl--line-height", "1.2"),
            ("4xl--line-height", "1.1111111111"));
        Add(CssTypes.Integer, "--text-", ("5xl--line-height", "1"), ("6xl--line-height", "1"), ("7xl--line-height", "1"),
            ("8xl--line-height", "1"), ("9xl--line-height", "1"));
        Add(CssTypes.Integer, "--font-weight-", ("thin", "100"), ("extralight", "200"), ("light", "300"), ("normal", "400"), ("medium", "500"),
            ("semibold", "600"), ("bold", "700"), ("extrabold", "800"), ("black", "900"));
        Add(CssTypes.NegativeLength, "--tracking-", ("tighter", "-0.05em"), ("tight", "-0.025em"));
        Add(CssTypes.Length, "--tracking-", ("normal", "0em"), ("wide", "0.025em"), ("wider", "0.05em"), ("widest", "0.1em"));
        Add(CssTypes.Fraction, "--leading-", ("tight", "1.25"), ("snug", "1.375"), ("normal", "1.5"), ("relaxed", "1.625"));
        Add(CssTypes.Integer, "--leading-", ("loose", "2"));

        const string sans = "-apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', 'Noto Sans', Arial, sans-serif, 'Apple Color Emoji', 'Segoe UI Emoji', 'Segoe UI Symbol', 'Noto Color Emoji'";
        const string mono = "ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, 'Liberation Mono', 'Courier New', monospace";
        Add(CssTypes.Fonts, "--font-", ("sans", sans), ("serif", "ui-serif, Georgia, Cambria, 'Times New Roman', Times, serif"), ("mono", mono));
        Add(CssTypes.Fonts, "--default-", ("font-family", sans), ("mono-font-family", mono));

        Add(CssTypes.Shadow, "--shadow-", ("2xs", "0 1px rgb(0 0 0 / 0.05)"), ("xs", "0 1px 2px 0 rgb(0 0 0 / 0.05)"),
            ("sm", "0 1px 3px 0 rgb(0 0 0 / 0.1), 0 1px 2px -1px rgb(0 0 0 / 0.1)"),
            ("md", "0 4px 6px -1px rgb(0 0 0 / 0.1), 0 2px 4px -2px rgb(0 0 0 / 0.1)"),
            ("lg", "0 10px 15px -3px rgb(0 0 0 / 0.1), 0 4px 6px -4px rgb(0 0 0 / 0.1)"),
            ("xl", "0 20px 25px -5px rgb(0 0 0 / 0.1), 0 8px 10px -6px rgb(0 0 0 / 0.1)"),
            ("2xl", "0 25px 50px -12px rgb(0 0 0 / 0.25)"));
        Add(CssTypes.Shadow, "--inset-shadow-", ("2xs", "inset 0 1px rgb(0 0 0 / 0.05)"), ("xs", "inset 0 1px 1px rgb(0 0 0 / 0.05)"),
            ("sm", "inset 0 2px 4px rgb(0 0 0 / 0.05)"));
        Add(CssTypes.Shadow, "--drop-shadow-", ("xs", "0 1px 1px rgb(0 0 0 / 0.05)"), ("sm", "0 1px 2px rgb(0 0 0 / 0.15)"),
            ("md", "0 3px 3px rgb(0 0 0 / 0.12)"), ("lg", "0 4px 4px rgb(0 0 0 / 0.15)"), ("xl", "0 9px 7px rgb(0 0 0 / 0.1)"),
            ("2xl", "0 25px 25px rgb(0 0 0 / 0.15)"));
        Add(CssTypes.Shadow, "--text-shadow-", ("2xs", "0px 1px 0px rgb(0 0 0 / 0.15)"), ("xs", "0px 1px 1px rgb(0 0 0 / 0.2)"),
            ("sm", "0px 1px 0px rgb(0 0 0 / 0.075), 0px 1px 1px rgb(0 0 0 / 0.075), 0px 2px 2px rgb(0 0 0 / 0.075)"),
            ("md", "0px 1px 1px rgb(0 0 0 / 0.1), 0px 1px 2px rgb(0 0 0 / 0.1), 0px 2px 4px rgb(0 0 0 / 0.1)"),
            ("lg", "0px 1px 2px rgb(0 0 0 / 0.1), 0px 3px 2px rgb(0 0 0 / 0.1), 0px 4px 8px rgb(0 0 0 / 0.1)"));

        Add(CssTypes.Easing, "--", ("ease-in", "cubic-bezier(0.4, 0, 1, 1)"), ("ease-out", "cubic-bezier(0, 0, 0.2, 1)"),
            ("ease-in-out", "cubic-bezier(0.4, 0, 0.2, 1)"), ("default-transition-timing-function", "cubic-bezier(0.4, 0, 0.2, 1)"));
        Add(CssTypes.Time, "--", ("default-transition-duration", "150ms"));
        Add(CssTypes.Ratio, "--", ("aspect-video", "16 / 9"));
        Add(CssTypes.Animation, "--animate-", ("spin", "spin 1s linear infinite"), ("ping", "ping 1s cubic-bezier(0, 0, 0.2, 1) infinite"),
            ("pulse", "pulse 2s cubic-bezier(0.4, 0, 0.6, 1) infinite"), ("bounce", "bounce 1s infinite"));

        return values;

        void AddLengths(string prefix, double unit, params (string Name, double Size)[] sizes)
        {
            foreach (var (name, size) in sizes)
            {
                values[prefix + name] = size * unit;
            }
        }

        void Add(CssTypes type, string prefix, params (string Name, string Text)[] texts)
        {
            foreach (var (name, text) in texts)
            {
                values[prefix + name] = new CssValue(type, text);
            }
        }
    }

    /// <summary>
    /// Only made when a theme has variables of its own.
    /// </summary>
    private static class Patterns
    {
        private const string Name = @"--[A-Za-z0-9_\u0080-\uffff-]+";

        public static readonly Regex Reference = new($@"var\(\s*(?<name>{Name})\s*\)", RegexOptions.CultureInvariant);

        /// <summary>
        /// A name, or the start of several ones for --my-*.
        /// </summary>
        public static readonly Regex OwnName = new($@"\A{Name}(?:(?<=-)\*)?\z", RegexOptions.CultureInvariant);

        public static readonly Regex DefaultFont = new(@"\A--default-(?:mono-)?font-", RegexOptions.CultureInvariant);

        public static readonly Regex LineBreak = new(@"\s*[\r\n]\s*", RegexOptions.CultureInvariant);

        public static readonly Regex Space = new(@"\s+", RegexOptions.CultureInvariant);

        /// <summary>
        /// What Tailwind takes for a length in a shadow, and for a color.
        /// </summary>
        public static readonly Regex StartOfLength = new(@"\A(?:-?\.?\d|(?:calc|clamp|max|min|--spacing)\()", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        public static readonly Regex StartOfColor = new(
            @"\A(?:#|(?:color|color-mix|contrast-color|device-cmyk|hsla?|hwb|lab|lch|light-dark|oklab|oklch|rgba?|--alpha)\()", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static readonly Regex NextDeclaration = new(Name + @"\s*:", RegexOptions.CultureInvariant);

        /// <summary>
        /// The end of a length that the classes take in brackets.
        /// </summary>
        public static readonly Regex KnownUnit = new(@"\d(?:px|r?em|ex|ch|ic|cap|lh|[sld]?v(?:w|h|i|b|min|max)|cq(?:w|h|i|b|min|max))\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary>
        /// A length of a shadow that the classes take in brackets.
        /// </summary>
        public static readonly Regex KnownSize = new(@"\A-?(?:\d+(?:\.\d+)?|\.\d+)(?:(?<=\A-?[0.]+)|px|r?em|ex|ch|ic|cap|lh|[sld]?v(?:w|h|i|b|min|max)|cq(?:w|h|i|b|min|max))\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary>
        /// A string or an address, in which a semicolon is only text.
        /// </summary>
        public static readonly Regex Literal = new(@"""[^""]*""|'[^']*'|url\([^)]*\)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    }
}
