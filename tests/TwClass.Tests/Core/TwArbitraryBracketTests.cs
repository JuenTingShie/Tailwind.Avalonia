using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;

namespace TwClass.Tests.Core;

/// <summary>
/// An arbitrary value needs both brackets and something between them. Every utility that unwraps the brackets itself is
/// covered here, except duration and delay, which need a platform.
/// </summary>
public class TwArbitraryBracketTests
{
    private static readonly AvaloniaProperty[] AffectedProperties =
    [
        Visual.OpacityProperty,
        Visual.ZIndexProperty,
        Visual.RenderTransformProperty,
        TextBlock.BackgroundProperty,
        TextBlock.MaxLinesProperty,
        TextBlock.LineHeightProperty,
        TextElement.FontSizeProperty,
        Flex.GrowProperty,
        Flex.ShrinkProperty,
        Flex.BasisProperty,
        Flex.OrderProperty,
    ];

    /// <summary>
    /// Losing one character on either side of these leaves 1, 1px or 1deg, and every utility here accepts one of them. A
    /// check that looks at only one bracket therefore sets a value and fails the test.
    /// </summary>
    private static readonly string[] MalformedValues =
        ["[", "]", "[]", "][", "[11", "11]", "[1pxx", "x1px]", "[1degx", "x1deg]"];

    public static TheoryData<string, AvaloniaProperty> Utilities => new()
    {
        { "opacity-", Visual.OpacityProperty },
        { "bg-sky-500/", TextBlock.BackgroundProperty },
        { "z-", Visual.ZIndexProperty },
        { "line-clamp-", TextBlock.MaxLinesProperty },
        { "leading-", TextBlock.LineHeightProperty },
        { "text-base/", TextBlock.LineHeightProperty },
        { "skew-x-", Visual.RenderTransformProperty },
        { "scale-", Visual.RenderTransformProperty },
        { "flex-", Flex.GrowProperty },
        { "grow-", Flex.GrowProperty },
        { "shrink-", Flex.ShrinkProperty },
        { "basis-", Flex.BasisProperty },
        { "order-", Flex.OrderProperty },
    };

    public static TheoryData<string, AvaloniaProperty> UtilitiesWithAUnit => new()
    {
        { "rotate-", Visual.RenderTransformProperty },
    };

    [Theory]
    [MemberData(nameof(Utilities), DisableDiscoveryEnumeration = true)]
    public void A_Single_Character_Between_Brackets_Is_A_Value(string prefix, AvaloniaProperty property)
    {
        var text = new TextBlock();

        // A length or an angle other than 0 needs a unit.
        Tw.SetClass(text, prefix is "basis-" or "skew-x-" ? $"{prefix}[0]" : $"{prefix}[1]");

        Assert.True(text.IsSet(property));
    }

    [Theory]
    [MemberData(nameof(Utilities), DisableDiscoveryEnumeration = true)]
    [MemberData(nameof(UtilitiesWithAUnit), DisableDiscoveryEnumeration = true)]
    public void Missing_Or_Empty_Brackets_Set_Nothing(string prefix, AvaloniaProperty property)
    {
        Assert.Contains(property, AffectedProperties);

        foreach (var value in MalformedValues)
        {
            var text = new TextBlock();

            Tw.SetClass(text, prefix + value);

            Assert.All(AffectedProperties, affected => Assert.False(text.IsSet(affected), $"{prefix}{value} set {affected}"));
        }
    }
}
