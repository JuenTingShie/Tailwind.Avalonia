namespace TwClass.Sample.Tests;

public class SamplePageLinkTests
{
    [Fact]
    public void Addresses_Are_Unique_And_Need_No_Escaping()
    {
        var addresses = SampleCatalog.Pages.Select(page => page.Address).ToList();

        Assert.Equal(addresses.Count, addresses.Distinct().Count());
        Assert.All(addresses, address => Assert.Matches("^[a-z-]+/[a-z-]+$", address));
    }

    [Theory]
    [InlineData("Flexbox & Grid", "flex-basis", "flexbox-grid/flex-basis")]
    [InlineData("Layout", "top / right / bottom / left", "layout/top-right-bottom-left")]
    [InlineData("Filters", "filter: blur()", "filters/filter-blur")]
    [InlineData("Filters", "backdrop-filter: blur()", "filters/backdrop-filter-blur")]
    public void An_Address_Is_Made_Of_The_Section_And_The_Title(string section, string title, string address) =>
        Assert.Equal(address, SampleCatalog.Pages.Single(page => page.Section == section && page.Title == title).Address);
}
