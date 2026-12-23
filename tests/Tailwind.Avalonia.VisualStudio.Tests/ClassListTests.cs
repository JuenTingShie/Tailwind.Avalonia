using System;
using System.Linq;

namespace Tailwind.Avalonia.VisualStudio.Tests;

public class ClassListTests
{
    [Fact]
    public void Suggest_Describes_Classes_And_Colors()
    {
        var items = ClassList.Embedded.Suggest([]);

        Assert.Equal("Padding=16", items.Single(static item => item.Text == "p-4").Detail);
        Assert.Equal("#fb2c36", items.Single(static item => item.Text == "bg-red-500").Color);
        Assert.Null(items.Single(static item => item.Text == "font-black").Color);
        Assert.True(items.Single(static item => item.Text == "hover:").IsVariant);
    }

    [Fact]
    public void Suggest_After_Variant_Leaves_That_Variant_Out()
    {
        var texts = ClassList.Embedded.Suggest(["hover"]).Select(static item => item.Text).ToArray();

        Assert.Contains("bg-red-500", texts);
        Assert.Contains("focus:", texts);
        Assert.DoesNotContain("hover:", texts);
    }

    [Fact]
    public void Suggest_After_Placeholder_Offers_Only_Text_Colors()
    {
        var items = ClassList.Embedded.Suggest(["hover", "placeholder"]);

        Assert.Contains(items, static item => item.Text == "text-red-500");
        Assert.All(items, static item => Assert.True(item.Text.StartsWith("text-", StringComparison.Ordinal) && item.Color is not null));
    }

    [Theory]
    [InlineData("focus-within")]
    [InlineData("enabled")]
    [InlineData("md")]
    [InlineData("max-lg")]
    [InlineData("min-xl")]
    [InlineData("min-[600px]")]
    [InlineData("group-hover")]
    [InlineData("peer-checked/item")]
    [InlineData("data-active")]
    [InlineData("data-[size=large]")]
    [InlineData("nth-3")]
    [InlineData("nth-last-of-type-[2n+1]")]
    [InlineData("[&:hover]")]
    [InlineData("has-[Button]")]
    [InlineData("has-checked")]
    [InlineData("not-min-[600px]")]
    [InlineData("group-data-active/item")]
    [InlineData("group-[.active]/item")]
    [InlineData("group-has-checked")]
    [InlineData("group-aria-selected")]
    [InlineData("not-group-hover/item")]
    [InlineData("*")]
    [InlineData("@md")]
    [InlineData("@max-md/item")]
    [InlineData("@[475px]")]
    [InlineData("@min-[475px]/item")]
    [InlineData("not-@md")]
    [InlineData("not-@max-[475px]")]
    public void Suggest_After_State_Breakpoint_Or_Group_Offers_Classes(string variant)
    {
        var items = ClassList.Embedded.Suggest([variant, "hover"]);

        Assert.Contains(items, static item => item.Text == "p-4");
        Assert.Contains(items, static item => item.Text == "focus:");
    }

    [Theory]
    [InlineData("3xl")]
    [InlineData("hover/item")]
    [InlineData("in-md")]
    [InlineData("@foo")]
    [InlineData("nth-odd")]
    [InlineData("group-has-print")]
    [InlineData("placeholder", "hover")]
    public void Suggest_After_Invalid_Variants_Offers_Nothing(params string[] variants) =>
        Assert.Empty(ClassList.Embedded.Suggest(variants));
}
