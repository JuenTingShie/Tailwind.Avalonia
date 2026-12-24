using System.Threading.Tasks;

using Avalonia;
using Avalonia.Browser;

namespace Tailwind.Avalonia.Sample.Browser;

internal static class Program
{
    private static Task Main() => BuildAvaloniaApp()
        .StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .WithInterFont()
            .WithSampleSerifFont();
}
