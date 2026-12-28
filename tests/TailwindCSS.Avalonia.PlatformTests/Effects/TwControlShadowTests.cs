using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia.PlatformTests.Effects;

/// <summary>
/// Shadows and rings on controls that have no BoxShadow of their own, but a part in their template that can show one.
/// </summary>
public class TwControlShadowTests
{
    private static void Show(Control control, string classes, Action<Control> test)
    {
        HeadlessPlatformFixture.UseTheme();

        Tw.SetClass(control, classes);
        var window = LayoutWindow.Show(new StackPanel { Children = { control } });

        try
        {
            test(control
                .GetVisualDescendants()
                .OfType<Control>()
                .First(part => part.Name is "PART_ContentPresenter" or "PART_BorderElement" && part.TemplatedParent == control));
        }
        finally
        {
            window.Close();
        }
    }

    private static BoxShadows ShadowOf(Control part) =>
        part is ContentPresenter presenter ? presenter.BoxShadow : ((Border)part).BoxShadow;

    private static BoxShadows ShadowOfBorder(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);
        return border.BoxShadow;
    }

    private static void Set(StyledElement element, string pseudoClass, bool on)
    {
        ((IPseudoClasses)element.Classes).Set(pseudoClass, on);
        Dispatcher.UIThread.RunJobs();
    }

    [Theory]
    [InlineData(typeof(Button))]
    [InlineData(typeof(ToggleButton))]
    [InlineData(typeof(ListBoxItem))]
    [InlineData(typeof(TextBox))]
    public void The_Part_Shows_The_Shadow_And_Nothing_Cuts_It_Off(Type type) => HeadlessPlatformFixture.Run(() =>
    {
        var control = (Control)Activator.CreateInstance(type)!;

        static bool[] ClipsAround(Control part, Control control) =>
            [.. part.GetVisualAncestors().TakeWhile(ancestor => ancestor != control).Select(static ancestor => ancestor.ClipToBounds)];

        bool[] themed = [];
        var plain = (Control)Activator.CreateInstance(type)!;
        Show(plain, "p-4", part => themed = ClipsAround(part, plain));

        Show(control, "shadow-lg ring-2 ring-red-500", part =>
        {
            Assert.Equal(ShadowOfBorder("shadow-lg ring-2 ring-red-500"), ShadowOf(part));
            Assert.All(
                part.GetVisualAncestors().TakeWhile(ancestor => ancestor != control.GetVisualParent()),
                static ancestor => Assert.False(ancestor.ClipToBounds));

            Tw.SetClass(control, "p-4");

            Assert.Equal(default, ShadowOf(part));
            Assert.True(control.ClipToBounds);
            Assert.Equal(themed, ClipsAround(part, control));
        });
    });

    [Fact]
    public void A_Variant_Changes_The_Shadow() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button();

        Show(button, "shadow-sm hover:shadow-lg", part =>
        {
            Assert.Equal(ShadowOfBorder("shadow-sm"), ShadowOf(part));

            Set(button, ":pointerover", true);
            Assert.Equal(ShadowOfBorder("shadow-lg"), ShadowOf(part));

            Set(button, ":pointerover", false);
            Assert.Equal(ShadowOfBorder("shadow-sm"), ShadowOf(part));
        });
    });

    [Fact]
    public void A_Disabled_Control_Keeps_Its_Shadow() => HeadlessPlatformFixture.Run(() =>
        Show(new Button { IsEnabled = false }, "shadow-lg", part => Assert.Equal(ShadowOfBorder("shadow-lg"), ShadowOf(part))));

    [Fact]
    public void Overflow_Hidden_Still_Clips() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button();
        Show(button, "shadow-lg overflow-hidden", _ => Assert.True(button.ClipToBounds));
    });

    // Its part with the usual name is only the text next to the box.
    [Fact]
    public void A_CheckBox_Has_No_Shadow() => HeadlessPlatformFixture.Run(() =>
        Show(new CheckBox(), "shadow-lg", part => Assert.Equal(default, ShadowOf(part))));
}
