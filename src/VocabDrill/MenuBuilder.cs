namespace VocabDrill;

internal static class MenuBuilder
{
    private const string ArchiveFolder = "Archive";
    private const string TextExtension = ".txt";

    internal static IReadOnlyList<MenuFile> Scan(string appFolder)
    {
        var contentFolder = Path.Combine(appFolder, AppPaths.ContentFolder);
        var files = new List<MenuFile>();
        try
        {
            var content = Directory.CreateDirectory(contentFolder);
            AddFiles(content, null, files);
            foreach (var category in SortedFolders(content))
            {
                if (!category.Name.Equals(ArchiveFolder, StringComparison.OrdinalIgnoreCase))
                {
                    AddFolder(category, category.Name, files);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }

        return files;
    }

    private static void AddFolder(DirectoryInfo folder, string category, List<MenuFile> files)
    {
        AddFiles(folder, category, files);
        foreach (var subfolder in SortedFolders(folder))
        {
            AddFolder(subfolder, category, files);
        }
    }

    private static void AddFiles(DirectoryInfo folder, string? category, List<MenuFile> files)
    {
        var textFiles = folder.EnumerateFiles()
            .Where(file => IsVisible(file) && file.Extension.Equals(TextExtension, StringComparison.OrdinalIgnoreCase));
        foreach (var file in Sorted(textFiles))
        {
            files.Add(new MenuFile(file.FullName, Path.GetFileNameWithoutExtension(file.Name), category));
        }
    }

    private static IEnumerable<DirectoryInfo> SortedFolders(DirectoryInfo folder) =>
        Sorted(folder.EnumerateDirectories()
            .Where(subfolder => IsVisible(subfolder) && !subfolder.Attributes.HasFlag(FileAttributes.ReparsePoint)));

    private static bool IsVisible(FileSystemInfo entry) => !entry.Name.StartsWith('.');

    private static IEnumerable<T> Sorted<T>(IEnumerable<T> entries)
        where T : FileSystemInfo =>
        entries
            .OrderBy(entry => entry.Name, StringComparer.InvariantCultureIgnoreCase)
            .ThenBy(entry => entry.Name, StringComparer.Ordinal);
}
