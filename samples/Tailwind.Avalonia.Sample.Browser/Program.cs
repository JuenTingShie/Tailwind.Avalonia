using System.Threading.Tasks;

using Avalonia;
using Avalonia.Browser;
using Avalonia.Controls.ApplicationLifetimes;

namespace Tailwind.Avalonia.Sample.Browser;

internal static class Program
{
    private static async Task Main()
    {
        await BuildAvaloniaApp().StartBrowserAppAsync("out");

        if (Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime { MainView: SampleShell shell })
        {
            PageLinks.Connect(shell);
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure(static () => new App { StartAddress = PageLinks.Current })
            .WithInterFont()
            .WithSampleSerifFont();
}
