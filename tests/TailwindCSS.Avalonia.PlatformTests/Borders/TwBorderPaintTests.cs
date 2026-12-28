using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;

namespace TailwindCSS.Avalonia.PlatformTests.Borders;

/// <summary>
/// How border-dashed and colors for single sides work together with the rest of the element.
/// </summary>
public class TwBorderPaintTests
{
    private static T With<T>(T control, string classes)
        where T : Control
    {
        Tw.SetClass(control, classes);
        return control;
    }

    private static Rect AreaOf(Border border) => Assert.IsType<DrawingBrush>(border.BorderBrush).SourceRect.Rect;

    [Fact]
    public void The_Lines_Follow_The_Size() => HeadlessPlatformFixture.Run(() =>
    {
        var box = With(new Border(), "border-2 border-dashed border-red-500");
        var window = LayoutWindow.Show(box);
        Assert.Equal(new Rect(0, 0, 800, 600), AreaOf(box));

        window.Width = 400;
        LayoutWindow.Settle(window);
        Assert.Equal(new Rect(0, 0, 400, 600), AreaOf(box));
        window.Close();
    });

    [Fact]
    public void A_Variant_Can_Change_The_Style() => HeadlessPlatformFixture.Run(() =>
    {
        var box = With(new Border(), "border-2 border-red-500 md:border-dashed");
        var window = LayoutWindow.Show(box);
        Assert.IsType<DrawingBrush>(box.BorderBrush);

        window.Width = 400;
        LayoutWindow.Settle(window);
        Assert.Equal(Color.Parse("#fb2c36"), Assert.IsType<ISolidColorBrush>(box.BorderBrush, exactMatch: false).Color);
        window.Close();
    });

    [Fact]
    public void The_Color_Of_An_Earlier_Class_Is_Forgotten() => HeadlessPlatformFixture.Run(() =>
    {
        var box = With(new Border(), "border-2 border-red-500");
        Tw.SetClass(box, "border-2 border-dashed text-black");
        var dashed = Assert.IsType<DrawingBrush>(box.BorderBrush);

        Tw.SetClass(box, "border-2 border-dashed border-black");
        Assert.IsType<DrawingBrush>(box.BorderBrush);
        Assert.DoesNotContain(PensOf(dashed), pen => pen.Brush is ISolidColorBrush { Color: var color } && color == Color.Parse("#fb2c36"));

        Tw.SetClass(box, "border-2");
        Assert.Null(box.BorderBrush);
    });

    [Fact]
    public void Border_Inherit_Takes_Each_Side_From_The_Parent() => HeadlessPlatformFixture.Run(() =>
    {
        var child = With(new Border(), "border-2 border-inherit");
        var window = LayoutWindow.Show(With(new Border { Child = child }, "border-2 border-red-500 border-t-black p-4"));
        Assert.IsType<DrawingBrush>(child.BorderBrush);
        Assert.Equal(child.Bounds.Size, AreaOf(child).Size);

        Tw.SetClass(child, "border-2 border-b-inherit border-x-red-500 border-t-red-500");
        Assert.IsType<ISolidColorBrush>(child.BorderBrush, exactMatch: false);
        window.Close();
    });

    [Fact]
    public void Dividers_Take_A_Style() => HeadlessPlatformFixture.Run(() =>
    {
        var (first, last) = (new Border { Height = 20 }, new Border { Height = 20 });
        var panel = With(new StackPanel { Children = { first, last } }, "divide-y-2 divide-dotted");
        var window = LayoutWindow.Show(panel);
        Assert.Equal(new Rect(0, 18, 800, 2), AreaOf(first));
        Assert.Null(last.BorderBrush);

        Tw.SetClass(panel, "divide-y-2 divide-none");
        Assert.Equal(default, first.BorderThickness);

        Tw.SetClass(panel, "divide-y-2 divide-solid");
        Assert.Equal(new Thickness(0, 0, 0, 2), first.BorderThickness);
        Assert.IsType<ISolidColorBrush>(first.BorderBrush, exactMatch: false);
        window.Close();
    });

    [Theory]
    [InlineData("border-wavy")]
    [InlineData("border-t-dashed")]
    [InlineData("border-x-solid")]
    [InlineData("divide-hidden")]
    [InlineData("border-t-(--color)")]
    public void Ignores_What_Tailwind_Does_Not_Have(string classes) => HeadlessPlatformFixture.Run(() =>
        Assert.Null(With(new Border(), classes).BorderBrush));

    private static IEnumerable<IPen> PensOf(DrawingBrush brush) => DrawingsOf(brush).Select(static drawing => drawing.Pen).OfType<IPen>();

    private static IEnumerable<GeometryDrawing> DrawingsOf(DrawingBrush brush)
    {
        var open = new Stack<Drawing>([brush.Drawing!]);

        while (open.TryPop(out var drawing))
        {
            if (drawing is GeometryDrawing geometry)
            {
                yield return geometry;
            }

            foreach (var child in (drawing as DrawingGroup)?.Children ?? [])
            {
                open.Push(child);
            }
        }
    }

    private static bool HasColor(IBrush? border, IBrush? color) => DrawingsOf(Assert.IsType<DrawingBrush>(border))
        .Select(static drawing => drawing.Pen?.Brush ?? drawing.Brush)
        .Any(brush => brush == color || (brush is ISolidColorBrush actual && color is ISolidColorBrush expected && actual.Color == expected.Color));

    // The theme sets its color after the classes are there. A TextBox gets it with its template, a Border from a style.
    [Theory]
    [InlineData("border-2 border-l-red-500")]
    [InlineData("border-2 border-dashed")]
    [InlineData("border-2 sm:border-l-red-500")]
    [InlineData("border-2 border-l-red-500 transition")]
    public void Other_Sides_Have_The_Color_Of_The_Theme(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var plain = new TextBox();
        TemplatedControl[] controls = [With(new TextBox(), classes), With(new CheckBox { Background = Brushes.White }, classes)];
        var box = With(new Border(), classes);
        var panel = new StackPanel { Children = { plain, box } };
        panel.Children.AddRange(controls);
        panel.Styles.Add(new Style(static x => x.OfType<Border>()) { Setters = { new Setter(Border.BorderBrushProperty, Brushes.Lime) } });
        panel.Styles.Add(new Style(static x => x.OfType<CheckBox>()) { Setters = { new Setter(TemplatedControl.BorderBrushProperty, Brushes.Blue) } });
        var window = LayoutWindow.Show(panel);

        Assert.True(HasColor(controls[0].BorderBrush, plain.BorderBrush));
        Assert.True(HasColor(controls[1].BorderBrush, Brushes.Blue));
        Assert.True(HasColor(box.BorderBrush, Brushes.Lime));
        Assert.False(HasColor(box.BorderBrush, Brushes.Black));

        // Another theme has another color.
        window.RequestedThemeVariant = ThemeVariant.Dark;
        LayoutWindow.Settle(window);
        Assert.True(HasColor(controls[0].BorderBrush, plain.BorderBrush));

        Tw.SetClass(controls[0], null);
        Tw.SetClass(box, null);
        LayoutWindow.Settle(window);
        Assert.Equal(plain.BorderBrush, controls[0].BorderBrush);
        Assert.Equal(Brushes.Lime, box.BorderBrush);
        window.Close();
    });

    [Theory]
    [InlineData("border-2 border-l-red-500")]
    [InlineData("border-2 sm:border-dashed")]
    public void Other_Sides_Keep_The_Color_Of_The_Application(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var box = With(new Border { BorderBrush = Brushes.Lime }, classes);
        var panel = new StackPanel { Children = { box } };
        panel.Styles.Add(new Style(static x => x.OfType<Border>()) { Setters = { new Setter(Border.BorderBrushProperty, Brushes.Blue) } });
        var window = LayoutWindow.Show(panel);

        window.RequestedThemeVariant = ThemeVariant.Dark;
        panel.Children.Remove(box);
        panel.Children.Add(box);
        Tw.SetClass(box, classes + " rounded-lg");
        LayoutWindow.Settle(window);
        Assert.True(box.BorderBrush == Brushes.Lime || HasColor(box.BorderBrush, Brushes.Lime));
        window.Close();
    });
}
