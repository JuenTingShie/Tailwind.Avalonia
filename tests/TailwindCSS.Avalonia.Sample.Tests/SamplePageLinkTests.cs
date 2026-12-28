namespace TailwindCSS.Avalonia.Sample.Tests;

public class SamplePageLinkTests
{
    [Fact]
    public void Addresses_Are_Unique_And_Need_No_Escaping()
    {
        var addresses = SampleCatalog.Pages.Select(page => page.Address).ToList();

        Assert.Equal(addresses.Count, addresses.Distinct().Count());
        Assert.All(addresses, address => Assert.Matches("^[a-z-]+/[a-z-]+$", address));
    }
}
