using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Logging;
using TwClass.Theme;

namespace TwClass.ClassList;

/// <summary>
/// Writes what the library knows about the classes with a theme variable. The VS Code extension judges them with code of its
/// own, which reads this from classes.json. Its tests, and those of the build check and of the Visual Studio extension, compare
/// their answers with problem-results.json.
/// </summary>
internal static class VariableFiles
{
    /// <summary>
    /// Values of every type, and some that are nearly one.
    /// </summary>
    private static readonly string[] Values =
    [
        "0", "4px", "-4px", "1.5rem", "2em", "10vw", "0px", "50%", "150%", "-5%", "5", "-5", "1.5", "-0.5", ".5", "700", "1e2", "1e2px", "+4px", "45deg",
        "-45deg", "0.25turn", "0.2s", "-150ms", "0.2s, 1s", "16/9", "16 / 9", "red", "#0af", "#0af8", "RED", "rgb(1 2 3 / 50%)",
        "calc(1rem + 1px)", "calc(1px - 5px)", "calc(5% - 10%)", "calc(0)", "calc(3 / 2)", "calc(1 - 3)", "calc(45deg * 2)", "calc(1s / 4)", "calc(1s - 2s)", "calc(100% - 1rem)",
        "calc(1em + 1px)", "calc(1rem+1px)", "1in", "calc(4px) calc(8px)", "0 0 calc(2px * 2) red", "round(1.5px, 1px)",
        "oklch(0.7 0.1 200)", "currentColor", "transparent", "auto", "none", "normal", "bold", "medium", "thin", "small", "cover", "center", "top left",
        "left 10% top 4px", "4px 8px", "4px 8px 1px 2px", "4px 8px 1px 2px 3px", "4px, 8px", "4px 8px, 1px auto", "50% 50%", "1fr 2fr", "repeat(3, 1fr)",
        "minmax(0, 1fr)", "[a] 1fr [b]", "min-content", "fit-content(10px)", "span 2", "span 2 / span 3", "1 / 3", "main", "main / side", "-1",
        "ease-in", "cubic-bezier(0.4, 0, 0.2, 1)", "steps(4, end)", "linear", "0 2px 4px #0003", "0 2px 4px 1px red", "inset 0 1px red",
        "0 1px red, 0 2px blue", "0 1px", "0 1 2 red", "2px 2px abc", "Arial", "Arial, 'My Font'", "\"My Font\", serif", "Arial 4px", "'ss01' on", "\"tnum\"",
        "url(a.png)", "linear-gradient(red, blue)", "red, blue", "45deg, red, blue", "to right, red, blue", "to right in oklab, red 10%, blue",
        "circle at center, red, blue", "at 10% 20%, red, blue", "from 45deg, red, blue", "4px 8px, red, blue", "in oklch, red, blue", "abc, red",
        "red 10%", "red 10%, blue 20% 30%", "red, 10%, blue", "red, 45deg, blue", "red, 10%", "red, blue, abc", "red calc(5% + 5%), blue", "10%, red, blue",
        "45deg, red", "45deg, 90deg", "45deg at center", "45deg at center, red, blue", "0, red, blue", "center, red, blue", "to right", "at center",
        "translateX(4px)", "rotate(45deg) scale(2)", "x 45deg", "1 1 0 45deg", "1 1 auto", "2 0%", "opacity", "opacity, transform", "abc", "abc def", "spin 1s linear infinite", "a 1s, b 2s 1s both",
        "calc(1px + 2px)", "var(--gone)", "",
    ];

    public static string DescribeUses() =>
        new StringBuilder("{\n\"defaults\": [\n")
            .AppendJoin(",\n", ThemeVariables.DefaultsWithoutClasses.Select(static item =>
                $"[{ClassListBuilder.Quote(item.Name)}, {(int)item.Value.Type}, {ClassListBuilder.Quote(item.Value.Text)}]"))
            .Append("\n],\n\"negative\": [").AppendJoin(", ", VariableUses.NegativeRoots.Order(StringComparer.Ordinal).Select(ClassListBuilder.Quote))
            .Append("],\n\"uses\": {\n").AppendJoin(",\n", VariableUses.Known.Select(static item => $"{ClassListBuilder.Quote(item.Key)}: {Describe(item.Value)}"))
            .Append("\n}\n}").ToString();

    public static string BuildResults(IEnumerable<ProblemCase> cases)
    {
        var original = Logger.Sink;
        var sink = new MessageSink();
        Logger.Sink = sink;

        try
        {
            return new StringBuilder("{\n\"cases\": [\n").AppendJoin(",\n", cases.Select(Describe))
                .Append("\n],\n\"values\": [").AppendJoin(", ", Values.Select(ClassListBuilder.Quote))
                .Append("],\n\"answers\": {\n").AppendJoin(",\n", DescribeAnswers())
                .Append("\n}\n}\n").ToString();
        }
        finally
        {
            Logger.Sink = original;
        }

        string Describe(ProblemCase item)
        {
            Tw.SetTheme(Application.Current!, item.Theme);

            // One at a time, because the library reports them in the order in which it applies them.
            var problems = item.Classes.Split(' ').SelectMany(name =>
            {
                sink.Messages.Clear();
                Tw.SetClass(new Border(), name);
                return sink.Messages.Where(static message => message.Contains("cannot use the variable", StringComparison.Ordinal)).ToArray();
            }).ToArray();
            Tw.SetTheme(Application.Current!, null);
            return $$"""
                { "name": {{ClassListBuilder.Quote(item.Name)}},
                "theme": {{ClassListBuilder.Quote(item.Theme)}},
                "classes": {{ClassListBuilder.Quote(item.Classes)}},
                "problems": [{{string.Concat(problems.Select(static (message, index) => (index == 0 ? "\n" : ",\n") + ClassListBuilder.Quote(message)))}}
                ] }
                """.ReplaceLineEndings("\n");
        }
    }

    // One character for each value: ! when the class cannot have it, ? when it is right in CSS and not supported, or a dot.
    private static IEnumerable<string> DescribeAnswers()
    {
        var theme = ThemeVariables.Parse(string.Concat(Values.Select(static (value, index) => $"--v{index}: {value};")), static (_, _, _) => { });
        var states = new Dictionary<VariableState, char>
        {
            [VariableState.Valid] = '.',
            [VariableState.Unsupported] = '?',
            [VariableState.Wrong] = '!',
            [VariableState.Missing] = '-',
        };

        foreach (var name in VariableUses.Known.Keys)
        {
            var colon = name.IndexOf(':');
            var (root, hint) = colon < 0 ? (name, string.Empty) : (name[..colon], name[(colon + 1)..] + ":");
            var formats = new List<string> { $"{root}-({hint}--v)", $"{root}-[{hint}var(--v)_4px]", $"{root}-[{hint}red_var(--v)]" };

            if (VariableUses.HasNegative(root))
            {
                formats.Add($"-{root}-({hint}--v)");
            }

            foreach (var format in formats)
            {
                var answers = Values.Select((_, index) => states[VariableClass.Check(format.Replace("--v", $"--v{index}", StringComparison.Ordinal), theme).State]);
                yield return $"{ClassListBuilder.Quote(format)}: {ClassListBuilder.Quote(string.Concat(answers))}";
            }
        }
    }

    private static string Describe(VariableUse use)
    {
        var fields = new List<string>
        {
            $"\"purpose\": {ClassListBuilder.Quote(use.Purpose)}",
            $"\"accepts\": {(int)use.Accepts}",
        };

        Add(use.Unsupported != CssTypes.None, "unsupported", $"{(int)use.Unsupported}");
        Add(use.Parts != 1, "parts", $"{use.Parts}");
        Add(use.Also is not null, "also", ClassListBuilder.Quote(ToJavaScript(use.Also)));
        Add(use.Range.Min != 0, "min", $"{use.Range.Min}");
        Add(use.Range.Max < double.MaxValue, "max", $"{use.Range.Max}");
        Add(use.IsCalculated, "isCalculated", "true");
        Add(use.HasPercentages, "hasPercentages", "true");
        Add(use.CanBeEmpty, "canBeEmpty", "true");
        Add(use.Gradient is not null, "gradient", ClassListBuilder.Quote(ToJavaScript(use.Gradient)));
        Add(use.Stops is not null, "stops", ClassListBuilder.Quote(use.Stops ?? string.Empty));
        Add(use.OtherStops is not null, "otherStops", ClassListBuilder.Quote(use.OtherStops ?? string.Empty));
        Add(use.Places != CssTypes.None, "places", $"{(int)use.Places}");
        return $"{{ {string.Join(", ", fields)} }}";

        void Add(bool isUsed, string name, string value)
        {
            if (isUsed)
            {
                fields.Add($"\"{name}\": {value}");
            }
        }

        static string ToJavaScript(string? pattern) => pattern?.Replace(@"\z", "$", StringComparison.Ordinal) ?? string.Empty;
    }

    private sealed class MessageSink : ILogSink
    {
        public List<string> Messages { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == "TwClass";

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Messages.Add(messageTemplate);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
            Messages.Add(propertyValues.Aggregate(messageTemplate, static (text, value) =>
            {
                var (start, end) = (text.IndexOf('{'), text.IndexOf('}'));
                return start < 0 ? text : $"{text[..start]}{value}{text[(end + 1)..]}";
            }));
    }
}
