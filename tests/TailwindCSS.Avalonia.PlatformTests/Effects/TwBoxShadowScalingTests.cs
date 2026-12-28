using Avalonia.Controls;
using Avalonia.Headless;

namespace TailwindCSS.Avalonia.PlatformTests.Effects;

public class TwBoxShadowScalingTests
{
    // shadow-xl moves its first layer down by 20px.
    private const string Classes = "shadow-xl";

    [Fact]
    public void Offset_Follows_The_Pixel_Density_Of_The_Window() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        Tw.SetClass(border, Classes);
        var window = new Window { Content = border };
        window.Show();
        Assert.Equal(20, border.BoxShadow[0].OffsetY);

        window.SetRenderScaling(3);
        Assert.Equal(60, border.BoxShadow[0].OffsetY);

        window.SetRenderScaling(1);
        Assert.Equal(20, border.BoxShadow[0].OffsetY);
        window.Close();
    });

    [Theory]
    [InlineData(Classes)]
    [InlineData("shadow-none dark:shadow-none shadow-xl")]
    public void Offset_Is_Set_When_The_Element_Joins_A_High_Density_Window(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var window = new Window();
        window.Show();
        window.SetRenderScaling(3);
        var border = new Border();
        Tw.SetClass(border, classes);

        window.Content = border;
        window.UpdateLayout();

        Assert.Equal(60, border.BoxShadow[0].OffsetY);
        window.Close();
    });

    [Fact]
    public void A_Change_Of_Pixel_Density_Does_Not_Animate() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        Tw.SetClass(border, "transition-shadow duration-1000 " + Classes);
        var window = new Window { Content = border };
        window.Show();

        window.SetRenderScaling(3);

        // An animated value would still be on its way.
        Assert.Equal(60, border.BoxShadow[0].OffsetY);
        Assert.NotEmpty(border.Transitions!);
        window.Close();
    });

    [Fact]
    public void An_Element_Outside_The_Window_No_Longer_Follows_It() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        Tw.SetClass(border, Classes);
        var window = new Window { Content = border };
        window.Show();
        window.Content = null;
        window.UpdateLayout();

        window.SetRenderScaling(3);

        Assert.Equal(20, border.BoxShadow[0].OffsetY);
        window.Close();
    });

    [Fact]
    public void Ring_Keeps_Its_Width() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        Tw.SetClass(border, "ring-2 " + Classes);
        var window = new Window { Content = border };
        window.Show();

        window.SetRenderScaling(3);

        Assert.Equal(60, border.BoxShadow[0].OffsetY);
        Assert.Equal(2, border.BoxShadow[^1].Spread);
        window.Close();
    });
}
