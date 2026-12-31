using Avalonia;
using Avalonia.Controls;

namespace TwClass.Tests.Core;

/// <summary>
/// Numbers without brackets that Tailwind v4.3 has no class for.
/// </summary>
public class ClassNumberTests
{
    [Theory]
    [InlineData("rotate-1.5")]
    [InlineData("-rotate-1.5")]
    [InlineData("rotate-x-1.5")]
    [InlineData("rotate-y-1.5")]
    [InlineData("rotate-z-1.5")]
    [InlineData("rotate-1e2")]
    [InlineData("scale-1.5")]
    [InlineData("scale-x-1.5")]
    [InlineData("scale-y-1.5")]
    [InlineData("scale-z-1.5")]
    [InlineData("skew-1.5")]
    [InlineData("skew-x-1.5")]
    [InlineData("skew-y-1.5")]
    [InlineData("translate-z-0/2")]
    [InlineData("z--5")]
    [InlineData("z-+5")]
    [InlineData("-z-+5")]
    [InlineData("mask-b-from-[33.3%]")]
    [InlineData("mask-b-to-[-20%]")]
    [InlineData("mask-radial-from-[12.5%]")]
    [InlineData("mask-conic-to-[33.3%]")]
    [InlineData("p-02")]
    [InlineData("p-1.50")]
    [InlineData("w-01/2")]
    [InlineData("w-1/02")]
    [InlineData("z-05")]
    [InlineData("order-05")]
    [InlineData("rotate-045")]
    [InlineData("scale-050")]
    [InlineData("opacity-050")]
    [InlineData("bg-red-500/050")]
    [InlineData("border-02")]
    [InlineData("ring-02")]
    [InlineData("outline-02")]
    [InlineData("grid-cols-03")]
    [InlineData("col-span-02")]
    [InlineData("col-start-02")]
    [InlineData("duration-0150")]
    public void A_Number_That_Tailwind_Does_Not_Take_Is_Ignored(string classes)
    {
        var element = new Grid();
        Tw.SetClass(element, classes);

        Assert.DoesNotContain(
            AvaloniaPropertyRegistry.Instance.GetRegistered(element).Concat(AvaloniaPropertyRegistry.Instance.GetRegisteredAttached(element.GetType())),
            property => property.OwnerType != typeof(Tw) && !property.IsDirect && element.IsSet(property));
    }

    [Theory]
    [InlineData("z-[05]", 5)]
    [InlineData("z-[+5]", 5)]
    public void Brackets_Take_Numbers_As_Css_Writes_Them(string classes, int expected)
    {
        var element = new Border();
        Tw.SetClass(element, classes);

        Assert.Equal(expected, element.ZIndex);
    }
}
