using System.Text.Json;
using Avalonia;
using Avalonia.Headless;
using TwClass.ClassList;

// Writes the class list the editor extensions use: every Tailwind class that TwClass supports. Also writes what the themes
// in theme-cases.json and the classes in problem-cases.json do, which the tests of the extensions compare with.
// Usage: dotnet run --project tools/TwClass.ClassList [-- --check]
// --check changes nothing and fails when a committed file is out of date.
// -- --accepted <names> <result> only reads a list of class names and writes the ones that TwClass takes, which
// tools/tailwind-comparison uses.

if (args is ["--accepted", var input, var output])
{
    using var headless = HeadlessUnitTestSession.StartNew(typeof(HeadlessEntry));
    var names = JsonSerializer.Deserialize<string[]>(File.ReadAllText(input))!;
    var accepted = headless.Dispatch(() => ClassListBuilder.FindAccepted(names), CancellationToken.None).GetAwaiter().GetResult();
    File.WriteAllText(output, JsonSerializer.Serialize(accepted));
    return 0;
}

var folder = FindClassListFolder();
var candidates = Read<Candidates>("candidates.json");
var cases = Read<ThemeCase[]>("theme-cases.json");
var problemCases = Read<ProblemCase[]>("problem-cases.json");

using var session = HeadlessUnitTestSession.StartNew(typeof(HeadlessEntry));
var (list, themes, problems, warnings) = session.Dispatch(
    () =>
    {
        var builder = new ClassListBuilder(candidates);
        var result = builder.Build();
        return (result, new ThemeCases(builder, result).Build(cases), VariableFiles.BuildResults(problemCases), builder.Warnings);
    },
    CancellationToken.None).GetAwaiter().GetResult();

foreach (var warning in warnings)
{
    Console.Error.WriteLine($"warning: {warning}");
}

Console.WriteLine($"{list.Classes.Count} classes, {list.Variants.Count} variants, {cases.Length} themes");
var isUpToDate = true;

foreach (var (name, content) in new[]
{
    ("classes.json", list.Json), ("theme-results.json", themes), ("problem-results.json", problems),
    ("../vscode/src/themeNamespaces.ts", NamespaceFile.Build()),
})
{
    var path = Path.GetFullPath(Path.Combine(folder, name));

    if (!args.Contains("--check"))
    {
        File.WriteAllText(path, content);
        Console.WriteLine($"Wrote {path}");
    }
    // Git may check the file out with other line endings.
    else if (!File.Exists(path) || File.ReadAllText(path).ReplaceLineEndings("\n") != content)
    {
        Console.Error.WriteLine($"{Path.GetRelativePath(Path.GetDirectoryName(Path.GetDirectoryName(folder))!, path)} is out of date. Run: dotnet run --project tools/TwClass.ClassList");
        isUpToDate = false;
    }
}

return isUpToDate ? 0 : 1;

T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(folder, name)), JsonSerializerOptions.Web)!;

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
