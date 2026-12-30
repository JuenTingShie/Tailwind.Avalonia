using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Media;
using TwClass.Colors;

namespace TwClass.Tests.Variants;

/// <summary>
/// Variants in front of any utility. Every test turns real pseudo-classes on and off, or moves real children, and
/// checks the value the control ends up with.
/// </summary>
public class TwVariantTests
{
    private const string Hover = ":pointerover";
    private const string Active = ":pressed";
    private const string Focus = ":focus";
    private const string FocusVisible = ":focus-visible";
    private const string Checked = ":checked";
    private const string Disabled = ":disabled";

    private static void Set(StyledElement element, string pseudoClass, bool on = true) =>
        ((IPseudoClasses)element.Classes).Set(pseudoClass, on);

    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static Color Named(string name)
    {
        Assert.True(TailwindColorPalette.TryGetColor(name, out var color));
        return color;
    }

    /// <summary>
    /// One class per utility family with a control that supports it and the property it changes.
    /// </summary>
    public static TheoryData<string, Type, string> Families => new()
    {
        { "m-4", typeof(Border), "Margin" },
        { "-mt-2", typeof(Border), "Margin" },
        { "p-4", typeof(Border), "Padding" },
        { "ps-4", typeof(Border), "Padding" },
        { "border-2", typeof(Border), "BorderThickness" },
        { "border-sky-500", typeof(Border), "BorderBrush" },
        { "rounded-lg", typeof(Border), "CornerRadius" },
        { "bg-sky-500", typeof(Border), "Background" },
        { "text-sky-500", typeof(TextBlock), "Foreground" },
        { "opacity-50", typeof(Border), "Opacity" },
        { "invisible", typeof(Border), "Opacity" },
        { "invisible", typeof(Border), "IsHitTestVisible" },
        { "hidden", typeof(Border), "IsVisible" },
        { "w-10", typeof(Border), "Width" },
        { "min-w-10", typeof(Border), "MinWidth" },
        { "max-w-10", typeof(Border), "MaxWidth" },
        { "max-w-md", typeof(Border), "MaxWidth" },
        { "h-10", typeof(Border), "Height" },
        { "min-h-10", typeof(Border), "MinHeight" },
        { "max-h-10", typeof(Border), "MaxHeight" },
        { "size-10", typeof(Border), "Height" },
        { "text-lg", typeof(TextBlock), "FontSize" },
        { "text-lg", typeof(TextBlock), "LineHeight" },
        { "leading-6", typeof(TextBlock), "LineHeight" },
        { "tracking-wide", typeof(TextBlock), "LetterSpacing" },
        { "text-center", typeof(TextBlock), "TextAlignment" },
        { "font-bold", typeof(TextBlock), "FontWeight" },
        { "font-mono", typeof(TextBlock), "FontFamily" },
        { "font-stretch-condensed", typeof(TextBlock), "FontStretch" },
        { "italic", typeof(TextBlock), "FontStyle" },
        { "underline", typeof(TextBlock), "TextDecorations" },
        { "tabular-nums", typeof(TextBlock), "FontFeatures" },
        { "truncate", typeof(TextBlock), "TextTrimming" },
        { "text-wrap", typeof(TextBlock), "TextWrapping" },
        { "wrap-normal", typeof(TextBlock), "TextWrapping" },
        { "line-clamp-2", typeof(TextBlock), "MaxLines" },
        { "shadow-lg", typeof(Border), "BoxShadow" },
        { "inset-shadow-sm", typeof(Border), "BoxShadow" },
        { "ring-2", typeof(Border), "BoxShadow" },
        { "inset-ring-2", typeof(Border), "BoxShadow" },
        { "outline-2", typeof(Border), "FocusAdorner" },
        { "blur-sm", typeof(Border), "Effect" },
        { "drop-shadow-lg", typeof(Border), "Effect" },
        { "backdrop-blur-sm", typeof(Border), "BackdropEffect" },
        { "scale-105", typeof(Border), "RenderTransform" },
        { "rotate-45", typeof(Border), "RenderTransform" },
        { "translate-x-4", typeof(Border), "RenderTransform" },
        { "skew-x-6", typeof(Border), "RenderTransform" },
        { "origin-top-left", typeof(Border), "RenderTransformOrigin" },
        { "z-10", typeof(Border), "ZIndex" },
        { "overflow-hidden", typeof(TextBlock), "ClipToBounds" },
        { "pointer-events-none", typeof(Border), "IsHitTestVisible" },
        { "self-end", typeof(Border), "VerticalAlignment" },
        { "justify-self-end", typeof(Border), "HorizontalAlignment" },
        { "w-full", typeof(Button), "HorizontalAlignment" },
        { "flex-row", typeof(StackPanel), "Orientation" },
        { "gap-4", typeof(StackPanel), "Spacing" },
        { "flex-wrap", typeof(FlexPanel), "Wrap" },
        { "justify-center", typeof(FlexPanel), "JustifyContent" },
        { "items-center", typeof(FlexPanel), "AlignItems" },
        { "content-center", typeof(FlexPanel), "AlignContent" },
        { "object-cover", typeof(Image), "Stretch" },
        { "object-top", typeof(Image), "VerticalAlignment" },
        { "fill-sky-500", typeof(Rectangle), "Fill" },
        { "stroke-sky-500", typeof(Rectangle), "Stroke" },
        { "stroke-2", typeof(Rectangle), "StrokeThickness" },
        { "caret-sky-500", typeof(TextBox), "CaretBrush" },
        { "placeholder:text-sky-500", typeof(TextBox), "PlaceholderForeground" },
        { "selection:bg-sky-500", typeof(TextBox), "SelectionBrush" },
        { "scheme-dark", typeof(ThemeVariantScope), "RequestedThemeVariant" },
    };

    [Theory]
    [MemberData(nameof(Families))]
    public void Every_Utility_Family_Follows_A_Variant(string utility, Type controlType, string propertyName)
    {
        var control = (Control)Activator.CreateInstance(controlType)!;
        var property = AvaloniaPropertyRegistry.Instance.FindRegistered(control, propertyName)!;
        var expected = (Control)Activator.CreateInstance(controlType)!;
        Tw.SetClass(expected, utility);
        Assert.True(expected.IsSet(property));

        Tw.SetClass(control, "hover:" + utility);
        Assert.False(control.IsSet(property));

        Set(control, Hover);
        Assert.True(control.IsSet(property));
        AssertSameValue(expected.GetValue(property), control.GetValue(property));

        Set(control, Hover, false);
        Assert.False(control.IsSet(property));

        // Taking the class away while the state holds leaves nothing behind either.
        Set(control, Hover);
        Tw.SetClass(control, null);
        Assert.False(control.IsSet(property));
    }

    private static void AssertSameValue(object? expected, object? actual)
    {
        if (expected is ISolidColorBrush brush)
        {
            Assert.Equal(brush.Color, ColorOf(actual as IBrush));
        }
        else if (expected is ITransform transform)
        {
            Assert.Equal(transform.Value, Assert.IsAssignableFrom<ITransform>(actual).Value);
        }
        else if (expected is not null && (expected.GetType().IsValueType || expected is FontFamily))
        {
            Assert.Equal(expected, actual);
        }
        else
        {
            Assert.Equal(expected?.GetType(), actual?.GetType());
        }
    }

    [Theory]
    [InlineData("grow", "Flex.Grow")]
    [InlineData("shrink-0", "Flex.Shrink")]
    [InlineData("basis-10", "Flex.Basis")]
    [InlineData("order-2", "Flex.Order")]
    [InlineData("col-span-2", "Grid.ColumnSpan")]
    [InlineData("row-start-2", "Grid.Row")]
    [InlineData("left-4", "Canvas.Left")]
    [InlineData("snap-x", "ScrollViewer.HorizontalSnapPointsType")]
    [InlineData("overflow-x-auto", "ScrollViewer.HorizontalScrollBarVisibility")]
    [InlineData("overscroll-none", "ScrollViewer.IsScrollChainingEnabled")]
    public void Attached_Property_Utilities_Follow_A_Variant(string utility, string propertyName)
    {
        AvaloniaProperty property = propertyName switch
        {
            "Flex.Grow" => Flex.GrowProperty,
            "Flex.Shrink" => Flex.ShrinkProperty,
            "Flex.Basis" => Flex.BasisProperty,
            "Flex.Order" => Flex.OrderProperty,
            "Grid.ColumnSpan" => Grid.ColumnSpanProperty,
            "Grid.Row" => Grid.RowProperty,
            "Canvas.Left" => Canvas.LeftProperty,
            "ScrollViewer.HorizontalSnapPointsType" => ScrollViewer.HorizontalSnapPointsTypeProperty,
            "ScrollViewer.HorizontalScrollBarVisibility" => ScrollViewer.HorizontalScrollBarVisibilityProperty,
            _ => ScrollViewer.IsScrollChainingEnabledProperty,
        };
        var expected = With<ScrollViewer>(utility).GetValue(property);
        var viewer = With<ScrollViewer>("hover:" + utility);
        Assert.False(viewer.IsSet(property));

        Set(viewer, Hover);
        Assert.Equal(expected, viewer.GetValue(property));

        Set(viewer, Hover, false);
        Assert.False(viewer.IsSet(property));
    }

    [Fact]
    public void Spacing_Edges_Compose_With_The_Base()
    {
        var border = With<Border>("p-4 hover:pt-8 m-2 hover:mx-4 border-2 hover:border-b-4 rounded-sm hover:rounded-tl-lg");
        Assert.Equal(new Thickness(16), border.Padding);

        Set(border, Hover);
        Assert.Equal(new Thickness(16, 32, 16, 16), border.Padding);
        Assert.Equal(new Thickness(16, 8), border.Margin);
        Assert.Equal(new Thickness(2, 2, 2, 4), border.BorderThickness);
        Assert.Equal(new CornerRadius(8, 4, 4, 4), border.CornerRadius);

        Set(border, Hover, false);
        Assert.Equal(new Thickness(16), border.Padding);
        Assert.Equal(new Thickness(8), border.Margin);
        Assert.Equal(new Thickness(2), border.BorderThickness);
        Assert.Equal(new CornerRadius(4), border.CornerRadius);
    }

    [Fact]
    public void Shadow_And_Ring_Compose()
    {
        var border = With<Border>("shadow-md hover:ring-2 focus:ring-red-500");
        var expected = With<Border>("shadow-md ring-2 ring-red-500").BoxShadow;

        Set(border, Hover);
        Assert.Equal(With<Border>("shadow-md ring-2").BoxShadow, border.BoxShadow);

        Set(border, Focus);
        Assert.Equal(expected, border.BoxShadow);

        Set(border, Hover, false);
        Assert.Equal(With<Border>("shadow-md").BoxShadow, border.BoxShadow);
    }

    [Fact]
    public void Two_Variants_Of_One_Property_Both_Apply_While_Both_States_Hold()
    {
        var border = With<Border>("hover:shadow-lg focus:ring-2");
        Set(border, Hover);
        Set(border, Focus);
        Assert.Equal(With<Border>("shadow-lg ring-2").BoxShadow, border.BoxShadow);
    }

    [Fact]
    public void Transforms_Compose()
    {
        var border = With<Border>("rotate-45 hover:scale-105");
        Set(border, Hover);
        Assert.Equal(With<Border>("rotate-45 scale-105").RenderTransform!.Value, border.RenderTransform!.Value);
        Set(border, Hover, false);
        Assert.Equal(With<Border>("rotate-45").RenderTransform!.Value, border.RenderTransform!.Value);
    }

    [Fact]
    public void Gradient_Stops_Compose()
    {
        var border = With<Border>("bg-linear-to-r/srgb from-red-500 to-blue-500 hover:from-green-500");
        Set(border, Hover);
        var stops = Assert.IsType<LinearGradientBrush>(border.Background).GradientStops;
        Assert.Equal([Named("green-500"), Named("blue-500")], stops.Select(stop => stop.Color));
        Set(border, Hover, false);
        Assert.Equal(Named("red-500"), Assert.IsType<LinearGradientBrush>(border.Background).GradientStops[0].Color);
    }

    [Fact]
    public void Text_Decoration_Line_Is_Replaced_And_Its_Details_Compose()
    {
        var text = With<TextBlock>("underline decoration-2 hover:line-through hover:decoration-red-500");
        Set(text, Hover);
        var decoration = Assert.Single(text.TextDecorations!);
        Assert.Equal(TextDecorationLocation.Strikethrough, decoration.Location);
        Assert.Equal(2, decoration.StrokeThickness);
        Assert.Equal(Named("red-500"), ColorOf(decoration.Stroke));
    }

    [Fact]
    public void No_Underline_Variant_Removes_The_Line()
    {
        var text = With<TextBlock>("underline hover:no-underline");
        Assert.Single(text.TextDecorations!);
        Set(text, Hover);
        Assert.Empty(text.TextDecorations!);
    }

    [Fact]
    public void Numeric_Variants_Replace_The_Same_Kind_And_Keep_The_Others()
    {
        var text = With<TextBlock>("slashed-zero tabular-nums hover:proportional-nums");
        Set(text, Hover);
        Assert.Equal(["zero", "pnum"], text.FontFeatures!.Select(feature => feature.Tag));
    }

    [Fact]
    public void Flex_Shorthand_In_A_Variant_Overrides_Base_Longhands()
    {
        var border = With<Border>("grow-0 shrink-0 hover:flex-1 focus:grow-3");
        Set(border, Hover);
        Assert.Equal(1, Flex.GetGrow(border));
        Assert.Equal(1, Flex.GetShrink(border));
        Set(border, Focus);
        Assert.Equal(3, Flex.GetGrow(border));
        Assert.Equal(1, Flex.GetShrink(border));
        Set(border, Hover, false);
        Set(border, Focus, false);
        Assert.Equal(0, Flex.GetGrow(border));
    }

    [Theory]
    [InlineData("text-sm/6 hover:text-lg", 28)]
    [InlineData("leading-6 hover:text-lg", 24)]
    [InlineData("leading-6 hover:text-lg/8", 32)]
    [InlineData("text-sm/6 hover:text-[20px]", 24)]
    [InlineData("text-xl hover:text-[30px]", 42)]
    [InlineData("text-xl hover:text-[30px]/7", 28)]
    [InlineData("text-xl/7 hover:text-sm", 20)]
    [InlineData("leading-6 hover:text-lg/8 focus:text-sm", 24)]
    public void Line_Height_Follows_Tailwind_Across_Layers(string classes, double lineHeight)
    {
        var text = With<TextBlock>(classes);
        Set(text, Hover);
        Set(text, Focus);
        Assert.Equal(lineHeight, text.LineHeight, 6);
    }

    [Fact]
    public void Relative_Metrics_Use_The_Font_Size_Of_The_State()
    {
        var text = With<TextBlock>("tracking-widest hover:text-[40px]");
        var atRest = text.LetterSpacing;
        Set(text, Hover);
        Assert.Equal(4, text.LetterSpacing, 6);
        Set(text, Hover, false);
        Assert.Equal(atRest, text.LetterSpacing, 6);
    }

    [Fact]
    public void Ring_Without_A_Color_Follows_The_Text_Color_Of_The_State()
    {
        var button = new Border { Child = null };
        Tw.SetClass(button, "ring-2");
        var plain = button.BoxShadow[0].Color;

        var control = With<ContentControlWithShadow>("ring-2 hover:text-red-500");
        Set(control, Hover);
        Assert.Equal(Named("red-500"), control.BoxShadow[0].Color);
        Set(control, Hover, false);
        Assert.Equal(plain, control.BoxShadow[0].Color);
    }

    private sealed class ContentControlWithShadow : ContentControl
    {
        public static readonly StyledProperty<BoxShadows> BoxShadowProperty = Border.BoxShadowProperty.AddOwner<ContentControlWithShadow>();

        public BoxShadows BoxShadow => GetValue(BoxShadowProperty);
    }

    [Fact]
    public void Visibility_And_Opacity_Compose_Like_Css()
    {
        var border = With<Border>("invisible opacity-80 hover:visible focus:opacity-50");
        Assert.Equal(0, border.Opacity);
        Set(border, Focus);
        Assert.Equal(0, border.Opacity);
        Set(border, Hover);
        Assert.Equal(0.5, border.Opacity);
        Assert.True(border.IsHitTestVisible);
    }

    [Fact]
    public void Full_Width_Gives_Way_To_A_Fixed_Width()
    {
        var button = With<Button>("w-full hover:w-32");
        Assert.Equal(HorizontalAlignment.Stretch, button.HorizontalAlignment);
        Set(button, Hover);
        Assert.Equal(128, button.Width);
        Set(button, Hover, false);
        Assert.True(double.IsNaN(button.Width));
    }

    [Fact]
    public void Gap_Follows_The_Direction_Of_The_State()
    {
        var panel = With<StackPanel>("gap-x-2 gap-y-4 hover:flex-row");
        Assert.Equal(16, panel.Spacing);
        Set(panel, Hover);
        Assert.Equal(Orientation.Horizontal, panel.Orientation);
        Assert.Equal(8, panel.Spacing);
        Set(panel, Hover, false);
        Assert.Equal(Orientation.Vertical, panel.Orientation);
        Assert.Equal(16, panel.Spacing);
    }

    [Fact]
    public void Grid_Tracks_Change_And_The_Own_Definitions_Come_Back()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("100,*") };
        Tw.SetClass(grid, "hover:grid-cols-3 grid-rows-2 focus:grid-rows-4");
        var rows = grid.RowDefinitions.ToArray();

        Set(grid, Hover);
        Assert.Equal(3, grid.ColumnDefinitions.Count);
        Assert.Equal(rows, grid.RowDefinitions);

        Set(grid, Focus);
        Assert.Equal(4, grid.RowDefinitions.Count);

        Set(grid, Hover, false);
        Set(grid, Focus, false);
        Assert.Equal(2, grid.RowDefinitions.Count);
        Assert.Equal([new GridLength(100), GridLength.Star], grid.ColumnDefinitions.Select(column => column.Width));
    }

    [Fact]
    public void Arbitrary_Grid_Tracks_Follow_A_Variant()
    {
        var grid = new Grid();
        Tw.SetClass(grid, "grid-cols-2 hover:grid-cols-[200px_minmax(50px,1fr)]");
        Assert.All(grid.ColumnDefinitions, column => Assert.Equal(GridLength.Star, column.Width));

        Set(grid, Hover);
        Assert.Equal([new GridLength(200), GridLength.Star], grid.ColumnDefinitions.Select(column => column.Width));

        Set(grid, Hover, false);
        Assert.All(grid.ColumnDefinitions, column => Assert.Equal(GridLength.Star, column.Width));
    }

    [Fact]
    public void Order_Matches_Tailwind_Regardless_Of_Class_Order()
    {
        // Registration order in Tailwind v4.3 (packages/tailwindcss/src/variants.ts); a later one wins.
        var border = With<Border>("disabled:w-9 active:w-8 focus-visible:w-7 focus:w-6 hover:w-5 checked:w-4 even:w-3 last:w-2 w-1");
        Assert.Equal(4, border.Width);

        var panel = new StackPanel();
        panel.Children.Add(new Border());
        panel.Children.Add(border);
        Assert.Equal(12, border.Width);

        var expectedWidths = new[]
        {
            (Checked, 16),
            (Hover, 20),
            (Focus, 24),
            (FocusVisible, 28),
            (Active, 32),
            (Disabled, 36),
        };

        foreach (var (pseudoClass, width) in expectedWidths)
        {
            Set(border, pseudoClass);
            Assert.Equal(width, border.Width);
        }
    }

    [Fact]
    public void Stacked_Variants_Need_Every_State()
    {
        var border = With<Border>("w-1 hover:focus:w-10");
        Set(border, Hover);
        Assert.Equal(4, border.Width);
        Set(border, Focus);
        Assert.Equal(40, border.Width);
        Set(border, Hover, false);
        Assert.Equal(4, border.Width);
    }

    [Fact]
    public void Stacked_Variants_Win_Over_A_Single_One()
    {
        var border = With<Border>("active:w-3 focus:hover:w-2 focus:w-1 active:hover:w-4");
        Set(border, Hover);
        Set(border, Active);
        Assert.Equal(16, border.Width);
        Set(border, Focus);
        Assert.Equal(16, border.Width);
        Tw.SetClass(border, "active:w-3 focus:hover:w-2 focus:w-1");
        Assert.Equal(8, border.Width);
    }

    [Fact]
    public void Pseudo_Element_Goes_Last_In_A_Stack()
    {
        var box = With<TextBox>("placeholder:text-slate-500 hover:placeholder:text-red-500");
        Assert.Equal(Named("slate-500"), ColorOf(box.PlaceholderForeground));
        Set(box, Hover);
        Assert.Equal(Named("red-500"), ColorOf(box.PlaceholderForeground));
    }

    [Fact]
    public void Structural_Variants_Follow_Inserted_Moved_And_Removed_Children()
    {
        var panel = new StackPanel();
        var row = With<Border>("p-1 first:p-2 last:m-2 odd:w-1 even:w-2");
        Assert.Equal(new Thickness(4), row.Padding);

        panel.Children.Add(row);
        Assert.Equal(new Thickness(8), row.Padding);
        Assert.Equal(new Thickness(8), row.Margin);
        Assert.Equal(4, row.Width);

        panel.Children.Insert(0, new Border());
        Assert.Equal(new Thickness(4), row.Padding);
        Assert.Equal(new Thickness(8), row.Margin);
        Assert.Equal(8, row.Width);

        panel.Children.Add(new Border());
        Assert.Equal(default, row.Margin);

        panel.Children.RemoveAt(2);
        Assert.Equal(new Thickness(8), row.Margin);

        panel.Children.Remove(row);
        Assert.Equal(new Thickness(4), row.Padding);
        Assert.Equal(default, row.Margin);
        Assert.True(double.IsNaN(row.Width));
    }

    [Fact]
    public void Switching_Between_Classes_With_And_Without_Variants_Leaves_Nothing_Behind()
    {
        var border = With<Border>("w-1 hover:w-2");
        Set(border, Hover);
        Assert.Equal(8, border.Width);

        Tw.SetClass(border, "w-3");
        Assert.Equal(12, border.Width);
        Set(border, Hover, false);
        Assert.Equal(12, border.Width);

        Tw.SetClass(border, "w-4 hover:w-5");
        Assert.Equal(16, border.Width);
        Set(border, Hover);
        Assert.Equal(20, border.Width);

        Tw.SetClass(border, "hover:h-5");
        Assert.False(border.IsSet(Layoutable.WidthProperty));
        Assert.Equal(20, border.Height);

        Tw.SetClass(border, "");
        Assert.False(border.IsSet(Layoutable.HeightProperty));
        Assert.Empty(border.Styles);
    }

    [Fact]
    public void Local_Value_Wins_Over_A_Variant_And_Survives_It()
    {
        var border = new Border { Width = 100 };
        Tw.SetClass(border, "hover:w-10 hover:h-10");
        Set(border, Hover);
        Assert.Equal(100, border.Width);
        Assert.Equal(40, border.Height);
        Set(border, Hover, false);
        Assert.Equal(100, border.Width);
        Tw.SetClass(border, null);
        Assert.Equal(100, border.Width);
    }

    [Fact]
    public void Utilities_No_Variant_Touches_Stay_Local()
    {
        var border = With<Border>("w-10 h-10 hover:h-20");
        border.SetValue(Layoutable.WidthProperty, 1d, global::Avalonia.Data.BindingPriority.Animation);
        Assert.Equal(40, border.GetBaseValue(Layoutable.WidthProperty).Value);
        Set(border, Hover);
        Assert.Equal(80, border.Height);
    }

    [Fact]
    public void Effects_Are_Not_Shared_Between_Elements()
    {
        var first = With<Border>("hover:blur-sm");
        var second = With<Border>("hover:blur-sm");
        Set(first, Hover);
        Set(second, Hover);
        Assert.NotNull(first.Effect);
        Assert.NotSame(first.Effect, second.Effect);
    }

    [Theory]
    [InlineData("hover:not-a-class")]
    [InlineData("hover:3xl:p-4")]
    [InlineData("placeholder:hover:text-red-500")]
    [InlineData("hover:")]
    public void Unknown_Variant_Tokens_Log_One_Warning_With_The_Whole_Token(string token)
    {
        var border = new Border();
        var messages = Capture(border, () =>
        {
            Tw.SetClass(border, token);
            Set(border, Hover);
            Set(border, Hover, false);
        });
        Assert.Equal([token], messages);
    }

    [Fact]
    public void Unsupported_Property_Logs_Once_However_Often_The_State_Changes()
    {
        var border = new Border();
        var messages = Capture(border, () =>
        {
            Tw.SetClass(border, "hover:font-bold");
            Set(border, Hover);
            Set(border, Hover, false);
            Set(border, Hover);
        });
        Assert.Equal(["FontWeight"], messages);
    }

    private static readonly Lock SinkLock = new();

    private static List<object?> Capture(object source, Action action)
    {
        lock (SinkLock)
        {
            var sink = new Sink(source);
            var original = Logger.Sink;
            Logger.Sink = sink;

            try
            {
                action();
            }
            finally
            {
                Logger.Sink = original;
            }

            return sink.FirstValues;
        }
    }

    private sealed class Sink(object source) : ILogSink
    {
        public List<object?> FirstValues { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => area == "TwClass";

        public void Log(LogEventLevel level, string area, object? logSource, string messageTemplate)
        {
        }

        public void Log(LogEventLevel level, string area, object? logSource, string messageTemplate, params object?[] propertyValues)
        {
            if (ReferenceEquals(logSource, source))
            {
                FirstValues.Add(propertyValues[0]);
            }
        }
    }
}
