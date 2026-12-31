using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Media;
using TwClass.Colors;
using TwClass.Spacing;
using TwClass.Theme;

namespace TwClass.ClassList;

/// <summary>
/// Sets every candidate on real controls and keeps the ones TwClass accepts. Must run on the UI thread.
/// </summary>
internal sealed class ClassListBuilder(Candidates candidates)
{
    /// <summary>
    /// A class every control accepts, to find the variants that work with every class.
    /// </summary>
    private const string PlainClass = "opacity-50";

    /// <summary>
    /// The color used to tell which prefixes (bg-, text-, border-x-) take a color.
    /// </summary>
    private const string SampleColor = "red-500";

    /// <summary>
    /// The size an element gets to see which values follow from it. Square, so the angle of a gradient does not change.
    /// </summary>
    private static readonly Rect SampleBounds = new(0, 0, 100, 100);

    /// <summary>
    /// The width and height of the parent used to describe sizes that follow the layout. Every fraction of it is smaller
    /// than <see cref="SampleWindow"/>, so a size shows what it is a part of.
    /// </summary>
    private const double SampleParent = 1000;

    /// <summary>
    /// The window around that parent. Its width and height differ to tell w-screen from w-dvh.
    /// </summary>
    private static readonly Size SampleWindow = new(5000, 3000);

    private static readonly StyledProperty<double>[] SizeProperties =
    [
        Layoutable.HeightProperty, Layoutable.MaxHeightProperty, Layoutable.MaxWidthProperty,
        Layoutable.MinHeightProperty, Layoutable.MinWidthProperty, Layoutable.WidthProperty,
    ];

    private static readonly AttachedProperty<double>[] OffsetProperties =
        [Canvas.BottomProperty, Canvas.LeftProperty, Canvas.RightProperty, Canvas.TopProperty];

    private static readonly JsonSerializerOptions JsonOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// One of each element that has properties of its own for some class. The order decides which control describes a
    /// class that several accept.
    /// </summary>
    private static readonly Func<AvaloniaObject>[] Targets =
    [
        static () => new Border(), static () => new TextBlock(), static () => new TextBox(), static () => new Button(),
        static () => new StackPanel(), static () => new FlexPanel(), static () => new WrapPanel(), static () => new Grid(),
        static () => new Canvas(), static () => new ScrollViewer(), static () => new Image(), static () => new Rectangle(),
        static () => new ThemeVariantScope(), static () => new Run(), static () => new LayoutTransformControl(),
    ];

    /// <summary>
    /// Classes that make another class visible: ring-red-500 changes nothing until there is a ring. Tried in order, so
    /// a class that works alone is described alone. The gradients are ones that need no extra stops between their colors.
    /// </summary>
    private static readonly string[] Companions =
    [
        "", "ring-2", "underline", "shadow-lg", "inset-shadow-sm", "inset-ring-2", "text-shadow-lg", "drop-shadow-lg",
        "transition", "flex-row", "from-black", "bg-linear-to-r/srgb from-black", "bg-linear-to-r/srgb from-black via-white to-black",
        // from-black wins over from-amber-500, which is earlier by name.
        "bg-linear-to-r/srgb from-[#000]",
    ];

    private readonly TwWarningSink _warnings = new();
    private readonly List<string> _problems = [];

    /// <summary>
    /// The prefixes that take a color, such as bg-. Known after the first list.
    /// </summary>
    private string[] _colorPrefixes = [];

    /// <summary>
    /// What went wrong on the way.
    /// </summary>
    public IReadOnlyList<string> Warnings => _problems;

    public ClassListResult Build()
    {
        Logger.Sink = _warnings;

        var details = DescribeAll(candidates.Classes);
        _colorPrefixes = details.Keys
            .Where(static name => name.EndsWith("-" + SampleColor, StringComparison.Ordinal))
            .Select(static name => name[..^SampleColor.Length])
            .ToArray();

        var classes = ToLines(details);
        var variants = DescribeVariants(candidates.Variants);

        // One entry per line, so a change to one class is one changed line.
        var json = new StringBuilder()
            .Append("{\n\"tailwind\": ").Append(Quote(candidates.Tailwind))
            .Append(",\n\"colors\": [\n").AppendJoin(",\n", DescribeColorNames())
            .Append("\n],\n\"theme\": [\n").AppendJoin(",\n", candidates.Theme.Select(DescribeThemeVariable))
            .Append("\n],\n\"variables\": ").Append(VariableFiles.DescribeUses())
            .Append(",\n\"variants\": [\n").AppendJoin(",\n", variants.Values)
            .Append("\n],\n\"classes\": [\n").AppendJoin(",\n", classes.Values)
            .Append("\n]\n}\n")
            .ToString();

        return new ClassListResult(json, classes, variants);
    }

    /// <summary>
    /// The line of each class that works, by name.
    /// </summary>
    public Dictionary<string, string> DescribeClasses(IEnumerable<string> names) => ToLines(DescribeAll(names));

    /// <summary>
    /// The line of each variant that works, by name.
    /// </summary>
    public Dictionary<string, string> DescribeVariants(IEnumerable<string> names)
    {
        var lines = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var name in names)
        {
            if (DescribeVariant(name) is { } line)
            {
                lines[name] = line;
            }
        }

        return lines;
    }

    /// <summary>
    /// The names that at least one control takes without a warning, whether or not they change something there.
    /// </summary>
    public static string[] FindAccepted(IEnumerable<string> names)
    {
        var warnings = new TwWarningSink();
        Logger.Sink = warnings;

        return names.Where(name => Targets.Any(create =>
        {
            warnings.Clear();
            Tw.SetClass(create(), name);
            return !warnings.HasWarning;
        })).ToArray();
    }

    public static string Quote(string text) => JsonSerializer.Serialize(text, JsonOptions);

    private Dictionary<string, string> DescribeAll(IEnumerable<string> names)
    {
        var details = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var name in names)
        {
            if (Describe(name) is { } detail)
            {
                details[name] = detail;
            }
        }

        return details;
    }

    private Dictionary<string, string> ToLines(Dictionary<string, string> details)
    {
        // Every color class of a color shows the same one.
        var colors = new Dictionary<string, string?>(StringComparer.Ordinal);
        return details.ToDictionary(
            static entry => entry.Key, entry => ToLine(entry.Key, entry.Value, FindColor(entry.Key, colors)), StringComparer.Ordinal);
    }

    /// <summary>
    /// The names that a color of a theme can have, for the swatches.
    /// </summary>
    private static IEnumerable<string> DescribeColorNames() =>
        typeof(Avalonia.Media.Colors).GetProperties()
            .Select(static color => color.Name.ToLowerInvariant())
            .Append("rebeccapurple")
            .Order(StringComparer.Ordinal)
            .Select(static name => TailwindCssColorParser.TryParse(name, out var color)
                ? $"[{Quote(name)}, {Quote(ValueText.ToHex(color))}]"
                : throw new InvalidOperationException($"{name} is not a color."));

    /// <summary>
    /// A line with the name, the value as Tailwind writes it, and the same in pixels or as #rrggbb.
    /// </summary>
    private static string DescribeThemeVariable(string[] variable)
    {
        var (name, text) = (variable[0], variable[1]);
        return ThemeCases.Flatten(ThemeVariables.Current).TryGetValue(name, out var value)
            ? $"[{Quote(name)}, {Quote(text)}, {Quote(value)}]"
            : throw new InvalidOperationException($"The library has no {name}.");
    }

    /// <summary>
    /// The properties a class sets, or null when no control accepts it.
    /// </summary>
    private string? Describe(string name)
    {
        var accepting = Targets.Select(static create => create()).Where(control => Accepts(control, name)).Select(static control => control.GetType()).ToArray();

        if (accepting.Length == 0)
        {
            return null;
        }

        if ((ThemeClass.Find(name, ThemeVariables.Current)?.Describe(ThemeVariables.Current) ?? DescribeByHand(name) ?? DescribeRelativeSize(name) ?? DescribeRelativeTranslation(name)) is { } relativeValue)
        {
            return relativeValue;
        }

        foreach (var companion in Companions)
        {
            foreach (var controlType in accepting)
            {
                if (DescribeWith(controlType, companion, name) is { Length: > 0 } detail)
                {
                    detail = WithRingColor(name, detail);

                    // Some classes are accepted everywhere but only do something on one control, such as grid-cols-3.
                    return accepting.Length > 1 && controlType == accepting[0] ? detail : $"{controlType.Name}: {detail}";
                }
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// Writes the color that a theme gives every ring as #rrggbb. Avalonia knows names for some.
    /// </summary>
    private static string WithRingColor(string name, string detail) =>
        Regex.IsMatch(name, @"\Aring(?:-\d+)?\z") && ThemeVariables.Current.IsChanged(ThemeNamespace.DefaultRingColor) &&
        ThemeVariables.Current.TryGetValue(ThemeNamespace.DefaultRingColor, out var value, out _) && TailwindCssColorParser.TryParse(value.Text, out var color)
            ? Regex.Replace(detail, @"(?<=\ABoxShadow=0 0 0 [\d.]+ ).+", ValueText.ToHex(color))
            : detail;

    /// <summary>
    /// Describes a class whose value on a sample would be misleading, because it follows from the font, the breakpoints,
    /// the tracks of the Grid, the colors around the element or the other classes. Null for every other class.
    /// </summary>
    private static string? DescribeByHand(string name)
    {
        var (utility, value) = name.LastIndexOf('-') is > 0 and var dash ? (name[..dash], name[(dash + 1)..]) : (name, string.Empty);

        if (BorderSideOf(name) is var (side, color))
        {
            return color switch
            {
                "current" => $"BorderBrush=text color on the {side}",
                "inherit" => $"BorderBrush=same color as parent on the {side}",
                _ => $"BorderBrush={(FindThemeColor(name) is { } variable ? GetBackground($"bg-({variable})") : GetColor(color))} on the {side}",
            };
        }

        if (utility.TrimStart('-') is ['s', 'c', 'r', 'o', 'l', 'l', '-', var kind and ('m' or 'p'), ..])
        {
            var border = new Border();
            Tw.SetClass(border, WithoutOwnVariable(name.Replace("scroll-", string.Empty)));
            var space = kind == 'm' ? border.Margin : border.Padding;
            return $"space when scrolling into view={ValueText.Format(space)}";
        }

        if (utility.TrimStart('-') == "indent")
        {
            var border = new Border();
            Tw.SetClass(border, WithoutOwnVariable(name.Replace("indent-", "ml-")));
            return $"indent of the first line={ValueText.Format(border.Margin.Left)}";
        }

        if (name.StartsWith("bg-blend-", StringComparison.Ordinal))
        {
            return $"Background=images and color mixed with {name["bg-blend-".Length..]}";
        }

        if (name is "cursor-grab" or "cursor-grabbing" or "cursor-zoom-in" or "cursor-zoom-out" or "cursor-context-menu" or "cursor-cell" or "cursor-vertical-text")
        {
            return "Cursor=drawn by TwClass";
        }

        return (utility, value) switch
        {
            ("bg-clip", "content") => "Background=only behind the content, not under the border and padding",
            ("animate", "none") => "animation=none",
            ("animate", _) when ThemeVariables.Current.TryGetValue(ThemeNamespace.Animate + value, out var animation, out _) => $"animation={animation.Text}",
            ("mask-clip", _) => $"OpacityMask=nothing visible outside the {value} box",
            ("mask-origin", _) => $"OpacityMask=placed in the {value} box",
            ("decoration", "wavy") => "TextBlock: TextDecorations=wavy line",
            ("items", _) => $"FlexPanel: AlignItems={value}; other panels: alignment of the children across the panel={value}",
            ("justify-items", "normal") => "takes back an earlier justify-items class",
            ("justify-items", _) => $"Grid: HorizontalAlignment of the children={value}",
            ("place-items", _) => $"Grid: both alignments of the children={value}; other panels: as items-{value}",
            ("border", "dashed" or "dotted" or "double") => $"BorderBrush={value} line",
            ("border", "solid") => "takes back the line style of an earlier class",
            ("divide", "dashed" or "dotted" or "double") => $"BorderBrush={value} line on every child but the last",
            ("divide", "solid") => "takes back the line style of an earlier class",
            ("divide", "none") => "no line on any child",
            ("aspect", "auto") => "takes back the ratio of an earlier class",
            ("aspect", "square") => "Height=100% of width",
            ("aspect", "video") => "Height=56.25% of width",
            ("uppercase", _) => "all letters shown in upper case",
            ("lowercase", _) => "all letters shown in lower case",
            ("capitalize", _) => "first letter of every word shown in upper case",
            ("normal", "case") => "shown as it was written",
            ("accent", "auto") => "accent color of the theme",
            ("absolute", _) => "placed by top, right, bottom and left in a Panel or Grid",
            ("sticky", _) => "stays in sight in a ScrollViewer, at the distance of top, right, bottom and left",
            ("static", _) => "takes back absolute, sticky and the offsets of an earlier class",
            ("backface", "hidden") => "not shown when a 3D rotation turns its back to the viewer",
            ("backface", "visible") => "takes back backface-hidden",
            ("tab", _) => $"a tab is as wide as {value} spaces",
            ("break", "all") => "a line can end after every letter",
            ("break", "keep") => "no line ends between Chinese, Japanese or Korean letters",
            ("container", _) => "Width=100% of parent; MaxWidth=largest breakpoint that fits in the window",
            ("self", "auto") => "takes back the VerticalAlignment of an earlier class",
            ("justify-self", "auto") => "takes back the HorizontalAlignment of an earlier class",
            ("place-self", "auto") => "takes back the HorizontalAlignment and VerticalAlignment of an earlier class",
            ("h" or "block", "lh") => "Height=line height",
            ("min-h" or "min-block", "lh") => "MinHeight=line height",
            ("max-h" or "max-block", "lh") => "MaxHeight=line height",
            ("-col-start", _) => $"Grid.Column=line {value} from the end",
            ("-row-start", _) => $"Grid.Row=line {value} from the end",
            ("-col-end", _) => $"Grid.Column and Grid.ColumnSpan: up to line {value} from the end",
            ("-row-end", _) => $"Grid.Row and Grid.RowSpan: up to line {value} from the end",
            ("col-span", "full") => "Grid.ColumnSpan=all columns",
            ("row-span", "full") => "Grid.RowSpan=all rows",
            ("col" or "row", "auto") => "next free cell of the Grid",
            ("col-start", "auto") => "next free column, takes back an earlier col-start class",
            ("row-start", "auto") => "next free row, takes back an earlier row-start class",
            ("auto-cols", _) => $"Grid: size of the columns added for its children={TrackOf(value)}",
            ("auto-rows", _) => $"Grid: size of the rows added for its children={TrackOf(value)}",
            ("grid-flow", "row") => "Grid: places the children row by row",
            ("grid-flow", "col") => "Grid: places the children column by column",
            ("grid-flow", "dense") or ("grid-flow-row", "dense") => "Grid: places the children row by row and fills gaps",
            ("grid-flow-col", "dense") => "Grid: places the children column by column and fills gaps",
            ("duration", "initial") => "takes back the duration of an earlier class",
            ("ease", "initial") => "takes back the easing of an earlier class",
            ("scale", "none") => "takes back the scale of an earlier class",
            ("translate", "none") => "takes back the translation of an earlier class",
            ("transform", "none") => "takes back the skew-*, rotate-x/y/z-* or transform-[...] of an earlier class",
            ("scheme-light", "dark") => "ThemeVariantScope: RequestedThemeVariant=theme of the application",
            ("snap", "mandatory") => "always snaps, as snap-x, snap-y and snap-both do without snap-proximity",
            ("snap", "proximity") => "only snaps to a stop that is close",
            ("snap-align", "none") => "scrolling does not stop at this child",
            ("grayscale" or "invert" or "sepia", "") => $"Image: {name} of the picture=100%",
            ("brightness" or "contrast" or "grayscale" or "invert" or "saturate" or "sepia", _) => $"Image: {utility} of the picture={value}%",
            ("hue-rotate", _) => $"Image: colors turned by {value} degrees",
            ("-hue-rotate", _) => $"Image: colors turned by -{value} degrees",
            ("mask", "add" or "intersect" or "subtract" or "exclude") => $"OpacityMask=masks combined with {value}",
            ("zoom", _) => $"LayoutTransformControl: content and its space at {(value == "0" ? "100" : value)}%",
            ("bg", "none") => "takes back the gradient or image of an earlier class",
            ("bg-origin", _) => $"places the gradient or image in the {value} box",
            ("bg-repeat", "x" or "y") => $"repeats the image along the {value} axis",
            ("bg-repeat", "round") => "stretches the image to repeat it a whole number of times",
            ("bg-repeat", "space") => "repeats the image with space in between",
            ("text", "current" or "inherit") => "Foreground=text color of parent",
            (_, "current") when ColorTargetOf(utility) is { } target => $"{target}=text color",
            (_, "inherit") when ColorTargetOf(utility) is { } target => $"{target}=same color as parent",
            _ => null,
        };

        static string TrackOf(string value) => value == "fr" ? "*" : "Auto";
    }

    /// <summary>
    /// The sides and the color of a class such as border-t-red-500, or null for every other class, such as border-t-2.
    /// </summary>
    private static (string Side, string Color)? BorderSideOf(string name)
    {
        if (name.Split('-', 3) is not ["border", var edge, [>= 'a' and <= 'z', ..] color])
        {
            return null;
        }

        var side = edge switch
        {
            "t" or "bs" => "top side",
            "b" or "be" => "bottom side",
            "l" => "left side",
            "r" => "right side",
            "s" => "inline start side",
            "e" => "inline end side",
            "x" => "left and right side",
            "y" => "top and bottom side",
            _ => null,
        };

        return side is null ? null : (side, color);
    }

    private static string? ColorTargetOf(string utility) => utility switch
    {
        "accent" => "accent color",
        "bg" => "Background",
        "border" or "divide" => "BorderBrush",
        "caret" => "CaretBrush",
        "decoration" => "TextDecorations color",
        "fill" => "Fill",
        "outline" => "outline color",
        "ring" or "inset-ring" or "shadow" or "inset-shadow" => "BoxShadow color",
        "scrollbar-thumb" => "scroll bar thumb color",
        "scrollbar-track" => "scroll bar track color",
        "stroke" => "Stroke",
        "text-shadow" or "drop-shadow" => "Effect color",
        "from" or "via" or "to" => "gradient color",
        _ => null,
    };

    /// <summary>
    /// Describes w-1/2, h-screen or left-1/2, whose value is only known in a window. Null for every other class.
    /// </summary>
    private static string? DescribeRelativeSize(string name)
    {
        var sample = new Border { UseLayoutRounding = false };
        Tw.SetClass(sample, name);

        // Outside a window these sizes and offsets count as not set.
        var open = SizeProperties.Concat<StyledProperty<double>>(OffsetProperties).Where(property => sample.IsSet(property) && IsOpen(sample.GetValue(property))).ToArray();

        if (open.Length == 0)
        {
            return null;
        }

        Control parent = Array.Exists(open, OffsetProperties.Contains)
            ? new Canvas { Children = { sample } }
            : new Border { Child = sample };
        var window = ShowSample(parent);
        var changes = open
            .Select(property => (Name: GetName(sample, property), Value: sample.GetValue(property)))
            .Where(static size => !IsOpen(size.Value))
            .Select(static size => $"{size.Name}={FormatRelativeSize(size.Value)}")
            .ToArray();
        window.Close();

        return changes.Length == 0 ? null : string.Join("; ", changes);
    }

    /// <summary>
    /// Describes translate-x-1/2, which is a part of the element itself. Null for every other class.
    /// </summary>
    private static string? DescribeRelativeTranslation(string name)
    {
        var sample = new Border { UseLayoutRounding = false };
        Tw.SetClass(sample, name);

        // An element that has no size yet does not move.
        if (sample.RenderTransform?.Value.IsIdentity != true)
        {
            return null;
        }

        // It fills the parent, so both have the same size.
        var window = ShowSample(new Border { Child = sample });
        var matrix = sample.RenderTransform.Value;
        window.Close();

        return matrix.IsIdentity ? null : $"RenderTransform=translate({FormatPart(matrix.M31)}, {FormatPart(matrix.M32)}) of its size";
    }

    private static Window ShowSample(Control parent)
    {
        parent.Width = SampleParent;
        parent.Height = SampleParent;
        var window = new Window { Width = SampleWindow.Width, Height = SampleWindow.Height, Content = parent };
        window.Show();
        window.UpdateLayout();
        return window;
    }

    private static bool IsOpen(double size) => size == 0 || !double.IsFinite(size);

    private static string FormatRelativeSize(double size) =>
        size == SampleWindow.Width ? "window width"
        : size == SampleWindow.Height ? "window height"
        : $"{FormatPart(size)} of parent";

    private static string FormatPart(double size) =>
        size == 0 ? "0" : $"{ValueText.Format(Math.Round(size / SampleParent * 100, 2))}%";

    /// <summary>
    /// What a class changes on a control that already has the companion class, which may be empty.
    /// </summary>
    private string DescribeWith(Type controlType, string companion, string name)
    {
        var before = CreateSample(controlType);
        var after = CreateSample(controlType);

        if ((companion.Length > 0 && !Accepts(before, companion)) || !Accepts(after, $"{companion} {name}"))
        {
            return string.Empty;
        }

        var unchanged = ReadStableValues(before);
        var changes = ReadStableValues(after).Where(value => !unchanged.Contains(value)).Order(StringComparer.Ordinal).ToArray();

        return changes.Length == 0
            ? string.Empty
            : string.Join("; ", changes) + (companion.Length == 0 ? string.Empty : $" (with {companion})");
    }

    private static AvaloniaObject CreateSample(Type type)
    {
        var element = (AvaloniaObject)Activator.CreateInstance(type)!;

        // Without a picture an Image has no size.
        if (element is Image image)
        {
            image.Source = new DrawingImage(new GeometryDrawing { Brush = Brushes.Black, Geometry = new RectangleGeometry(SampleBounds) });
        }

        return element;
    }

    /// <summary>
    /// The values that do not depend on the size of the element. Mask-b-from-4 has a stop at 16 pixels, which is another
    /// fraction for every height.
    /// </summary>
    private static HashSet<string> ReadStableValues(AvaloniaObject control)
    {
        var values = ReadValues(control);

        if (control is Layoutable layoutable)
        {
            layoutable.Measure(SampleBounds.Size);
            layoutable.Arrange(SampleBounds);
            values.IntersectWith(ReadValues(control));
        }

        return values;
    }

    private static HashSet<string> ReadValues(AvaloniaObject control)
    {
        var registry = AvaloniaPropertyRegistry.Instance;
        var values = registry.GetRegistered(control)
            .Concat(registry.GetRegisteredAttached(control.GetType()))
            .Where(property => property.OwnerType.Namespace?.StartsWith("TwClass", StringComparison.Ordinal) != true)
            // Avalonia keeps this for itself while Container.Sizing is set.
            .Where(static property => property is not { Name: "QueryProvider", OwnerType.Name: "Container" })
            .Where(control.IsSet)
            .Select(property => (Property: property, Value: control.GetValue(property)))
            // A template has no readable value. The outline classes set one to replace the focus adorner of the theme.
            .Where(static entry => entry.Value is not ITemplate<Control>)
            .Select(entry => $"{GetName(control, entry.Property)}={ValueText.Format(entry.Value)}")
            .ToHashSet(StringComparer.Ordinal);

        // The definitions of a Grid are plain collections, not Avalonia properties.
        if (control is Grid grid)
        {
            AddDefinitions("ColumnDefinitions", grid.ColumnDefinitions.Select(static column => column.Width));
            AddDefinitions("RowDefinitions", grid.RowDefinitions.Select(static row => row.Height));
        }

        return values;

        void AddDefinitions(string property, IEnumerable<GridLength> lengths)
        {
            var text = string.Join(",", lengths);

            if (text.Length > 0)
            {
                values.Add($"{property}={text}");
            }
        }
    }

    /// <summary>
    /// The name as AXAML writes it on this control: FontSize on a TextBlock, but Grid.ColumnSpan on a Border.
    /// </summary>
    private static string GetName(AvaloniaObject control, AvaloniaProperty property) =>
        AvaloniaPropertyRegistry.Instance.FindRegistered(control, property.Name) == property
            ? property.Name
            : $"{property.OwnerType.Name}.{property.Name}";

    private bool Accepts(AvaloniaObject control, string classList)
    {
        _warnings.Clear();

        try
        {
            Tw.SetClass(control, classList);
        }
        catch (Exception exception)
        {
            _problems.Add($"{classList} on {control.GetType().Name} throws: {exception.Message}");
            return false;
        }

        return !_warnings.HasWarning;
    }

    /// <summary>
    /// The color of --color-*, also when the theme has another one for the background with this name.
    /// </summary>
    private static string? GetColor(string name) =>
        GetBackground(ThemeVariables.Current.HasOtherNamespaces && ThemeVariables.Current.Contains("--color-" + name) ? $"bg-(--color-{name})" : "bg-" + name);

    private static string? GetBackground(string name)
    {
        var border = new Border();
        Tw.SetClass(border, name);
        return border.Background is ISolidColorBrush brush ? ValueText.ToHex(brush.Color) : null;
    }

    /// <summary>
    /// Writes a padding or margin that the theme has a variable for with the size of --spacing. The class that it stands for
    /// does not read that variable.
    /// </summary>
    private static string WithoutOwnVariable(string name) =>
        ThemeClass.Find(name, ThemeVariables.Current) is { } found && ThemeNamespace.Find(found.Variable) is { IsOther: true } &&
        name.LastIndexOf('-') is var dash && SpacingScale.TryGetPixels(name[(dash + 1)..], out var pixels)
            ? string.Create(CultureInfo.InvariantCulture, $"{name[..dash]}-[{pixels}px]")
            : name;

    /// <summary>
    /// The variable of a class that has a color from another namespace than --color-*.
    /// </summary>
    private static string? FindThemeColor(string name) =>
        ThemeClass.Find(name, ThemeVariables.Current) is { } item && ThemeNamespace.Find(item.Variable) is { IsOther: true, IsColor: true } ? item.Variable : null;

    /// <summary>
    /// The color a class is about. Font-black is not a color: only a prefix that takes other colors too counts.
    /// </summary>
    private string? FindColor(string name, Dictionary<string, string?> colors)
    {
        // A shadow or a width of the theme can have the name of a color, and comes first.
        if (ThemeClass.Find(name, ThemeVariables.Current) is { Variable: { } variable } && ThemeNamespace.Find(variable) is { } found && (found.IsShadow || found.IsOther))
        {
            return !found.IsColor || IsTextColor(variable) ? null : GetBackground($"bg-({variable})");
        }

        foreach (var prefix in _colorPrefixes.Where(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
        {
            var value = name[prefix.Length..];

            if (!colors.TryGetValue(value, out var color))
            {
                // Neither the class nor the variable says which color it is.
                color = value is "current" or "inherit" || IsTextColor("--color-" + value) ? null : GetColor(value);
                colors[value] = color;
            }

            if (color is not null)
            {
                return color;
            }
        }

        return null;

        static bool IsTextColor(string variable) =>
            ThemeVariables.Current.TryGetValue(variable, out var value, out _) && value.Text.Equals("currentcolor", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A line for a variant that works: with every class, or only with the color classes it lists (placeholder:text-*).
    /// </summary>
    private string? DescribeVariant(string name)
    {
        if (IsAcceptedAnywhere($"{name}:{PlainClass}"))
        {
            return $"[{Quote(name)}]";
        }

        var prefixes = _colorPrefixes.Where(prefix => IsAcceptedAnywhere($"{name}:{prefix}{SampleColor}")).ToArray();

        return prefixes.Length == 0 ? null : $"[{Quote(name)}, [{string.Join(", ", prefixes.Select(Quote))}]]";
    }

    private bool IsAcceptedAnywhere(string classList) => Array.Exists(Targets, create => Accepts(create(), classList));

    private static string ToLine(string name, string detail, string? color) =>
        color is null ? $"[{Quote(name)}, {Quote(detail)}]" : $"[{Quote(name)}, {Quote(detail)}, {Quote(color)}]";
}
