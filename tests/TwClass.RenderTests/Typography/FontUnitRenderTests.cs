using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Threading;

namespace TwClass.RenderTests.Typography;

/// <summary>
/// Lengths in ch, ex, cap, ic and lh. The sizes are those that a browser has with the same font files and the CSS of Tailwind.
/// </summary>
public class FontUnitRenderTests
{
    private const string Fonts = "avares://TwClass.RenderTests/Assets/Fonts";

    private const string Mono = $"font-[{Fonts}#IBM_Plex_Mono]";

    private static void Run(string? classes, double lineHeight, Func<Control> create, Action<Window, Control> test) => RenderPlatformFixture.Run(() =>
    {
        var element = create();
        Tw.SetClass(element, classes?.Replace("mono", Mono, StringComparison.Ordinal));
        var parent = new Border { Width = 900, Child = element };
        TextElement.SetFontFamily(parent, new FontFamily(Fonts + "#Archivo"));
        TextElement.SetFontSize(parent, 20);
        TextBlock.SetLineHeight(parent, lineHeight);
        var window = new Window { Content = parent, Width = 1000, Height = 1000 };
        window.Show();

        try
        {
            Settle(window);
            test(window, element);
        }
        finally
        {
            window.Close();
        }
    });

    private static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static TextBlock Text() => new() { Text = "a" };

    [Theory]
    [InlineData("w-[10ch] h-[10ex]", 114.594, 105.188)]
    [InlineData("w-[10CH] h-[10Ex]", 114.594, 105.188)]
    [InlineData("w-[10cap] h-[10ic]", 137.188, 200)]
    [InlineData("font-bold w-[10ch] h-[10cap]", 119, 137.188)]
    [InlineData("w-[10ch] font-bold h-[10cap]", 119, 137.188)]
    [InlineData("mono w-[10ch] h-[10ex]", 120, 103.188)]
    [InlineData("mono w-[10cap] h-[10lh]", 139.594, 300)]
    [InlineData("w-[10lh] h-[1lh]", 300, 30)]
    [InlineData("text-[2ch] w-[10ch] h-[1lh]", 131.328, 30)]
    [InlineData("text-[2lh] mono w-[10ch] h-[1lh]", 360, 30)]
    [InlineData("leading-[2ch] w-[1ch] h-[1lh]", 11.459, 22.918)]
    [InlineData("leading-[2lh] w-[1ch] h-[1lh]", 11.459, 60)]
    [InlineData("text-[2ex]/[2lh] w-[10lh] h-[1lh]", 600, 60)]
    [InlineData("text-[2ex]/[2ch] w-[10lh] h-[1lh]", 241.1, 24.11)]
    [InlineData("text-[30px] w-[10ch] h-[2lh]", 171.891, 60)]
    [InlineData("text-sm w-[10lh] h-[1lh]", 200, 20)]
    [InlineData("w-[10lh] h-[1lh] text-sm", 200, 20)]
    [InlineData("w-[calc(10ch+2px)] h-[calc(1lh+1ex)]", 116.594, 40.516)]
    [InlineData("leading-[1.5] w-[10lh] h-[calc(2lh-10px)]", 300, 50)]
    [InlineData("w-[calc(100%-10ch)] h-[max(1lh,10px)]", 785, 30)]
    public void Size(string classes, double width, double height) => Run(classes, 30, Text, (_, element) =>
    {
        Assert.Equal(width, element.Width, 0.1);
        Assert.Equal(height, element.Height, 0.1);
    });

    [Theory]
    [InlineData("text-[2ch]", 22.92)]
    [InlineData("text-[2ex]", 21.04)]
    [InlineData("text-[2cap]", 27.44)]
    [InlineData("text-[2ic]", 40)]
    [InlineData("text-[2lh]", 60)]
    [InlineData("mono text-[2ch] font-bold", 22.92)]
    [InlineData("text-[calc(1ch+2px)]", 13.46)]
    [InlineData("text-[length:2ch]", 22.92)]
    public void Font_Size_Follows_The_Font_Of_The_Parent(string classes, double expected) =>
        Run(classes, 30, Text, (_, element) => Assert.Equal(expected, ((TextBlock)element).FontSize, 0.01));

    // In CSS every element has a font and a line height, also one that only holds others.
    [Theory]
    [InlineData("text-lg w-[1ch] h-[1lh]", 10.313, 28)]
    [InlineData("text-lg w-[1ch] h-lh", 10.313, 28)]
    [InlineData("font-bold w-[10ch] h-[10cap]", 119, 137.188)]
    [InlineData("mono w-[10ch] h-[10ex]", 120, 103.188)]
    [InlineData("text-[30px] leading-[2] w-[10ch] h-[1lh]", 171.891, 60)]
    [InlineData("leading-[2lh] w-[1ch] h-[1lh]", 11.459, 60)]
    [InlineData("text-[2ex]/[2ch] w-[10lh] h-lh", 241.1, 24.11)]
    [InlineData("w-[10lh] h-[1lh]", 300, 30)]
    public void Size_Of_A_Border(string classes, double width, double height) => Run(classes, 30, static () => new Border(), (_, element) =>
    {
        Assert.Equal(width, element.Width, 0.1);
        Assert.Equal(height, element.Height, 0.1);
    });

    // Without a line height, a line is as high as the font asks for, which a browser rounds.
    [Theory]
    [InlineData("h-[1lh]", 22)]
    [InlineData("h-[1lh] text-[30px]", 32)]
    [InlineData("h-[2lh] text-[1lh]", 48)]
    [InlineData("h-lh", 22)]
    [InlineData("h-lh leading-[normal]", 22)]
    public void Line_Without_A_Line_Height(string classes, double expected) =>
        Run(classes, double.NaN, Text, (_, element) => Assert.Equal(expected, element.Height, 0.7));

    [Fact]
    public void Every_Class_With_A_Length_Takes_Them() => Run(
        "p-[1ch] -m-[1ch] rounded-[1ch] border-[1ex]",
        30,
        static () => new Border(),
        (_, element) =>
        {
            var border = (Border)element;
            Assert.Equal(11.459, border.Padding.Left, 0.01);
            Assert.Equal(-11.459, border.Margin.Left, 0.01);
            Assert.Equal(11.459, border.CornerRadius.TopLeft, 0.01);
            Assert.Equal(10.519, border.BorderThickness.Top, 0.01);
        });

    [Fact]
    public void Letter_Spacing_Takes_Them() => Run("tracking-[1ch]", 30, Text, static (_, element) =>
        Assert.Equal(11.459, ((TextBlock)element).LetterSpacing, 0.01));

    // Only a font size and a line height look at the line height of the parent.
    [Theory]
    [InlineData("leading-[40px] text-shadow-[0_1lh_0_red]", 40)]
    [InlineData("leading-[40px] text-shadow-[0_calc(1lh+2px)_0_red]", 42)]
    [InlineData("text-shadow-[0_1lh_0_red]", 30)]
    public void Text_Shadow_Takes_The_Line_Height_Of_The_Element(string classes, double expected) => Run(classes, 30, Text, (_, element) =>
        Assert.Equal(expected, Assert.IsType<DropShadowEffect>(element.Effect).OffsetY));

    [Fact]
    public void Sizes_Follow_The_Font() => Run("w-[10ch] h-[1lh] p-[1ex]", 30, Text, (window, element) =>
    {
        var parent = (Border)element.Parent!;
        TextElement.SetFontWeight(parent, FontWeight.Bold);
        TextBlock.SetLineHeight(parent, 40);
        Settle(window);
        Assert.Equal((119, 40), (element.Width, element.Height));

        TextElement.SetFontFamily(parent, new FontFamily(Fonts + "#IBM Plex Mono"));
        TextElement.SetFontSize(parent, 40);
        Settle(window);
        Assert.Equal(240, element.Width, 0.1);
        Assert.Equal(20.638, ((TextBlock)element).Padding.Left, 0.01);

        // A value of the application wins over a class, also for the size that follows from it.
        ((TextBlock)element).FontSize = 10;
        Settle(window);
        Assert.Equal(60, element.Width, 0.1);

        Tw.SetClass(element, null);
        Assert.Equal((double.NaN, double.NaN), (element.Width, element.Height));
    });

    [Fact]
    public void First_Size_Does_Not_Animate() => Run("transition-all duration-1000 font-bold text-[30px] w-[10ch] leading-10 h-[1lh]", 30, Text, (_, element) =>
    {
        Assert.Equal(178.5, element.Width, 0.1);
        Assert.Equal(40, element.Height);
        Assert.NotEmpty(element.GetValue(Animatable.TransitionsProperty)!);
    });

    [Theory]
    [InlineData("w-page h-4", 114.594, 16)]
    [InlineData("max-w-prose w-prose h-4", 230.188, 16)]
    [InlineData("w-(--my-size) h-[calc(var(--my-size)*2)]", 11.459, 22.919)]
    [InlineData("text-page w-[10ch] h-[1lh]", 178.5, 60)]
    public void Theme_Can_Have_Them(string classes, double width, double height)
    {
        try
        {
            RenderPlatformFixture.Run(() => Tw.SetTheme(Application.Current!, "--spacing-page: 10ch; --container-prose: calc(20ch + 1px); --my-size: 1ch; --text-page: 30px; --text-page--line-height: 2lh; --text-page--font-weight: 700;"));

            foreach (var create in new Func<Control>[] { Text, static () => new Border() })
            {
                Run(classes, 30, create, (_, element) =>
                {
                    Assert.Equal(width, element.Width, 0.1);
                    Assert.Equal(height, element.Height, 0.1);
                });
            }
        }
        finally
        {
            RenderPlatformFixture.Run(() => Tw.SetTheme(Application.Current!, null));
        }
    }
}
