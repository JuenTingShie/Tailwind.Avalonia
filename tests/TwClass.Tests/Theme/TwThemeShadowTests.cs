using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace TwClass.Tests.Theme;

/// <summary>
/// The variables for shadows and rings in a theme. The expected values are what Chrome shows for the style sheet of Tailwind,
/// for an element with a font size of 20px, written as classes with the same result in the default theme.
/// </summary>
public sealed class TwThemeShadowTests : IDisposable
{
    private const string Card =
        "--shadow-card: 0 1px 2px red, 0 2px 4px blue; --shadow-md: 0 9px red; --shadow-in: inset 0 1px red; --shadow-e: var(--shadow-card); --shadow-f: var(--shadow-sm); " +
        "--shadow-g: var(--shadow-card), 0 3px lime; --shadow-c: 0 1px 3px; --color-c: #00ff00; --shadow-d: 0 1px var(--color-c); --shadow-x: 0 .5em 1em 2px red;";

    private const string Names =
        "--shadow-none: 0 1px red; --shadow-inherit: 0 2px red; --shadow-current: 0 3px red; --shadow-red-500: 0 5px blue; --shadow-1: 0 6px red; --shadow-1_5: 0 8px red;";

    private const string Inset =
        "--inset-shadow-card: inset 0 1px red; --inset-shadow-b: 0 1px red; --inset-shadow-two: inset 0 1px red, 0 2px blue; --inset-shadow-e: var(--inset-shadow-b); --inset-shadow-none: 0 1px red;";

    private const string Drop =
        "--drop-shadow-card: 0 1px 2px red; --drop-shadow-md: 0 9px red; --drop-shadow-e: var(--drop-shadow-card); --drop-shadow-red-500: 0 5px blue; --drop-shadow-none: 0 1px red; " +
        "--drop-shadow-two: 0 1px red, 0 2px blue; --drop-shadow-i: inset 0 1px red; --drop-shadow-n: none;";

    private const string OfText =
        "--text-shadow-card: 0 1px 2px red; --text-shadow-two: 0 1px red, 0 2px blue; --text-shadow-md: 0 9px red; --text-shadow-n: none; --text-shadow-s: 0 1px 2px 3px red; --text-shadow-red-500: 0 5px blue; --text-shadow-x: 0 .1em red;";

    private readonly Application _application = new();

    // The theme is the same for all tests.
    public void Dispose() => Tw.SetTheme(_application, null);

    private static T With<T>(string classes)
        where T : Control, new()
    {
        var element = new T();
        var parent = new Border { Child = element };
        TextElement.SetFontSize(parent, 20);
        TextElement.SetForeground(parent, Brushes.Navy);
        Tw.SetClass(element, classes);
        return element;
    }

    private static (double X, double Y, double Blur, Color Color, double Opacity)? EffectOf(string classes) =>
        With<TextBlock>(classes).Effect is DropShadowEffect { Opacity: > 0 } effect
            ? (effect.OffsetX, effect.OffsetY, effect.BlurRadius, effect.Color, effect.Opacity)
            : null;

    [Theory]
    [InlineData(Card, "shadow-card", "shadow-[0_1px_2px_red,0_2px_4px_blue]")]
    [InlineData(Card, "shadow-card/50", "shadow-[0_1px_2px_red,0_2px_4px_blue]/50")]
    [InlineData(Card, "shadow-card/2.5", "shadow-[0_1px_2px_red,0_2px_4px_blue]/2.5")]
    [InlineData(Card, "shadow-card/[12%]", "shadow-[0_1px_2px_red,0_2px_4px_blue]/[12%]")]
    [InlineData(Card, "shadow-card/(--my-opacity)", "shadow-[0_1px_2px_red,0_2px_4px_blue]/40")]
    [InlineData(Card, "shadow-card shadow-lime-500", "shadow-[0_1px_2px,0_2px_4px] shadow-lime-500")]
    [InlineData(Card, "shadow-card/50 shadow-lime-500", "shadow-[0_1px_2px,0_2px_4px]/50 shadow-lime-500")]
    [InlineData(Card, "shadow-card shadow-current", "shadow-[0_1px_2px,0_2px_4px]")]
    [InlineData(Card, "shadow-in", "shadow-[inset_0_1px_red]")]
    [InlineData(Card, "shadow-in shadow-lime-500", "shadow-[inset_0_1px] shadow-lime-500")]
    [InlineData(Card, "shadow-c", "shadow-[0_1px_3px]")]
    [InlineData(Card, "shadow-c/50", "shadow-[0_1px_3px]/50")]
    [InlineData(Card, "shadow-(color:--color-c) shadow-card", "shadow-[0_1px_2px_lime,0_2px_4px_lime]")]
    [InlineData(Card, "shadow-md", "shadow-[0_9px_red]")]
    [InlineData(Card, "shadow-md/50", "shadow-[0_9px_red]/50")]
    [InlineData(Card, "shadow-lg", "shadow-lg")]
    [InlineData(Card, "shadow-card shadow-md", "shadow-[0_9px_red]")]
    [InlineData(Card, "shadow-md shadow-card", "shadow-[0_9px_red]")]
    [InlineData(Card, "shadow-card shadow-lg", "shadow-lg")]
    [InlineData(Card, "shadow-card shadow-[0_1px_red]", "shadow-[0_1px_2px_red,0_2px_4px_blue]")]
    [InlineData(Card, "shadow-card shadow-none", "shadow-none")]
    [InlineData(Card, "shadow-card ring-2", "shadow-[0_1px_2px_red,0_2px_4px_blue] ring-2")]
    [InlineData(Card, "shadow-x", "shadow-[0_10px_20px_2px_red]")]
    [InlineData(Card, "shadow-d", "shadow-[0_1px_lime]")]
    [InlineData(Card, "shadow-d/50", "shadow-[0_1px_lime]/50")]
    [InlineData(Card, "shadow-d shadow-red-500", "shadow-[0_1px] shadow-red-500")]
    [InlineData(Card, "shadow-e", "shadow-[0_1px_2px_red,0_2px_4px_blue]")]
    [InlineData(Card, "shadow-e/50", "shadow-[0_1px_2px_red,0_2px_4px_blue]")]
    [InlineData(Card, "shadow-e shadow-lime-500", "shadow-[0_1px_2px_red,0_2px_4px_blue]")]
    [InlineData(Card, "shadow-f/50 shadow-red-500", "shadow-[0_1px_3px_rgb(0_0_0/.1),0_1px_2px_-1px_rgb(0_0_0/.1)]")]
    [InlineData(Card, "shadow-g shadow-[red]", "shadow-[0_1px_2px_red,0_2px_4px_blue,0_3px_red]")]
    [InlineData(Card, "shadow-(--shadow-card) shadow-lime-500", "shadow-[0_1px_2px_red,0_2px_4px_blue]")]
    [InlineData(Card, "shadow-card/x", "")]
    [InlineData(Card, "-shadow-card", "")]
    [InlineData(Names, "shadow-none", "shadow-none")]
    [InlineData(Names, "shadow-inherit", "")]
    [InlineData(Names, "shadow-current", "shadow-[0_3px_red]")]
    [InlineData(Names, "shadow-red-500", "shadow-[0_5px_blue]")]
    [InlineData(Names, "shadow-red-500/50", "shadow-[0_5px_blue]/50")]
    [InlineData(Names, "shadow-md shadow-red-500", "shadow-[0_5px_blue]")]
    [InlineData(Names, "shadow-1", "shadow-[0_6px_red]")]
    [InlineData(Names, "shadow-1.5", "")]
    [InlineData("--shadow-f: 0 1px red inset;", "shadow-f shadow-lime-500", "shadow-[inset_0_1px] shadow-lime-500")]
    [InlineData("--shadow-g: red 0 1px;", "shadow-g/50", "shadow-[0_1px_red]/50")]
    [InlineData("--shadow-g: red INSET 0 1px;", "shadow-g", "shadow-[inset_0_1px_red]")]
    [InlineData("--shadow-g:\n  0 1px\n  red,\n  0 2px rgb(0 0 0 /\n 50%);", "shadow-g", "shadow-[0_1px_red,0_2px_rgb(0_0_0/50%)]")]
    [InlineData(Inset, "inset-shadow-card", "shadow-[inset_0_1px_red]")]
    [InlineData(Inset, "inset-shadow-card/50", "shadow-[inset_0_1px_red]/50")]
    [InlineData(Inset, "inset-shadow-card inset-shadow-lime-500", "shadow-[inset_0_1px] shadow-lime-500")]
    [InlineData(Inset, "inset-shadow-b", "shadow-[0_1px_red]")]
    [InlineData(Inset, "inset-shadow-two", "shadow-[inset_0_1px_red,0_2px_blue]")]
    [InlineData(Inset, "inset-shadow-e inset-shadow-lime-500", "shadow-[0_1px_red]")]
    [InlineData(Inset, "inset-shadow-none", "inset-shadow-none")]
    [InlineData(Inset, "inset-shadow-xs", "inset-shadow-xs")]
    [InlineData(Inset, "inset-shadow-(--inset-shadow-b)", "shadow-[inset_0_1px_red]")]
    [InlineData("--shadow-*: initial;", "shadow-md", "")]
    [InlineData("--shadow-*: initial;", "shadow-md/50", "")]
    [InlineData("--shadow-*: initial;", "inset-shadow-sm", "inset-shadow-sm")]
    [InlineData("--shadow-*: initial;", "shadow-[0_1px_red]", "shadow-[0_1px_red]")]
    [InlineData("--shadow-*: initial; --color-lg: red;", "shadow-lg shadow-[0_1px]", "shadow-[0_1px_red]")]
    [InlineData("--inset-shadow-*: initial;", "inset-shadow-sm shadow-md", "shadow-md")]
    [InlineData("--inset-*: initial;", "inset-shadow-sm", "inset-shadow-sm")]
    [InlineData("--*: initial; --shadow-a: 0 1px red;", "shadow-a shadow-md inset-shadow-sm ring", "shadow-[0_1px_red] ring")]
    public void Box_Shadows(string theme, string classes, string same)
    {
        var expected = With<Border>(same).BoxShadow;

        Tw.SetTheme(_application, theme + " --my-opacity: 40%;");

        Assert.Equal(expected, With<Border>(classes).BoxShadow);
    }

    /// <summary>
    /// In CSS, one wrong shadow makes the whole box-shadow wrong.
    /// </summary>
    [Theory]
    [InlineData("--shadow-a: red;", "shadow-a")]
    [InlineData("--shadow-a: red;", "shadow-a ring-2")]
    [InlineData("--shadow-a: none;", "shadow-a ring-2")]
    [InlineData("--shadow-lg: none;", "shadow-lg ring-2")]
    [InlineData("--shadow-a: 0;", "shadow-a")]
    [InlineData("--shadow-a: 0 1px -2px red;", "shadow-a")]
    [InlineData("--shadow-a: 0 1;", "shadow-a")]
    [InlineData("--shadow-a: 0 1px 2px 3px 4px red;", "shadow-a")]
    [InlineData("--shadow-a: 0 1px var(--no);", "shadow-a ring-2")]
    [InlineData("--shadow-a: 0 1px redd;", "shadow-a")]
    [InlineData("--inset-shadow-a: red;", "inset-shadow-a shadow-md")]
    [InlineData("--default-ring-width: 5;", "ring shadow-md")]
    [InlineData("--default-ring-width: 0;", "ring shadow-md")]
    [InlineData("--default-ring-width: 10%;", "ring")]
    [InlineData("--default-ring-width: red;", "ring")]
    [InlineData("--default-ring-width: var(--no);", "ring")]
    [InlineData("--default-ring-color: redd;", "ring-2 shadow-md")]
    [InlineData("--default-ring-color: var(--no);", "ring")]
    public void Wrong_Box_Shadows(string theme, string classes)
    {
        Tw.SetTheme(_application, theme);

        Assert.Equal(default, With<Border>("shadow-2xs " + classes).BoxShadow);
        Assert.True(With<Border>(classes).IsSet(Border.BoxShadowProperty));
    }

    [Theory]
    [InlineData("--default-ring-width: 3px; --default-ring-color: blue;", "ring", "ring-3 ring-[blue]")]
    [InlineData("--default-ring-width: 3px; --default-ring-color: blue;", "ring-2", "ring-2 ring-[blue]")]
    [InlineData("--default-ring-width: 3px; --default-ring-color: blue;", "ring ring-red-500", "ring-3 ring-red-500")]
    [InlineData("--default-ring-width: 3px; --default-ring-color: blue;", "ring-current ring", "ring-3")]
    [InlineData("--default-ring-width: 3px; --default-ring-color: blue;", "ring-inherit ring", "ring-3 ring-[blue]")]
    [InlineData("--default-ring-width: 3px; --default-ring-color: blue;", "ring-[5px]", "ring-[5px] ring-[blue]")]
    [InlineData("--default-ring-width: 3px; --default-ring-color: blue;", "inset-ring", "inset-ring")]
    [InlineData("--default-ring-width: 3px; --default-ring-color: blue;", "inset-ring-2 ring", "inset-ring-2 ring-3 ring-[blue]")]
    [InlineData("--default-ring-width: .5em; --default-ring-color: var(--color-lime-500);", "ring", "ring-10 ring-lime-500")]
    [InlineData("--default-ring-width: var(--spacing);", "ring", "ring-4")]
    [InlineData("--default-ring-color: currentcolor;", "ring-2", "ring-2")]
    [InlineData("--default-ring-color: rgb(255 0 0 / 50%);", "ring", "ring ring-[rgb(255_0_0/50%)]")]
    [InlineData("--default-ring-color: redd;", "ring-2 ring-red-500", "ring-2 ring-red-500")]
    [InlineData("--default-ring-color: redd;", "inset-ring shadow-md", "inset-ring shadow-md")]
    [InlineData("--default-ring-width: initial; --default-ring-color: initial;", "ring", "ring")]
    [InlineData("--default-ring-width: 3px; --default-ring-*: initial;", "ring", "ring")]
    [InlineData("--default-*: initial;", "ring", "ring")]
    [InlineData("--default-ring-width: 3px;", "hover:ring", "")]
    public void Rings(string theme, string classes, string same)
    {
        var expected = With<Border>(same).BoxShadow;

        Tw.SetTheme(_application, theme);

        Assert.Equal(expected, With<Border>(classes).BoxShadow);
    }

    [Theory]
    [InlineData(Drop, "drop-shadow-card", "drop-shadow-[0_1px_2px_red]")]
    [InlineData(Drop, "drop-shadow-card filter-none", "filter-none")]
    [InlineData(Drop, "drop-shadow-card/50", "drop-shadow-[0_1px_2px_red]/50")]
    [InlineData(Drop, "drop-shadow-card drop-shadow-lime-500", "drop-shadow-[0_1px_2px] drop-shadow-lime-500")]
    [InlineData(Drop, "drop-shadow-md", "drop-shadow-[0_9px_red]")]
    [InlineData(Drop, "drop-shadow-lg", "drop-shadow-lg")]
    [InlineData(Drop, "drop-shadow-e", "drop-shadow-[0_1px_2px_red]")]
    [InlineData(Drop, "drop-shadow-e/50 drop-shadow-lime-500", "drop-shadow-[0_1px_2px_red]")]
    [InlineData(Drop, "drop-shadow-card drop-shadow-red-500", "drop-shadow-[0_5px_blue]")]
    [InlineData(Drop, "drop-shadow-none", "")]
    [InlineData(Drop, "drop-shadow-two", "")]
    [InlineData(Drop, "drop-shadow-i", "")]
    [InlineData(Drop, "drop-shadow-n", "")]
    [InlineData("--drop-shadow-*: initial;", "drop-shadow-md", "")]
    [InlineData(OfText, "text-shadow-card", "text-shadow-[0_1px_2px_red]")]
    [InlineData(OfText, "text-shadow-card/50", "text-shadow-[0_1px_2px_red]/50")]
    [InlineData(OfText, "text-shadow-card text-shadow-lime-500", "text-shadow-[0_1px_2px] text-shadow-lime-500")]
    [InlineData(OfText, "text-shadow-two", "text-shadow-[0_1px_red,0_2px_blue]")]
    [InlineData(OfText, "text-shadow-md", "text-shadow-[0_9px_red]")]
    [InlineData(OfText, "text-shadow-card text-shadow-lg", "text-shadow-lg")]
    [InlineData(OfText, "text-shadow-lg text-shadow-card", "text-shadow-lg")]
    [InlineData(OfText, "text-shadow-lg text-shadow-n", "")]
    [InlineData(OfText, "text-shadow-lg/50 text-shadow-n", "")]
    [InlineData(OfText, "text-shadow-n/50", "")]
    [InlineData(OfText, "text-shadow-(--text-shadow-n)", "")]
    [InlineData(OfText, "text-shadow-s", "")]
    [InlineData(OfText, "text-shadow-red-500", "text-shadow-[0_5px_blue]")]
    [InlineData(OfText, "text-shadow-x", "text-shadow-[0_2px_red]")]
    [InlineData("--text-shadow-*: initial;", "text-shadow-md", "")]
    public void Effects(string theme, string classes, string same)
    {
        var expected = EffectOf(same);

        Tw.SetTheme(_application, theme);

        Assert.Equal(expected, EffectOf(classes));
    }

    [Fact]
    public void Shadows_Follow_A_New_Theme()
    {
        var border = With<Border>("shadow-md ring");
        var before = border.BoxShadow;

        Tw.SetTheme(_application, "--shadow-md: 0 9px red; --default-ring-width: 5px; --default-ring-color: lime;");
        Assert.Equal(2, border.BoxShadow.Count);
        Assert.Equal((9, Avalonia.Media.Colors.Red), (border.BoxShadow[0].OffsetY, border.BoxShadow[0].Color));
        Assert.Equal((5, Avalonia.Media.Colors.Lime), (border.BoxShadow[1].Spread, border.BoxShadow[1].Color));

        Tw.SetTheme(_application, null);
        Assert.Equal(before, border.BoxShadow);
    }

    [Fact]
    public void Children_Inherit_The_Color()
    {
        Tw.SetTheme(_application, Card);
        var child = new Border();
        var parent = new Border { Child = child };
        Tw.SetClass(parent, "shadow-card shadow-lime-500");
        Tw.SetClass(child, "shadow-card shadow-inherit");

        Assert.Equal(parent.BoxShadow, child.BoxShadow);
    }
}
