namespace VocabDrill;

internal static class MenuBuilder
{
    private const string ArchiveFolder = "Archive";
    private const string TextExtension = ".txt";
    private const int MaxRepetitions = 99;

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
        if (MenuInput.ByNumber(rows, row => row.Number, trimmed) is { } row)
        {
            return new MenuSelection.Selected(row);
        }

        if (MenuInput.IsStatisticsCommand(trimmed))
        {
            return new MenuSelection.Statistics();
        }

        return MenuInput.Match(rows, row => row.File.Name, row => row.Number, trimmed) switch
        {
            NameMatch<MenuRow>.One one => new MenuSelection.Selected(one.Item),
            NameMatch<MenuRow>.Several several => new MenuSelection.SeveralNamed(trimmed, several.Numbers),
            _ => new MenuSelection.NotFound(),
        };
    }

    internal static int? ParseRepetitions(string input, int defaultRepetitions)
    {
        var trimmed = input.Trim();
        return trimmed.Length == 0 ? defaultRepetitions : MenuInput.ParseNumber(trimmed, MaxRepetitions);
    }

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
        entries.OrderBy(entry => entry.Name, NameOrder.Instance);
}
