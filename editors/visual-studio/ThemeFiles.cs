using System.IO;
using System.Threading;
using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// Finds the theme of the app that an AXAML file belongs to. It reads the files as they were last saved.
/// </summary>
internal sealed class ThemeFiles
{
    /// <summary>
    /// How long the files on disk count as unchanged, so that typing does not read the folders for each key.
    /// </summary>
    private static readonly TimeSpan Validity = TimeSpan.FromSeconds(3);

    private static readonly HashSet<string> IgnoredFolders = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", "node_modules" };

    /// <summary>
    /// The time of the last change and the text of the theme, or null when there is none, for each AXAML file.
    /// </summary>
    private readonly Dictionary<string, (DateTime Changed, string? Text)> _files = new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, (DateTime Read, string[] Paths)> _folders = new(StringComparer.OrdinalIgnoreCase);

    private (string? Text, ThemeVariables Variables, ClassList List)? _last;

    public static ThemeFiles Shared { get; } = new();

    /// <summary>
    /// The theme for a file, or Tailwind's default theme.
    /// </summary>
    /// <param name="path">The path of the AXAML file.</param>
    /// <param name="axaml">Its text in the editor, which can be newer than the one on disk.</param>
    /// <param name="token">Stops reading the files.</param>
    /// <returns>The variables, the classes, and whether there is a tw:Tw.Theme with text.</returns>
    public (ThemeVariables Variables, ClassList List, bool IsWritten) Find(string path, string axaml, CancellationToken token)
    {
        lock (_files)
        {
            var text = ThemeText.FindAll(axaml).LastOrDefault()?.Text ?? FindOnDisk(path, token);

            if (_last is not { } last || last.Text != text)
            {
                var variables = ThemeVariables.Parse(text, static (_, _, _) => { });
                last = (text, variables, string.IsNullOrEmpty(text) ? ClassList.Embedded : ClassList.Embedded.Apply(variables));
                _last = last;
            }

            return (last.Variables, last.List, text is not null);
        }
    }

    /// <summary>
    /// Of the files that have a theme, the one that is closest to a file: it shares the most folders with it. The theme is
    /// in App.axaml, and a solution can have several apps.
    /// </summary>
    public static string? FindClosest(string path, IEnumerable<string> candidates)
    {
        var folders = SplitFolders(path);
        return candidates
            .OrderByDescending(candidate => folders.Zip(SplitFolders(candidate), static (one, other) =>
                string.Equals(one, other, StringComparison.OrdinalIgnoreCase)).TakeWhile(static isSame => isSame).Count())
            .ThenBy(static candidate => candidate, StringComparer.Ordinal)
            .FirstOrDefault();

        static string[] SplitFolders(string file) => (Path.GetDirectoryName(file) ?? string.Empty).Split('\\', '/');
    }

    private string? FindOnDisk(string path, CancellationToken token)
    {
        if (FindRoot(path) is not { } root)
        {
            return null;
        }

        if (!_folders.TryGetValue(root, out var folder) || DateTime.UtcNow - folder.Read > Validity)
        {
            var paths = FindAxamlFiles(root, token).Where(file => ReadTheme(file) is not null).ToArray();
            folder = (DateTime.UtcNow, paths);
            _folders[root] = folder;
        }

        return FindClosest(path, folder.Paths) is { } closest ? ReadTheme(closest) : null;
    }

    /// <summary>
    /// The folder of the solution or repository, or else of the project.
    /// </summary>
    private static string? FindRoot(string path)
    {
        string? project = null;

        for (var folder = Path.GetDirectoryName(path); !string.IsNullOrEmpty(folder); folder = Path.GetDirectoryName(folder))
        {
            if (!Directory.Exists(folder))
            {
                return null;
            }

            if (Directory.EnumerateFiles(folder, "*.sln*").Any() || Directory.Exists(Path.Combine(folder, ".git")))
            {
                return folder;
            }

            if (Directory.EnumerateFiles(folder, "*.csproj").Any())
            {
                project ??= folder;
            }
        }

        return project;
    }

    private static IEnumerable<string> FindAxamlFiles(string root, CancellationToken token)
    {
        var folders = new Stack<string>([root]);

        while (folders.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            var folder = folders.Pop();
            string[] files;

            try
            {
                files = Directory.GetFiles(folder, "*.axaml");

                foreach (var child in Directory.GetDirectories(folder))
                {
                    var name = Path.GetFileName(child);

                    // .git, .vs and the like have no source files. A link could lead back here.
                    if (!name.StartsWith(".", StringComparison.Ordinal) && !IgnoredFolders.Contains(name) &&
                        (File.GetAttributes(child) & FileAttributes.ReparsePoint) == 0)
                    {
                        folders.Push(child);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            foreach (var file in files)
            {
                yield return file;
            }
        }
    }

    private string? ReadTheme(string path)
    {
        try
        {
            var changed = File.GetLastWriteTimeUtc(path);

            if (!_files.TryGetValue(path, out var file) || file.Changed != changed)
            {
                file = (changed, ThemeText.FindAll(File.ReadAllText(path)).LastOrDefault()?.Text);
                _files[path] = file;
            }

            return file.Text;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
