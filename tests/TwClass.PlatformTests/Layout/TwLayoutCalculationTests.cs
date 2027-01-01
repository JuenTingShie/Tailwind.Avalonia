using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace TwClass.PlatformTests.Layout;

/// <summary>
/// Calculations with a percentage and lengths in units of the window or a container. The sizes are those that a browser has
/// with the CSS of Tailwind.
/// </summary>
public class TwLayoutCalculationTests
{
    private const string Theme = "--spacing-page: calc(100% - 2rem); --my-part: calc(100% - 1rem); --my-view: 10vw; --radius-view: 2vw; --text-view: clamp(1rem, 5vw, 3rem); --my-line: 1.5; --leading-tight: 1.25;";

    private static Border Item(string classes)
    {
        var item = new Border { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        Tw.SetClass(item, classes);
        return item;
    }

    private static Window Show(Control content, double width = 1000, double height = 800)
    {
        var window = new Window { Content = content, Width = width, Height = height };
        window.Show();
        Settle(window);
        return window;
    }

    // A size that depends on the layout is written after a layout pass and used in the next one.
    private static void Settle(Window window)
    {
        for (var pass = 0; pass < 3; pass++)
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static void RunWithTheme(Action test) => HeadlessPlatformFixture.Run(() =>
    {
        Tw.SetTheme(Application.Current!, Theme);

        try
        {
            test();
        }
        finally
        {
            Tw.SetTheme(Application.Current!, null);
        }
    });

    private static void ShowIn(Control parent, Action<Window> test)
    {
        var window = Show(parent);

        try
        {
            test(window);
        }
        finally
        {
            window.Close();
        }
    }

    [Theory]
    [InlineData("w-[calc(100%-2rem)] h-[calc(50%-10px)]", 368, 90)]
    [InlineData("w-[min(100%,20rem)] h-[max(10%,50px)]", 320, 50)]
    [InlineData("w-[clamp(100px,50%,150px)] h-4", 150, 16)]
    [InlineData("w-[calc(50%-300px)] h-4", 0, 16)]
    [InlineData("w-[length:calc(100%-2rem)] h-4", 368, 16)]
    [InlineData("w-[calc(100vw-1rem)] h-[calc(100dvh-(--spacing(6)))]", 984, 776)]
    [InlineData("w-[calc(50vmin+1px)] h-[10vmax]", 401, 100)]
    [InlineData("w-[10vi] h-[10vb]", 100, 80)]
    [InlineData("w-[10svi] h-[10lvb]", 100, 80)]
    [InlineData("w-[calc(100vw/3)] h-[20dvmin]", 333, 160)]
    [InlineData("size-[calc(50%+10px)]", 210, 110)]
    [InlineData("inline-[calc(50%+10px)] block-[calc(50%+10px)]", 210, 110)]
    [InlineData("min-w-[calc(50%+10px)] w-4 min-h-[calc(50%+10px)] h-4", 210, 110)]
    [InlineData("max-w-[calc(50%+10px)] w-96 max-h-[calc(50%+10px)] h-96", 210, 110)]
    [InlineData("w-[calc(50%+10vw)] h-[calc(1em+10vh)]", 300, 100)]
    [InlineData("w-[10cqmin] h-[10cqmax]", 80, 100)]
    [InlineData("w-page h-4", 368, 16)]
    [InlineData("w-(--my-part) h-4", 384, 16)]
    [InlineData("w-[calc(var(--my-part)/2)] h-(--my-view)", 192, 100)]
    [InlineData("h-20 aspect-[2/1]", 160, 80)]
    [InlineData("w-[calc(50%-40px)] aspect-[2/1]", 160, 80)]
    public void Size(string classes, double width, double height) => RunWithTheme(() =>
    {
        var item = Item(classes);
        TextElement.SetFontSize(item, 20);

        ShowIn(new Border { Width = 400, Height = 200, Child = item }, _ => Assert.Equal(new Size(width, height), item.Bounds.Size));
    });

    [Theory]
    [InlineData("h-[calc(50%+10px)]")]
    [InlineData("min-h-[calc(50%+10px)]")]
    [InlineData("max-h-[calc(50%+10px)]")]
    [InlineData("h-[min(50%,10px)]")]
    public void Height_Without_A_Height_Around_It_Is_That_Of_The_Content(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item(classes);
        item.Child = new Border { Width = 30, Height = 30 };
        var scroller = new ScrollViewer { Content = new Grid { RowDefinitions = new RowDefinitions("Auto"), Children = { item } } };

        ShowIn(scroller, _ => Assert.Equal(30, item.Bounds.Height));
    });

    [Theory]
    [InlineData("p-[calc(10%+1px)]", 41)]
    [InlineData("p-[calc(10%-50px)]", 0)]
    [InlineData("p-[2vw]", 20)]
    [InlineData("p-[min(10%,30px)]", 30)]
    [InlineData("p-[2cqi]", 20)]
    [InlineData("p-[-1e400vw]", 0)]
    [InlineData("p-[1e400vw]", 33554400)]
    [InlineData("p-page", 368)]
    public void Padding(string classes, double expected) => RunWithTheme(() =>
    {
        var item = Item(classes);

        ShowIn(new Border { Width = 400, Height = 200, Child = item }, _ => Assert.Equal(new Thickness(expected), item.Padding));
    });

    [Theory]
    [InlineData("m-[calc(10%-50px)]", -10)]
    [InlineData("-m-[calc(10%-50px)]", 10)]
    [InlineData("m-[1vh]", 8)]
    [InlineData("-m-[1vh]", -8)]
    [InlineData("-m-(--my-view)", -100)]
    public void Margin(string classes, double expected) => RunWithTheme(() =>
    {
        var item = Item(classes);

        ShowIn(new Border { Width = 400, Height = 200, Child = item }, _ => Assert.Equal(new Thickness(expected), item.Margin));
    });

    [Theory]
    [InlineData("rounded-[calc(50%-4px)]", 36)]
    [InlineData("rounded-[2vw]", 20)]
    [InlineData("rounded-[calc(10%-50px)]", 0)]
    [InlineData("rounded-view", 20)]
    public void Radius(string classes, double expected) => RunWithTheme(() =>
    {
        var item = Item("w-20 h-20 " + classes);

        ShowIn(new Border { Width = 400, Height = 200, Child = item }, _ => Assert.Equal(new CornerRadius(expected), item.CornerRadius));
    });

    [Theory]
    [InlineData("translate-[calc(50%-10px)]", 70, 30)]
    [InlineData("-translate-x-[calc(50%-10px)] translate-y-[1vw]", -70, 10)]
    [InlineData("transform-[translate(1vw,1vh)]", 10, 8)]
    [InlineData("translate-x-[min(50%,10px)]", 10, 0)]
    public void Translation(string classes, double x, double y) => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-40 h-20 " + classes);

        ShowIn(new Border { Width = 400, Height = 200, Child = item }, _ =>
            Assert.Equal(Matrix.CreateTranslation(x, y), item.RenderTransform!.Value));
    });

    [Theory]
    [InlineData("text-[calc(100%+2px)]", 22, double.NaN)]
    [InlineData("text-[clamp(1rem,5vw,3rem)]", 48, double.NaN)]
    [InlineData("text-view", 48, double.NaN)]
    [InlineData("text-[5vw]/[calc(100%+2px)]", 50, 52)]
    [InlineData("text-sm/[calc(100%+2px)]", 14, 16)]
    [InlineData("text-[clamp(1rem,5vw,3rem)]/(--my-line)", 48, 72)]
    [InlineData("text-[calc(1rem+2px)]/(--my-line)", 18, 27)]
    [InlineData("text-[calc(1em+2px)]/(--my-line)", 22, 33)]
    [InlineData("text-[5vw]/(--my-line)", 50, 75)]
    [InlineData("text-[1in]/(--my-line)", 96, 144)]
    [InlineData("text-view/(--my-line)", 48, 72)]
    [InlineData("text-view/tight", 48, 60)]
    [InlineData("leading-[calc(100%+2px)] text-[30px]", 30, 32)]
    [InlineData("text-[5vw] leading-[calc(1em+1vw)]", 50, 60)]
    public void Font_Size_And_Line_Height(string classes, double fontSize, double lineHeight) => RunWithTheme(() =>
    {
        var text = new TextBlock { Text = "a" };
        Tw.SetClass(text, classes);
        var parent = new Border { Width = 400, Child = text };
        TextElement.SetFontSize(parent, 20);

        ShowIn(parent, _ => Assert.Equal((fontSize, lineHeight), (text.FontSize, text.LineHeight)));
    });

    [Fact]
    public void Em_Follows_A_Font_Size_Of_The_Window() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Text = "a" };
        Tw.SetClass(text, "p-[1em] tracking-[1vw] text-[2vw]");

        ShowIn(text, window =>
        {
            Assert.Equal((20, new Thickness(20), 10), (text.FontSize, text.Padding, text.LetterSpacing));

            window.Width = 500;
            Settle(window);
            Assert.Equal((10, new Thickness(10), 5), (text.FontSize, text.Padding, text.LetterSpacing));
        });
    });

    [Theory]
    [InlineData("left-[calc(5%-2px)] top-[calc(50%+1px)]", 18, 101)]
    [InlineData("-left-[calc(50%-10px)]", -190, 0)]
    [InlineData("right-[10vw] bottom-[min(50%,20px)]", 260, 140)]
    public void Position(string classes, double x, double y)
    {
        foreach (var classesOfChild in new[] { classes, "absolute " + classes })
        {
            HeadlessPlatformFixture.Run(() =>
            {
                var item = Item("w-10 h-10 " + classesOfChild);
                var parent = classesOfChild == classes ? new Canvas() : new Panel();
                (parent.Width, parent.Height) = (400, 200);
                parent.Children.Add(item);

                ShowIn(parent, _ => Assert.Equal(new Point(x, y), item.Bounds.Position));
            });
        }
    }

    [Theory]
    [InlineData("basis-[calc(50%-1rem)] shrink-0", false, 184)]
    [InlineData("flex-[0_0_calc(50%-1rem)]", false, 184)]
    [InlineData("basis-[calc(50%-1rem)] shrink-0", true, 84)]
    [InlineData("basis-[10vw] shrink-0", false, 100)]
    public void Flex_Basis(string classes, bool isColumn, double expected) => HeadlessPlatformFixture.Run(() =>
    {
        var item = new Border();
        Tw.SetClass(item, classes);
        var panel = new FlexPanel { Width = 400, Height = 200, Direction = isColumn ? FlexDirection.Column : FlexDirection.Row, Children = { item } };

        ShowIn(panel, _ => Assert.Equal(expected, isColumn ? item.Bounds.Height : item.Bounds.Width));
    });

    [Fact]
    public void Flex_Basis_Without_A_Size_Is_That_Of_The_Content() => HeadlessPlatformFixture.Run(() =>
    {
        foreach (var classes in new[] { "basis-[calc(50%-1rem)]", "flex-[0_0_calc(50%-1rem)]" })
        {
            var item = new Border { Child = new Border { Height = 30 } };
            Tw.SetClass(item, classes);
            var panel = new FlexPanel { Direction = FlexDirection.Column, Children = { item } };

            ShowIn(new StackPanel { Children = { panel } }, _ => Assert.Equal(30, item.Bounds.Height));
        }
    });

    [Theory]
    [InlineData("grid-cols-[calc(50%-1rem)_1fr]", new[] { 184.0, 216 })]
    [InlineData("grid-cols-[minmax(calc(10%+1px),1fr)_calc(100%-20px)]", new[] { 41.0, 380 })]
    [InlineData("grid-cols-[min(50%,30px)_1fr]", new[] { 30.0, 370 })]
    [InlineData("grid-cols-[10vw_1fr]", new[] { 100.0, 300 })]
    [InlineData("grid-cols-[calc(10%-50px)_1fr]", new[] { 0.0, 400 })]
    public void Grid_Tracks(string classes, double[] expected) => HeadlessPlatformFixture.Run(() =>
    {
        var grid = new Grid { Width = 400, Children = { new Border(), new Border() } };
        Tw.SetClass(grid, classes);

        ShowIn(grid, _ => Assert.Equal(expected, grid.ColumnDefinitions.Select(static column => column.ActualWidth)));
    });

    [Theory]
    [InlineData("indent-[calc(10%-5px)]", 35)]
    [InlineData("-indent-[calc(10%-5px)]", -35)]
    public void Indent(string classes, double expected) => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Text = "a" };
        var same = new TextBlock { Text = "a" };
        Tw.SetClass(text, classes);
        Tw.SetClass(same, FormattableString.Invariant($"indent-[{expected}px]"));

        ShowIn(new StackPanel { Width = 400, Children = { text, same } }, _ => Assert.Equal(ClassResult.Describe(same), ClassResult.Describe(text)));
    });

    [Theory]
    [InlineData("w-[calc(50cqw+1px)] h-[10cqmin]", 201, 20)]
    [InlineData("w-[10cqmax] h-[calc(100cqh-10px)]", 40, 190)]
    public void Container(string classes, double width, double height) => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item(classes);
        var container = new Border { Width = 400, Height = 200, Child = item };
        Tw.SetClass(container, "@container-size");

        ShowIn(container, window =>
        {
            Assert.Equal(new Size(width, height), item.Bounds.Size);
        });
    });

    [Theory]
    [InlineData("gap-[1vw] space-x-[1vw] border-[1vw] outline-[1vw] ring-[1vw] shadow-[0_0_1vw_red] blur-[1vh] tab-[1vw]", "gap-[10px] space-x-[10px] border-[10px] outline-[10px] ring-[10px] shadow-[0_0_10px_red] blur-[8px] tab-[10px]")]
    [InlineData("bg-linear-[90deg,red_1vw,blue] scroll-m-[1vw] scroll-p-[1vw]", "bg-linear-[90deg,red_10px,blue] scroll-m-[10px] scroll-p-[10px]")]
    [InlineData("text-red-500 underline decoration-[1vw] underline-offset-[1vw]", "text-red-500 underline decoration-[10px] underline-offset-[10px]")]
    public void Every_Length_Can_Be_A_Part_Of_The_Window(string classes, string expected) => HeadlessPlatformFixture.Run(() =>
    {
        foreach (var create in new Func<Control>[] { static () => new Border(), static () => new TextBlock(), static () => new StackPanel { Orientation = Orientation.Horizontal, Children = { new Border(), new Border() } } })
        {
            var (one, two) = (create(), create());
            Tw.SetClass(one, classes);
            Tw.SetClass(two, expected);

            ShowIn(new Panel { Children = { one, two } }, _ => Assert.Equal(ClassResult.Describe(two), ClassResult.Describe(one)));
        }
    });

    [Fact]
    public void Sizes_Follow_The_Window_And_The_Parent() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-[calc(100%-10px)] h-[calc(10vh+1px)] p-[1vw] ml-[calc(1%+1px)]");

        ShowIn(new Border { Child = item }, window =>
        {
            Assert.Equal((990, 81, new Thickness(10), 11), (item.Width, item.Height, item.Padding, item.Margin.Left));

            (window.Width, window.Height) = (500, 400);
            Settle(window);
            Assert.Equal((490, 41, new Thickness(5), 6), (item.Width, item.Height, item.Padding, item.Margin.Left));
        });
    });

    [Fact]
    public void Removed_Class_Gives_The_Own_Values_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var item = new Border { Width = 50, Height = 60, Padding = new Thickness(3), CornerRadius = new CornerRadius(4) };
        Tw.SetClass(item, "w-[calc(100%-10px)] h-[10vmin] p-[1vw] rounded-[calc(10%+1px)]");

        ShowIn(new Border { Width = 400, Height = 200, Child = item }, window =>
        {
            Assert.Equal((390, 80, new Thickness(10)), (item.Width, item.Height, item.Padding));

            Tw.SetClass(item, null);
            Settle(window);
            Assert.Equal((50, 60, new Thickness(3), new CornerRadius(4)), (item.Width, item.Height, item.Padding, item.CornerRadius));
        });
    });

    [Fact]
    public void Class_Is_Not_There_Without_A_Window() => HeadlessPlatformFixture.Run(() =>
    {
        var item = new Border { Padding = new Thickness(3) };
        Tw.SetClass(item, "p-[1vw] h-[10vmin]");
        Assert.Equal((new Thickness(3), double.NaN), (item.Padding, item.Height));

        ShowIn(item, _ => Assert.Equal((new Thickness(10), 80), (item.Padding, item.Height)));
    });

    [Fact]
    public void Percentage_Without_A_Limit_Is_Zero_For_Padding_And_Margin() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("p-[calc(10%+5px)] m-[calc(10%-5px)] rounded-[calc(10%+2px)]");

        ShowIn(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { item } }, _ =>
            Assert.Equal((new Thickness(5), new Thickness(-5)), (item.Padding, item.Margin)));
    });

    [Theory]
    [InlineData("--spacing: 1vw;", "p-2", 20)]
    [InlineData("--spacing: clamp(0.2rem, 0.5vw, 0.3rem);", "p-4", 19)]
    [InlineData("--spacing: calc(0.2rem + 0.1vw);", "p-2.5", 10)]
    [InlineData("--spacing: calc(0.2rem + 0.1vw);", "p-0", 0)]
    [InlineData("--spacing: calc(1% + 1px);", "p-2", 22)]
    [InlineData("--spacing-a: 1vw;", "p-a", 10)]
    [InlineData("--padding-a: calc(1vw + 1px);", "p-a", 11)]
    [InlineData("--my-a: 1vw;", "p-[calc(var(--my-a)*3)]", 30)]
    public void Theme_Can_Have_Parts_Of_The_Window(string theme, string classes, double expected) => HeadlessPlatformFixture.Run(() =>
    {
        Tw.SetTheme(Application.Current!, theme);

        try
        {
            var item = Item(classes);
            ShowIn(item, _ => Assert.Equal(new Thickness(expected), item.Padding));
        }
        finally
        {
            Tw.SetTheme(Application.Current!, null);
        }
    });

    [Fact]
    public void Another_Size_Of_The_Window_Does_Not_Animate() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("transition-all duration-1000 w-[calc(100%-10px)] p-[1vw] opacity-50");

        ShowIn(new Border { Child = item }, window =>
        {
            Assert.Equal((990, new Thickness(10)), (item.Width, item.Padding));

            window.Width = 500;
            Settle(window);
            Assert.Equal((490, new Thickness(5)), (item.Width, item.Padding));
            Assert.NotEmpty(item.GetValue(Animatable.TransitionsProperty)!);
        });
    });

    [Fact]
    public void Variant_And_Later_Class_Replace_A_Calculation() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-[calc(100%-10px)] p-[1vw] md:p-[2vw] max-md:w-[calc(50%-10px)] h-[10vmin] h-4!");

        ShowIn(new Border { Child = item }, window =>
        {
            Assert.Equal((990, 16, new Thickness(20)), (item.Width, item.Height, item.Padding));

            window.Width = 500;
            Settle(window);
            Assert.Equal((240, 16, new Thickness(5)), (item.Width, item.Height, item.Padding));
        });
    });

    [Theory]
    [InlineData("basis-[calc(50%-4px)]")]
    [InlineData("basis-[calc(50%-4px)] shrink-0")]
    [InlineData("flex-[0_0_calc(50%-4px)]")]
    public void Layout_Comes_To_An_End_In_A_Flex_Item_That_Shrinks(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var item = new Border { Height = 10 };
        Tw.SetClass(item, classes);
        var inner = new FlexPanel { Children = { item } };
        var outer = new FlexPanel { Width = 400, Children = { inner, new Border { Width = 320, Height = 10 } } };

        ShowIn(outer, window =>
        {
            Settle(window);
            Assert.InRange(item.Bounds.Width, 1, 196);
        });
    });

    // The size of each of these follows from its content, which must not end in a loop.
    [Theory]
    [InlineData("w-[calc(50%-4px)]")]
    [InlineData("h-[calc(50%-4px)]")]
    [InlineData("size-[calc(100%+4px)]")]
    [InlineData("p-[calc(10%+1px)]")]
    [InlineData("m-[calc(10%-50px)]")]
    [InlineData("basis-[calc(50%-4px)]")]
    [InlineData("max-w-[calc(50%-4px)] min-h-[calc(50%+4px)]")]
    [InlineData("text-[5cqw] p-[calc(1em+1%)]")]
    [InlineData("w-[10cqmin] h-[10cqmax]")]
    public void Layout_Comes_To_An_End_In_Every_Panel(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        Func<Control, Control>[] parents =
        [
            static child => new StackPanel { Children = { child } },
            static child => new StackPanel { Orientation = Orientation.Horizontal, Children = { child } },
            static child => new FlexPanel { Children = { child } },
            static child => new FlexPanel { Direction = FlexDirection.Column, Children = { child } },
            static child => new FlexPanel { Children = { new Border { Child = child } } },
            static child => new WrapPanel { Children = { child } },
            static child => new DockPanel { Children = { child } },
            static child => new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowDefinitions = new RowDefinitions("Auto,*"), Children = { child } },
            static child => new Canvas { Children = { child } },
            static child => new ScrollViewer { Content = child },
            static child => new Viewbox { Child = child },
            static child => new Button { Content = child },
        ];

        foreach (var parent in parents)
        {
            var layouts = 0;
            var item = Item(classes);
            item.Child = new TextBlock { Text = "Some text that can wrap", TextWrapping = TextWrapping.Wrap };
            var around = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = parent(item) };

            ShowIn(around, window =>
            {
                item.LayoutUpdated += (_, _) => layouts++;
                var size = item.Bounds.Size;
                item.InvalidateMeasure();
                Settle(window);
                Settle(window);
                Assert.Equal(size, item.Bounds.Size);
                Assert.True(layouts < 20, $"{around.Child!.GetType().Name} had {layouts} layouts.");
            });
        }
    });
}
