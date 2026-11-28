namespace VocabDrill;

internal static class MenuBuilder
{
    private const string ArchiveFolder = "Archive";
    private const string TextExtension = ".txt";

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
        var (rootFiles, categories) = List(content);
        AddFiles(rootFiles, null, files);
        foreach (var category in categories)
        {
            if (!category.Name.Equals(ArchiveFolder, StringComparison.OrdinalIgnoreCase))
            {
                AddFolder(category, category.Name, files);
            }
        }

        return files;
    }

    internal static IReadOnlyList<MenuRow> BuildRows(
        IReadOnlyList<MenuFile> files,
        IReadOnlyList<StatisticsRecord> statistics,
        Func<string> newId) =>
        throw new NotImplementedException();

    private static void AddFolder(DirectoryInfo folder, string category, List<MenuFile> files)
    {
        var (folderFiles, subfolders) = List(folder);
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

    private static (List<FileInfo> Files, List<DirectoryInfo> Folders) List(DirectoryInfo folder)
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

    private static bool IsAccessFailure(Exception exception) =>
        exception is IOException or UnauthorizedAccessException;

    private static bool IsVisible(FileSystemInfo entry) => !entry.Name.StartsWith('.');

    private static IEnumerable<T> Sorted<T>(IEnumerable<T> entries)
        where T : FileSystemInfo =>
        entries
            .OrderBy(entry => entry.Name, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(entry => entry.Name, StringComparer.Ordinal);
}
