using System.IO;
using Newtonsoft.Json.Linq;
using TwClass.Theme;

namespace TwClass.VisualStudio.Tests;

/// <summary>
/// The results come from a browser. The VS Code extension has the same cases.
/// </summary>
public class MathTests
{
    private static readonly JObject Cases = Load("math-cases.json");

    public static IEnumerable<object[]> Values => Pairs("values");

    public static IEnumerable<object[]> Spaces => Pairs("spaces");

    public static IEnumerable<object[]> OpenOnes => new[] { "sized", "percentages", "open" }
        .SelectMany(static kind => Cases[kind]!.Select(text => new object[] { (string)text!, kind }));

    public static IEnumerable<object[]> WrongOnes => Cases["wrong"]!.Select(static text => new object[] { (string)text! });

    [Theory]
    [MemberData(nameof(Values))]
    public void Calculation_Has_The_Result_Of_A_Browser(string text, string expected) => Assert.Equal(expected, CssMath.Fold(text));

    [Theory]
    [MemberData(nameof(Spaces))]
    public void Spaces_Are_Those_Of_Tailwind(string name, string expected) => Assert.Equal(expected, CssMath.AddSpaces(name));

    [Theory]
    [MemberData(nameof(OpenOnes))]
    public void Calculation_That_Needs_A_Size_Stays(string text, string kind)
    {
        Assert.Equal(text, CssMath.Fold(text));

        // The library finds the sizes, but only some classes know what a percentage is a part of.
        Assert.Equal(kind != "sized", CssMath.IsOpen(text));
        Assert.Equal(kind == "open", CssMath.IsOpen(text, hasPercentages: true));
    }

    [Theory]
    [MemberData(nameof(WrongOnes))]
    public void Wrong_Calculation_Stays(string text)
    {
        Assert.Equal(text, CssMath.Fold(text));
        Assert.False(CssMath.IsOpen(text));
        Assert.False(CssMath.IsOpen(text, hasPercentages: true));
    }

    [Fact]
    public void Em_Needs_A_Font_Size()
    {
        Assert.Equal("22px", CssMath.Fold("calc(1em + 2px)", 20));
        Assert.Equal("30px", CssMath.Fold("calc(1em * 1.5)", 20));
    }

    private static IEnumerable<object[]> Pairs(string name) => Cases[name]!.Select(static pair => new object[] { (string)pair[0]!, (string)pair[1]! });

    private static JObject Load(string name)
    {
        using var reader = new StreamReader(typeof(MathTests).Assembly.GetManifestResourceStream(name)!);
        return JObject.Parse(reader.ReadToEnd());
    }
}
