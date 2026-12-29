using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Browser;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Logging;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.Diagnostics;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using TwClass.Sample.Docs;
using TwClass.Theme;

namespace TwClass.Sample.Playground;

/// <summary>
/// The preview of the playground on the web site: loads AXAML that the reader types and shows it.
/// </summary>
internal static partial class Program
{
    // Elements follow each other from top to bottom, as in the body of a web page. The start is on a line of its own, so
    // that only the line numbers of the code are different.
    private const string Start =
        "<StackPanel xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:tw=\"using:TwClass\">\n";

    private const string End = "\n</StackPanel>";

    private static readonly WarningSink Warnings = new();

    private static readonly ScrollViewer Preview = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };

    private static Task Main()
    {
        Logger.Sink = Warnings;
        // The loader only finds types in assemblies that are in use already.
        RuntimeHelpers.RunClassConstructor(typeof(Tw).TypeHandle);

        return AppBuilder.Configure(static () => new PlaygroundApp(Preview))
            .WithInterFont()
            .WithSampleSerifFont()
            // The same surface as that of an example.
            .AfterSetup(static _ => Tw.SetClass(Preview, "bg-white dark:bg-[#10141e]"))
            .StartBrowserAppAsync("app", new BrowserPlatformOptions
            {
                // See Program.cs of TwClass.Sample.Browser.
                FrameworkAssetPathResolver = static file =>
                    $"../_content/Avalonia.Browser/{file}?v={typeof(AvaloniaView).Assembly.GetName().Version}",
            });
    }

    /// <summary>
    /// Shows the code with a theme, or keeps what was there when the code has a mistake.
    /// </summary>
    /// <param name="code">The AXAML.</param>
    /// <param name="theme">The text for <c>tw:Tw.Theme</c>.</param>
    /// <returns>
    /// One text for each finding: its kind (<c>error</c> or <c>class</c>), line, column, and the message or the class
    /// without effect, with a tab between them. The line is 0 when it is not known. The position of a class is that of
    /// the element that has it. A mistake in the theme has the kind <c>theme</c>, its place in the text and its length
    /// instead of a line and a column.
    /// </returns>
    [JSExport]
    internal static string[] Show(string code, string theme)
    {
        var mistakes = new List<string>();
        ThemeVariables.Parse(theme, (message, start, length) => mistakes.Add($"theme\t{start}\t{length}\t{message}"));
        Tw.SetTheme(Application.Current!, theme);

        return [.. mistakes, .. ShowCode(code)];
    }

    private static string[] ShowCode(string code)
    {
        // There is no class behind the code. The spaces keep the positions.
        code = ClassOfFile().Replace(code, static match => new string(' ', match.Length));
        // A whole file has its own namespaces, which are only allowed on the root element.
        var isWrapped = !RootWithNamespace().IsMatch(code);
        var firstLine = isWrapped ? 1 : 0;
        var errors = new List<string>();
        var before = Preview.Content;
        Warnings.Entries.Clear();

        try
        {
            var root = AvaloniaRuntimeXamlLoader.Load(
                new RuntimeXamlLoaderDocument(isWrapped ? Start + code + End : code),
                new RuntimeXamlLoaderConfiguration
                {
                    LocalAssembly = typeof(Program).Assembly,
                    UseCompiledBindingsByDefault = true,
                    CreateSourceInfo = true,
                    DiagnosticHandler = diagnostic =>
                    {
                        if (diagnostic.Severity >= RuntimeXamlDiagnosticSeverity.Error)
                        {
                            errors.Add(diagnostic.Title);
                        }

                        return diagnostic.Severity;
                    },
                });

            Preview.Content = new StageFit
            {
                Child = root as Control ?? throw new InvalidOperationException("The root element is not a control."),
            };
            Preview.UpdateLayout();
        }
        catch (Exception exception)
        {
            Preview.Content = before;
            // What follows from a type that was not found says no more than the message about the type.
            var messages = errors.Where(static error => !error.Contains("{Unknown type}")).DefaultIfEmpty(exception.Message);
            return [.. messages.Distinct().Select(message => ErrorOf(message, firstLine, code.Count('\n') + 1))];
        }

        return [.. Warnings.Entries.ToArray().SelectMany(warning => ClassesWithoutEffect(warning, firstLine)).Distinct()];
    }

    [JSExport]
    internal static void SetTheme(bool dark) =>
        Application.Current!.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;

    // The position is at the end of a message, and some name another line too.
    private static string ErrorOf(string message, int firstLine, int lastLine)
    {
        var position = PositionAtEnd().Match(message);
        var text = LineInText().Replace(
            position.Success ? message[..position.Index] : message,
            match => $"line {int.Parse(match.Groups[1].Value) - firstLine}");

        if (!position.Success)
        {
            return $"error\t0\t0\t{text}";
        }

        var line = int.Parse(position.Groups[1].Value) - firstLine;

        return line > lastLine
            ? $"error\t0\t0\t{text.Replace("the end tag of 'StackPanel'", "the end of the code")}"
            : $"error\t{line}\t{position.Groups[2].Value}\t{text}";
    }

    [GeneratedRegex(@"\bx:Class\s*=\s*""[^""\n]*""")]
    private static partial Regex ClassOfFile();

    [GeneratedRegex(@"<[\w:.]+\s[^>]*?\bxmlns\s*=")]
    private static partial Regex RootWithNamespace();

    [GeneratedRegex(@"\s*Line (\d+), position (\d+)\.\s*$")]
    private static partial Regex PositionAtEnd();

    [GeneratedRegex(@"\bline (\d+)")]
    private static partial Regex LineInText();

    private static IEnumerable<string> ClassesWithoutEffect(Warning warning, int firstLine)
    {
        if (XamlSourceInfo.GetXamlSourceInfo(warning.Element) is not { } position || Tw.GetClass(warning.Element) is not { } list)
        {
            return [];
        }

        return list.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Distinct()
            .Where(name => IsAbout(warning, name))
            .Select(name => $"class\t{position.LineNumber - firstLine}\t{position.LinePosition}\t{name}");
    }

    // A warning names the class, without its variants, or only the property that the element does not have. For a
    // property, the class is found by trying each one on another element of the same type.
    private static bool IsAbout(Warning warning, string name)
    {
        var utility = name.Trim('!');

        if (utility == warning.Subject || utility.EndsWith($":{warning.Subject}", StringComparison.Ordinal) ||
            utility.EndsWith($":!{warning.Subject}", StringComparison.Ordinal))
        {
            return true;
        }

        if (warning.Element.GetType().GetConstructor(Type.EmptyTypes) is not { } constructor)
        {
            return false;
        }

        Warnings.Entries.Clear();
        Tw.SetClass((AvaloniaObject)constructor.Invoke(null), name);
        return Warnings.Entries.Any(entry => entry.Template == warning.Template && entry.Subject == warning.Subject);
    }

    private readonly record struct Warning(AvaloniaObject Element, string Template, string? Subject);

    /// <summary>
    /// Collects what TwClass logs about classes that it ignores.
    /// </summary>
    private sealed class WarningSink : ILogSink
    {
        public List<Warning> Entries { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == "TwClass";

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
            Log(level, area, source, messageTemplate, []);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
        {
            if (IsEnabled(level, area) && source is AvaloniaObject element)
            {
                Entries.Add(new Warning(element, messageTemplate, propertyValues.FirstOrDefault()?.ToString()));
            }
        }
    }
}

internal sealed class PlaygroundApp(Control preview) : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is ISingleViewApplicationLifetime lifetime)
        {
            lifetime.MainView = preview;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
