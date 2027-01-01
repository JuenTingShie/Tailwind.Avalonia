using System.Collections.Immutable;
using System.Reflection;
using Avalonia;
using Avalonia.Logging;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace TwClass.Analyzers.Tests;

/// <summary>
/// What the build says about <c>tw:Tw.Theme</c> in an AXAML file.
/// </summary>
public class ThemeAnalyzerTests
{
    private const string Start = "<Application xmlns=\"https://github.com/avaloniaui\" xmlns:tw=\"using:TwClass\">\n    <tw:Tw.Theme>";
    private const string End = "</tw:Tw.Theme>\n</Application>";

    private static Task<ImmutableArray<Diagnostic>> Analyze(string source, string path = "App.axaml") =>
        AnalyzerRunner.Analyze(new ThemeAnalyzer(), (path, source));

    /// <summary>
    /// The marked text and the message of each diagnostic.
    /// </summary>
    private static async Task<string[]> Marks(string source) =>
        [.. (await Analyze(source)).Select(diagnostic => $"[{AnalyzerRunner.MarkedText(diagnostic, source)}] {diagnostic.GetMessage()}")];

    [Theory]
    [InlineData("spacing: 5px;", "[spacing] Tw.Theme: 'spacing' does not start with '--'.")]
    [InlineData("--my-a: var(--my-b) 1px; --my-b: 1px var(--my-b);", "[var(--my-b) 1px] Tw.Theme: '--my-a' refers to itself.", "[1px var(--my-b)] Tw.Theme: '--my-b' refers to itself.")]
    [InlineData("--default-x: 5px;", "[--default-x] Tw.Theme: '--default-x' is not supported.")]
    [InlineData("--animate-spin: 5px;", "[5px] Tw.Theme: '5px' is not an animation that '--animate-spin' can have.")]
    [InlineData("--animate-a: spin 1s 2s 3s;", "[spin 1s 2s 3s] Tw.Theme: 'spin 1s 2s 3s' is not an animation that '--animate-a' can have.")]
    [InlineData("--animate-a: spin -1s;", "[spin -1s] Tw.Theme: 'spin -1s' is not an animation that '--animate-a' can have.")]
    [InlineData("--animate-a: a 1s;", "[a 1s] Tw.Theme: '--animate-a' needs '@keyframes a', which the theme does not have.")]
    [InlineData("--animate-a: a 1s; @keyframes a { to { width: 5px } }", "[width] Tw.Theme: 'width' is not supported in @keyframes. Only opacity, transform and animation-timing-function are.")]
    [InlineData("@keyframes a { to { opacity: 5px; } }", "[5px] Tw.Theme: '5px' is not a value that opacity can have here.")]
    [InlineData("@keyframes a { to { transform: rotate(5); } }", "[rotate(5)] Tw.Theme: 'rotate(5)' is not a value that transform can have here.")]
    [InlineData("@keyframes a { to { animation-timing-function: fast; } }", "[fast] Tw.Theme: 'fast' is not a value that animation-timing-function can have here.")]
    [InlineData("@keyframes a { to { opacity: var(--my-x); } }", "[var(--my-x)] Tw.Theme: 'var(--my-x)' cannot be used: the theme has no '--my-x'.")]
    [InlineData("@keyframes a { to { opacity 1; } }", "[opacity 1] Tw.Theme: 'opacity 1' has no colon between the name and the value.")]
    [InlineData("@keyframes a { 0%, 120%, half { opacity: 1; } }", "[120%] Tw.Theme: '120%' is not the place of a step. Use from, to or a percentage from 0% to 100%.", "[half] Tw.Theme: 'half' is not the place of a step. Use from, to or a percentage from 0% to 100%.")]
    [InlineData("@keyframes a { opacity: 1; }", "[opacity: 1;] Tw.Theme: 'opacity: 1;' is not a step. A step looks like 50% { opacity: 0.5; }.")]
    [InlineData("@keyframes a { to { opacity: 1; }", "[a] Tw.Theme: '@keyframes a' has no '}' at its end.")]
    [InlineData("@keyframes a; --spacing: 5rlh;", "[a] Tw.Theme: '@keyframes a' has no steps between '{' and '}'.", "[5rlh] Tw.Theme: '5rlh' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("@keyframes { to { opacity: 1; } }", "[@keyframes] Tw.Theme: '@keyframes' has no name.")]
    [InlineData("@keyframes 5a { to { opacity: 1; } }", "[5a] Tw.Theme: '5a' is not a valid name for '@keyframes'.")]
    [InlineData("--my-a: 1px\n@keyframes a { to { opacity: 1; } } --spacing: 5rlh;", "[5rlh] Tw.Theme: '5rlh' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("--default-font-family: Arial;", "[--default-font-family] Tw.Theme: '--default-font-family' is not supported. Set the font on the window instead.")]
    [InlineData("--text-huge--line-height: 5rlh;", "[5rlh] Tw.Theme: '5rlh' is not a line height that '--text-huge--line-height' can have. Use px or rem.")]
    [InlineData("--font-weight-book: heavy;", "[heavy] Tw.Theme: 'heavy' is not a font weight that '--font-weight-book' can have.")]
    [InlineData("--spacing 5px;", "[--spacing 5px] Tw.Theme: '--spacing 5px' has no colon between the name and the value.")]
    [InlineData("--spacing:  5rlh ;", "[5rlh] Tw.Theme: '5rlh' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("--spacing:;", "[:] Tw.Theme: '' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("--color-brand: #0ag;", "[#0ag] Tw.Theme: '#0ag' is not a color that '--color-brand' can have.")]
    [InlineData("--color-brand: redd;", "[redd] Tw.Theme: 'redd' is not a color that '--color-brand' can have.")]
    [InlineData("--color-brand: rgb(1e999 0 0);", "[rgb(1e999 0 0)] Tw.Theme: 'rgb(1e999 0 0)' is not a color that '--color-brand' can have.")]
    [InlineData("--radius-lg: red;", "[red] Tw.Theme: 'red' is not a length that '--radius-lg' can have. Use px or rem.")]
    [InlineData("--aspect-photo: 4px;", "[4px] Tw.Theme: '4px' is not a ratio that '--aspect-photo' can have.")]
    [InlineData("--ease-fluid: 1s;", "[1s] Tw.Theme: '1s' is not an easing that '--ease-fluid' can have.")]
    [InlineData("--default-transition-duration: 5;", "[5] Tw.Theme: '5' is not a time that '--default-transition-duration' can have.")]
    [InlineData("--radius-a: var(--ease-in);", "[var(--ease-in)] Tw.Theme: '--radius-a' refers to '--ease-in', which is an easing.")]
    [InlineData("--color-*: red;", "[red] Tw.Theme: '--color-*' only takes the value initial, not 'red'.")]
    [InlineData("--color-a: var(--color-b);", "[var(--color-b)] Tw.Theme: '--color-a' refers to '--color-b', which the theme does not have.")]
    [InlineData("--color-a: var(--color-a);", "[var(--color-a)] Tw.Theme: '--color-a' refers to itself.")]
    [InlineData("--spacing: 5px /* no end", "[/*] Tw.Theme: A comment has no end.")]
    [InlineData("/* one */ --spacing: /* two */ 5rlh;", "[5rlh] Tw.Theme: '5rlh' is not a length that '--spacing' can have. Use px or rem.")]
    public async Task Mistake_Is_Marked(string theme, params string[] expected) => Assert.Equal(expected, await Marks(Start + theme + End));

    [Theory]
    [InlineData("--spacing: 5px; --spacing-gutter: 1.5rem; --breakpoint-3xl: 120rem; --container-tile: 9rem;")]
    [InlineData("--color-a: #0af; --color-b: oklch(0.72 0.11 178); --color-c: rgb(0 1 2 / 50%); --color-d: hsl(20, 30%, 40%);")]
    [InlineData("--color-a: rebeccapurple; --color-b: transparent; --color-c: var(--color-red-500); --color-e: var(--color-black);")]
    [InlineData("--*: initial; --color-*: initial; --color-red-*: initial; --spacing: initial;")]
    [InlineData("--my-color: #0af; --my-shadow: 0 0 4px var(--my-color); --colour-brand: abc; --color-a: var(--my-color);")]
    [InlineData("--radius-card: 12px; --radius-half: 50%; --blur-soft: 2px; --perspective-far: 2000px; --aspect-photo: 4 / 3;")]
    [InlineData("--ease-fluid: cubic-bezier(0.3, 0, 0, 1); --default-transition-duration: 0.3s; --default-transition-timing-function: var(--ease-fluid);")]
    [InlineData("--animate-a: a 1s ease-in-out 0.5s infinite alternate both; --animate-b: var(--animate-a), spin 2s; --animate-none: none; --animate-*: initial; @keyframes a { from { opacity: 0 } }")]
    [InlineData("--my-x: 5px; @keyframes a { 0%, 50.5% { transform: translate(-50%, var(--my-x)) rotate(-3deg) scale(1.1); opacity: 50%; /* } */ } to { transform: none } } @keyframes 'b' {}")]
    [InlineData("--my-a: 'a b'; --my-b: f(1 2); --my-c: 'a b' 1s; --my-d: span 2, x y;")]
    [InlineData("--shadow-a: 0 0 clamp(4px, 1vw, 16px) red; --drop-shadow-a: 0 calc(1em + 1px) 2px red; --spacing: clamp(0.2rem, 0.5vw, 0.3rem);")]
    [InlineData("--radius-*: initial; --default-*: initial; --default-transition-*: initial; --ease-in: initial; --color-same: currentcolor;")]
    [InlineData("")]
    public async Task Valid_Theme_Has_No_Diagnostics(string theme) => Assert.Empty(await Analyze(Start + theme + End));

    [Fact]
    public async Task Names_Of_Colors_Are_Those_Of_Avalonia()
    {
        var names = typeof(Avalonia.Media.Colors).GetProperties(BindingFlags.Public | BindingFlags.Static).Select(static color => color.Name);

        Assert.Empty(await Analyze(Start + string.Concat(names.Select(static name => $"--color-{name}: {name};")) + End));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task Position_Is_That_In_The_File(string lineBreak)
    {
        var source = (Start + "\n        --spacing: 5px;\n        --color-brand: #0ag;\n    " + End).Replace("\n", lineBreak);

        var span = Assert.Single(await Analyze(source)).Location.GetLineSpan();

        Assert.Equal("App.axaml", span.Path);
        Assert.Equal(new LinePositionSpan(new LinePosition(3, 23), new LinePosition(3, 27)), span.Span);
    }

    [Theory]
    [InlineData("<Application xmlns:tw=\"using:TwClass\" tw:Tw.Theme=\"--spacing: 5px;&#10;--spacing: 5rlh;\" />")]
    [InlineData("<Application xmlns:tw='using:TwClass'\r\n    tw:Tw.Theme='--spacing: 5px;\r\n    --spacing: 5rlh;' />")]
    [InlineData("<Application xmlns:x=\"clr-namespace:TwClass;assembly=TwClass\"><x:Tw.Theme><![CDATA[--spacing: 5rlh;]]></x:Tw.Theme></Application>")]
    [InlineData("<Application xmlns:tw=\"using:TwClass\"><tw:Tw.Theme>--spacing: 1px;<!-- one -->--spacing: 5rlh;</tw:Tw.Theme></Application>")]
    public async Task Every_Way_To_Write_It_Is_Read(string source) =>
        Assert.Equal(["[5rlh] Tw.Theme: '5rlh' is not a length that '--spacing' can have. Use px or rem."], await Marks(source));

    [Theory]
    [InlineData("App.axaml", "<Application xmlns:tw=\"using:TwClass\" tw:Tw.Theme=\"{x:Static brand:BrandTheme.Variables}\" />")]
    [InlineData("App.axaml", "<Application xmlns:tw=\"using:Other\" tw:Tw.Theme=\"--spacing: 5rlh;\" />")]
    [InlineData("App.axaml", "<Application xmlns:tw=\"using:TwClass\"><tw:Tw.Theme>--spacing: 5rlh;")]
    [InlineData("App.axaml", "<Border><!-- Tw.Theme --></Border>")]
    [InlineData("notes.txt", "<Application xmlns:tw=\"using:TwClass\" tw:Tw.Theme=\"--spacing: 5rlh;\" />")]
    public async Task Other_Text_Is_Left_Alone(string path, string source) => Assert.Empty(await Analyze(source, path));

    /// <summary>
    /// The analyzer has a copy of the code for .NET Standard 2.0, which must not judge differently.
    /// </summary>
    [Fact]
    public async Task Build_Says_The_Same_As_The_Running_App()
    {
        const string theme = """
            spacing: 5px; --color-a: #12; --color-b: #12g; --color-c: hsl(1 2 3); --color-d: rgb(1 2); --color-e: oklch(1 2 3 4);
            --color-f: rgb(1 2 3 4 / 5); --color-g: RED; --color-h: re d; --spacing: 1e3px; --spacing: 5.px; --spacing: .5rem;
            --container-ä: 1px; --container-a b: 1px; --breakpoint-: 1px; --color-i: var(--spacing); --color-j: var(x); --: 1px
            """;
        var sink = new Sink();
        var original = Logger.Sink;
        Logger.Sink = sink;

        try
        {
            var application = new Application();
            Tw.SetTheme(application, theme);
            Tw.SetTheme(application, null);
        }
        finally
        {
            Logger.Sink = original;
        }

        var built = (await Analyze(Start + theme + End)).Select(static diagnostic => diagnostic.GetMessage()["Tw.Theme: ".Length..]);

        Assert.NotEmpty(sink.Problems);
        Assert.Equal(sink.Problems.Order(), built.Order());
    }

    private sealed class Sink : ILogSink
    {
        public List<string> Problems { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => area == "TwClass";

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Problems.Add(messageTemplate);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
            Problems.Add((string)propertyValues[0]!);
    }
}
