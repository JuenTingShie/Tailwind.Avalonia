using System.Text.Json;
using Avalonia;
using Avalonia.Headless;
using TailwindCSS.Avalonia.ClassList;

// Writes the class list the editor extensions use: every Tailwind class that TailwindCSS.Avalonia supports.
// Usage: dotnet run --project tools/TailwindCSS.Avalonia.ClassList [-- --check]
// --check changes nothing and fails when the committed list is out of date.

var folder = FindClassListFolder();
var outputPath = Path.Combine(folder, "classes.json");
var candidates = JsonSerializer.Deserialize<Candidates>(
    File.ReadAllText(Path.Combine(folder, "candidates.json")), JsonSerializerOptions.Web)!;

using var session = HeadlessUnitTestSession.StartNew(typeof(HeadlessEntry));
var result = session.Dispatch(() => new ClassListBuilder(candidates).Build(), CancellationToken.None).GetAwaiter().GetResult();

foreach (var warning in result.Warnings)
{
    Console.Error.WriteLine($"warning: {warning}");
}

if (!args.Contains("--check"))
{
    File.WriteAllText(outputPath, result.Json);
    Console.WriteLine($"Wrote {result.ClassCount} classes and {result.VariantCount} variants to {outputPath}");
    return 0;
}

// Git may check the file out with other line endings.
if (File.Exists(outputPath) && File.ReadAllText(outputPath).ReplaceLineEndings("\n") == result.Json)
{
    Console.WriteLine($"The class list is up to date: {result.ClassCount} classes, {result.VariantCount} variants.");
    return 0;
}

Console.Error.WriteLine(
    "editors/class-list/classes.json is out of date. Run: dotnet run --project tools/TailwindCSS.Avalonia.ClassList");
return 1;

static string FindClassListFolder()
{
    for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
    {
        var candidate = Path.Combine(folder.FullName, "editors", "class-list");

        if (File.Exists(Path.Combine(candidate, "candidates.json")))
        {
            return candidate;
        }
    }

    throw new DirectoryNotFoundException("No editors/class-list folder above the tool.");
}

/// <summary>
/// Starts Avalonia without a window, so the real parser can run on real controls.
/// </summary>
internal static class HeadlessEntry
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
