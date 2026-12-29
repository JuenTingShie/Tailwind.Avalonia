using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace TwClass.Tests.Core;

public class TwClassOrderTests
{
    [Theory]
    [InlineData("p-4 p-2", 16, 16, 16, 16)]
    [InlineData("p-4 p-10", 40, 40, 40, 40)]
    [InlineData("pt-2 p-4", 16, 8, 16, 16)]
    [InlineData("pt-2 py-6 p-4", 16, 8, 16, 24)]
    [InlineData("p-2! p-4", 8, 8, 8, 8)]
    public void The_Written_Order_Does_Not_Count(string classes, double left, double top, double right, double bottom)
    {
        var expected = new Thickness(left, top, right, bottom);

        Assert.Equal(expected, PaddingOf(classes));
        Assert.Equal(expected, PaddingOf(string.Join(' ', classes.Split(' ').Reverse())));
    }

    [Theory]
    [InlineData("bg-red-500 bg-green-600")]
    [InlineData("bg-green-600 bg-red-500")]
    public void Classes_Of_The_Same_Kind_Are_Sorted_By_Name(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);

        Assert.Equal(Color.Parse("#fb2c36"), Assert.IsAssignableFrom<ISolidColorBrush>(border.Background).Color);
    }

    [Fact]
    public void The_Order_Is_That_Of_Tailwind()
    {
        using var stream = typeof(TwClassOrderTests).Assembly.GetManifestResourceStream("order-cases.json")!;
        var classes = JsonSerializer.Deserialize<string[]>(stream)!;

        var sorted = classes
            .Order(StringComparer.Ordinal)
            .OrderBy(Tw.ClassOrder.PlaceOf)
            .ThenBy(static name => name, Comparer<string>.Create(Tw.ClassOrder.CompareNames));

        Assert.Equal(classes, sorted);
    }

    [Theory]
    [InlineData("p-4", "p-10")]
    [InlineData("p-0123", "p-123")]
    [InlineData("bg-red-500", "bg-red-500/70")]
    [InlineData("-m-4", "m-2")]
    [InlineData("w-1/2", "w-1/3")]
    public void Numbers_In_Names_Are_Compared_By_Value(string first, string second)
    {
        Assert.True(Tw.ClassOrder.CompareNames(first, second) < 0);
        Assert.True(Tw.ClassOrder.CompareNames(second, first) > 0);
        Assert.Equal(0, Tw.ClassOrder.CompareNames(first, first));
    }

    private static Thickness PaddingOf(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);
        return border.Padding;
    }
}
