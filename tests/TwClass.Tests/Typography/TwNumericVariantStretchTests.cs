using Avalonia.Controls;
using Avalonia.Media;

namespace TwClass.Tests.Typography;

public class TwNumericVariantStretchTests
{
    private static string[] Tags(TextBlock text) =>
        (text.FontFeatures ?? []).Select(f => f.Tag!).ToArray();

    [Fact]
    public void SetClass_Numeric_Variants_Combine_Into_Feature_List()
    {
        var text = new TextBlock();

        Tw.SetClass(text, "tabular-nums slashed-zero");

        Assert.Equal(["zero", "tnum"], Tags(text));
    }

    [Fact]
    public void SetClass_NormalNums_Resets_And_Removal_Restores_Default()
    {
        var text = new TextBlock();

        Tw.SetClass(text, "tabular-nums normal-nums lining-nums");
        Assert.Empty(Tags(text));

        Tw.SetClass(text, "");
        Assert.Empty(Tags(text));
    }

    [Theory]
    [InlineData("font-stretch-condensed", FontStretch.Condensed)]
    [InlineData("font-stretch-ultra-expanded", FontStretch.UltraExpanded)]
    [InlineData("font-stretch-normal", FontStretch.Normal)]
    public void SetClass_FontStretch_Sets_Stretch(string token, FontStretch expected)
    {
        var text = new TextBlock();

        Tw.SetClass(text, token);

        Assert.Equal(expected, text.FontStretch);
    }
}

public class TwFontFeaturesArbitraryTests
{
    [Fact]
    public void SetClass_FontFeatures_Arbitrary_Sets_Tags_And_Values()
    {
        var text = new TextBlock();

        Tw.SetClass(text, "font-features-[\"smcp\"_on,'liga'_0,\"kern\"_off,'cv01'_2] tabular-nums");

        var features = text.FontFeatures!.ToDictionary(f => f.Tag!, f => f.Value);
        Assert.Equal(1, features["smcp"]);
        Assert.Equal(0, features["liga"]);
        Assert.Equal(0, features["kern"]);
        Assert.Equal(2, features["cv01"]);
        Assert.Equal(1, features["tnum"]);
    }

    [Theory]
    [InlineData("font-features-[smcp]")]
    [InlineData("font-features-['liga'=0]")]
    [InlineData("font-features-['smc']")]
    [InlineData("font-features-['smcp',]")]
    [InlineData("font-features-['smcp'_-1]")]
    [InlineData("font-features-[10px]")]
    public void Features_That_CSS_Does_Not_Take_Are_Ignored(string token)
    {
        var text = new TextBlock();

        Tw.SetClass(text, token);

        Assert.False(text.IsSet(TextBlock.FontFeaturesProperty));
    }
}
