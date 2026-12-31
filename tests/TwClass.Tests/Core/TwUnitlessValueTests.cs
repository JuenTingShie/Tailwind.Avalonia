using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Logging;

namespace TwClass.Tests.Core;

/// <summary>
/// As in CSS, lengths, angles and times need a unit; only some take 0 without one. A class that takes a number stays
/// valid without a unit.
/// </summary>
public class TwUnitlessValueTests
{
    [Theory]
    [InlineData("w-[120]")]
    [InlineData("h-[0.5]")]
    [InlineData("size-[.5]")]
    [InlineData("min-w-[5]")]
    [InlineData("max-h-[5]")]
    [InlineData("p-[5]")]
    [InlineData("m-[5]")]
    [InlineData("m-[-5]")]
    [InlineData("-m-[5]")]
    [InlineData("top-[5]")]
    [InlineData("gap-[5]")]
    [InlineData("space-x-[5]")]
    [InlineData("basis-[20]")]
    [InlineData("flex-[1_1_20]")]
    [InlineData("grid-cols-[200_1fr]")]
    [InlineData("grid-cols-[minmax(100,1fr)]")]
    [InlineData("auto-rows-[100]")]
    [InlineData("scroll-m-[5]")]
    [InlineData("scroll-p-[5]")]
    [InlineData("border-[3]")]
    [InlineData("border-t-[3]")]
    [InlineData("rounded-[6]")]
    [InlineData("divide-x-[3]")]
    [InlineData("outline-[3]")]
    [InlineData("outline-offset-[3]")]
    [InlineData("ring-[3]")]
    [InlineData("inset-ring-[3]")]
    [InlineData("shadow-[0_4_6_red]")]
    [InlineData("inset-shadow-[0_2_4_red]")]
    [InlineData("drop-shadow-[0_4_6_red]")]
    [InlineData("text-shadow-[0_1_2_red]")]
    [InlineData("blur-[4]")]
    [InlineData("backdrop-blur-[4]")]
    [InlineData("mask-t-from-[10]")]
    [InlineData("mask-size-[100]")]
    [InlineData("bg-size-[100_50]")]
    [InlineData("bg-position-[10_20]")]
    [InlineData("bg-[linear-gradient(red_10,blue_20)]")]
    [InlineData("object-[10_20]")]
    [InlineData("origin-[10_20]")]
    [InlineData("perspective-[200]")]
    [InlineData("translate-x-[5]")]
    [InlineData("translate-z-[5]")]
    [InlineData("transform-[translateX(10)]")]
    [InlineData("transform-[perspective(200)]")]
    [InlineData("text-[18]")]
    [InlineData("text-[18]/[24px]")]
    [InlineData("tracking-[2]")]
    [InlineData("decoration-[3]")]
    [InlineData("underline-offset-[4]")]
    [InlineData("indent-[5]")]
    public void Length_Without_A_Unit_Is_Not_Supported(string className) => Assert.False(IsSupported(className));

    [Theory]
    [InlineData("rotate-[45]")]
    [InlineData("rotate-[-45]")]
    [InlineData("-rotate-[45]")]
    [InlineData("rotate-[0]")]
    [InlineData("rotate-[0.0]")]
    [InlineData("rotate-x-[45]")]
    [InlineData("rotate-y-[45]")]
    [InlineData("rotate-z-[45]")]
    [InlineData("skew-[5]")]
    [InlineData("skew-x-[5]")]
    [InlineData("skew-y-[.5]")]
    [InlineData("hue-rotate-[45]")]
    public void Angle_Without_A_Unit_Is_Not_Supported(string className) => Assert.False(IsSupported(className));

    [Theory]
    [InlineData("duration-[150]")]
    [InlineData("duration-[0]")]
    [InlineData("delay-[150]")]
    [InlineData("delay-[0]")]
    public void Time_Without_A_Unit_Is_Not_Supported(string className) => Assert.False(IsSupported(className));

    [Theory]
    [InlineData("rotate-45")]
    [InlineData("rotate-[45deg]")]
    [InlineData("rotate-[0deg]")]
    [InlineData("skew-x-[0.1turn]")]
    [InlineData("duration-150")]
    [InlineData("duration-[150ms]")]
    [InlineData("duration-[0s]")]
    [InlineData("delay-[.5s]")]
    public void Angle_Or_Time_With_A_Unit_Is_Supported(string className) => Assert.True(IsSupported(className));

    [Theory]
    [InlineData("w-[0]")]
    [InlineData("w-[0.0]")]
    [InlineData("m-[-0]")]
    [InlineData("rounded-[0]")]
    [InlineData("flex-[1_1_0]")]
    [InlineData("grid-cols-[minmax(0,1fr)]")]
    [InlineData("shadow-[0_4px_6px_red]")]
    [InlineData("origin-[0_0]")]
    [InlineData("transform-[translate3d(0,0,0)]")]
    [InlineData("min-[0]:p-4")]
    [InlineData("rotate-x-[0]")]
    [InlineData("skew-[0]")]
    public void Zero_Needs_No_Unit(string className) => Assert.True(IsSupported(className));

    [Theory]
    [InlineData("-m-[0]")]
    [InlineData("-top-[0.0]")]
    [InlineData("-translate-x-[0]")]
    [InlineData("-tracking-[0]")]
    [InlineData("-hue-rotate-[0]")]
    [InlineData("text-[0]")]
    [InlineData("text-[0]/[1.5]")]
    [InlineData("decoration-[0]")]
    [InlineData("ring-[0]")]
    [InlineData("inset-ring-[0]")]
    [InlineData("divide-x-[0]")]
    public void Zero_That_Is_No_Length_In_Tailwind_Is_Not_Supported(string className) => Assert.False(IsSupported(className));

    [Theory]
    [InlineData("-m-[0px]")]
    [InlineData("-m-0")]
    [InlineData("-z-[0]")]
    [InlineData("-order-[0]")]
    [InlineData("-scale-[0]")]
    [InlineData("text-[0px]")]
    [InlineData("text-[length:0]")]
    [InlineData("ring-[0px]")]
    [InlineData("stroke-[0]")]
    public void Zero_Can_Have_A_Unit_Or_Be_A_Number(string className) => Assert.True(IsSupported(className));

    [Theory]
    [InlineData("z-[5]")]
    [InlineData("order-[5]")]
    [InlineData("opacity-[0.5]")]
    [InlineData("grow-[2]")]
    [InlineData("flex-[2]")]
    [InlineData("aspect-[1.5]")]
    [InlineData("leading-[1.5]")]
    [InlineData("text-[18px]/[1.5]")]
    [InlineData("line-clamp-[3]")]
    [InlineData("font-[650]")]
    [InlineData("scale-[1.25]")]
    [InlineData("zoom-[1.5]")]
    [InlineData("brightness-[1.5]")]
    [InlineData("tab-[4]")]
    [InlineData("tab-[2.5]")]
    [InlineData("stroke-[2]")]
    [InlineData("stroke-[.5]")]
    public void Number_Needs_No_Unit(string className) => Assert.True(IsSupported(className));

    [Fact]
    public void Length_Without_A_Unit_Leaves_The_Other_Class()
    {
        var border = new Border();

        Tw.SetClass(border, "w-10 w-[120]");

        Assert.Equal(40, border.Width);
    }

    [Fact]
    public void Stroke_Width_Without_A_Unit_Is_In_Pixels()
    {
        var rectangle = new Rectangle();

        Tw.SetClass(rectangle, "stroke-[2.5]");

        Assert.Equal(2.5, rectangle.StrokeThickness);
    }

    /// <summary>
    /// Whether one of these elements takes the class without a warning.
    /// </summary>
    private static bool IsSupported(string className)
    {
        AvaloniaObject[] targets =
        [
            new Border(), new TextBlock(), new StackPanel(), new FlexPanel(), new Grid(), new ScrollViewer(), new Image(),
            new Rectangle(), new LayoutTransformControl(),
        ];

        return Array.Exists(targets, target =>
        {
            var original = Logger.Sink;
            var sink = new WarningSink();
            Logger.Sink = sink;

            try
            {
                Tw.SetClass(target, className);
            }
            finally
            {
                Logger.Sink = original;
            }

            return !sink.HasWarning;
        });
    }

    private sealed class WarningSink : ILogSink
    {
        public bool HasWarning { get; private set; }

        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == "TwClass";

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
            HasWarning |= IsEnabled(level, area);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
            HasWarning |= IsEnabled(level, area);
    }
}
