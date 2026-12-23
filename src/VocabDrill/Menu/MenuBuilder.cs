using System.Globalization;

namespace VocabDrill;

internal static class MenuBuilder
{
    private const string ArchiveFolder = "Archive";
    private const string TextExtension = ".txt";
    private const int MaxRepetitions = 99;
    private static readonly string[] StatisticsCommands = ["-s", "-statistics"];

    internal static IReadOnlyList<MenuFile> Scan(string appFolder)
    {
        var contentFolder = Path.Combine(appFolder, AppPaths.ContentFolder);
        DirectoryInfo content;
        try
        {
            content = Directory.CreateDirectory(contentFolder);
        }
        catch (Exception exception) when (IsAccessFailure(exception))
        {
            return [];
        }

        var files = new List<MenuFile>();
        var (rootFiles, categories) = ReadEntries(content);
        AddFiles(rootFiles, null, files);
        foreach (var category in categories)
        {
            if (!IsArchive(category))
            {
                AddFolder(category, category.Name, files);
            }
        }

        return files;
    }

    internal static IReadOnlyList<MenuFile> ScanArchive(string appFolder)
    {
        var content = new DirectoryInfo(Path.Combine(appFolder, AppPaths.ContentFolder));
        var files = new List<MenuFile>();
        if (content.Exists)
        {
            foreach (var archive in ReadEntries(content).Folders.Where(IsArchive))
            {
                AddFolder(archive, null, files);
            }
        }

        return files;
    }

    internal static IReadOnlyList<MenuRow> BuildRows(
        IReadOnlyList<MenuFile> files,
        IReadOnlyList<StatisticsRecord> statistics,
        Func<string> newId)
    {
        var ids = FileIdentity.EnsureUniqueIds([.. files.Select(file => file.Path)], newId);
        var completions = statistics.ToDictionary(record => record.FileId, record => record.FileCompletions);
        return [.. files.Select((file, index) => new MenuRow(
            index + 1,
            file,
            CountWords(file.Path),
            ids[index] is IdResult.Found found ? completions.GetValueOrDefault(found.Id) : 0))];
    }

    internal static MenuSelection Resolve(IReadOnlyList<MenuRow> rows, string input)
    {
        var trimmed = input.Trim();
        var number = ParseNumber(trimmed, rows.Count);
        if (number is not null)
        {
            return new MenuSelection.Selected(rows.First(row => row.Number == number));
        }

        if (StatisticsCommands.Any(command => TextComparison.Matches(command, trimmed)))
        {
            return new MenuSelection.Statistics();
        }

        var matches = rows.Where(row => TextComparison.Matches(row.File.Name, trimmed)).ToList();
        return matches.Count switch
        {
            0 => new MenuSelection.NotFound(),
            1 => new MenuSelection.Selected(matches[0]),
            _ => new MenuSelection.SeveralNamed(trimmed, [.. matches.Select(row => row.Number).Order()]),
        };
    }

    internal static int? ParseRepetitions(string input, int defaultRepetitions)
    {
        var trimmed = input.Trim();
        return trimmed.Length == 0 ? defaultRepetitions : ParseNumber(trimmed, MaxRepetitions);
    }

    private static int? ParseNumber(string text, int max) =>
        text.Length > 0
        && text[0] != '0'
        && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
        && value <= max
            ? value
            : null;

    private static int CountWords(string path)
    {
        if (!ContentFile.TryReadBytes(path, File.ReadAllBytes, out var bytes, out _))
        {
            return 0;
        }

        var text = ContentFile.Decode(bytes);
        return text is null ? 0 : FileReader.CountExerciseLines(text);
    }

    private static void AddFolder(DirectoryInfo folder, string? category, List<MenuFile> files)
    {
        var (folderFiles, subfolders) = ReadEntries(folder);
        AddFiles(folderFiles, category, files);
        foreach (var subfolder in subfolders)
        {
            AddFolder(subfolder, category, files);
        }
    }

    private static void AddFiles(IEnumerable<FileInfo> textFiles, string? category, List<MenuFile> files)
    {
        foreach (var file in textFiles)
        {
            files.Add(new MenuFile(file.FullName, Path.GetFileNameWithoutExtension(file.Name), category));
        }
    }

    private static (List<FileInfo> Files, List<DirectoryInfo> Folders) ReadEntries(DirectoryInfo folder)
    {
        try
        {
            var textFiles = folder.EnumerateFiles()
                .Where(file => IsVisible(file) && file.Extension.Equals(TextExtension, StringComparison.OrdinalIgnoreCase));
            var subfolders = folder.EnumerateDirectories()
                .Where(subfolder => IsVisible(subfolder) && !subfolder.Attributes.HasFlag(FileAttributes.ReparsePoint));
            return ([.. Sorted(textFiles)], [.. Sorted(subfolders)]);
        }
        catch (Exception exception) when (IsAccessFailure(exception))
        {
            return ([], []);
        }
    }

    private static bool IsArchive(DirectoryInfo folder) =>
        folder.Name.Equals(ArchiveFolder, StringComparison.OrdinalIgnoreCase);

    private static bool IsAccessFailure(Exception exception) =>
        exception is IOException or UnauthorizedAccessException;

    private static bool IsVisible(FileSystemInfo entry) => !entry.Name.StartsWith('.');

    private static IEnumerable<T> Sorted<T>(IEnumerable<T> entries)
        where T : FileSystemInfo =>
        entries
            .OrderBy(entry => entry.Name, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(entry => entry.Name, StringComparer.Ordinal);
}
