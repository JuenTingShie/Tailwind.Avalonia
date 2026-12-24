using Avalonia.Controls;

namespace Tailwind.Avalonia.Sample.Tests;

public class SamplePageLinkTests
{
    private static (Window Window, SampleShell Shell, List<string> Opened) Start(string? address)
    {
        var shell = new SampleShell { StartAddress = address };
        var opened = new List<string>();
        shell.PageOpened += opened.Add;
        var window = new Window { Width = 1280, Height = 900, Content = shell };
        window.Show();
        window.UpdateLayout();
        return (window, shell, opened);
    }

    [Fact]
    public void Addresses_Are_Unique_And_Need_No_Escaping()
    {
        var addresses = SampleCatalog.Pages.Select(page => page.Address).ToList();

        Assert.Equal(addresses.Count, addresses.Distinct().Count());
        Assert.All(addresses, address => Assert.Matches("^[a-z-]+/[a-z-]+$", address));
    }

    [Theory]
    [InlineData("layout/flex-items", "Flex items")]
    [InlineData("Layout/Flex-Items", "Flex items")]
    [InlineData("borders/width", "Width")]
    [InlineData("no/such-page", "Padding")]
    [InlineData("", "Padding")]
    [InlineData(null, "Padding")]
    public void Starts_On_The_Linked_Page_Or_The_First(string? address, string title)
    {
        SampleHeadless.Run(() =>
        {
            var (window, shell, opened) = Start(address);

            Assert.Equal(title, shell.CurrentPageText.Text);
            Assert.Empty(opened);
            window.Close();
        });
    }

    [Fact]
    public void Only_Pages_The_Reader_Picks_Are_Reported()
    {
        SampleHeadless.Run(() =>
        {
            var (window, shell, opened) = Start(null);
            shell.NavigationList.SelectedItem = shell.NavigationList.Items.OfType<SampleShellPageDescriptor>().First(p => p.Header == "Grid");
            Assert.Equal(["layout/grid"], opened);

            // Going back in the browser must not add a new step.
            shell.Open("spacing/padding");
            Assert.Equal("Padding", shell.CurrentPageText.Text);
            Assert.Equal(["layout/grid"], opened);
            window.Close();
        });
    }
}
