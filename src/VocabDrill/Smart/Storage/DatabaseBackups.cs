using System.Globalization;

namespace VocabDrill;

internal static class DatabaseBackups
{
    private const string Prefix = DatabaseFileNames.BackupPrefix;
    private const string Extension = DatabaseFileNames.Extension;
    private const string TemporaryExtension = ".tmp";
    private const string DateFormat = "yyyy-MM-dd";
    private const int KeptBackups = 5;

    internal static IReadOnlyList<string> NewestFirst(string folder) =>
        Directory.Exists(folder)
            ? Directory.GetFiles(folder, $"{Prefix}*{Extension}")
                .Select(path => (Path: path, Date: DateInName(path)))
                .Where(backup => backup.Date is not null)
                .OrderByDescending(backup => backup.Date)
                .Select(backup => backup.Path)
                .ToList()
            : [];

    internal static void Write(string databasePath, string folder, DateOnly today)
    {
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, $"{Prefix}{today.ToString(DateFormat, CultureInfo.InvariantCulture)}{Extension}");
        if (!File.Exists(target))
        {
            Copy(databasePath, target);
        }

        foreach (var old in NewestFirst(folder).Skip(KeptBackups))
        {
            File.Delete(old);
        }
    }

    private static void Copy(string databasePath, string target)
    {
        var temporary = target + TemporaryExtension;
        try
        {
            using (var source = SqliteConnections.Open(databasePath))
            using (var destination = SqliteConnections.Open(temporary))
            {
                source.BackupDatabase(destination);
            }

            File.Move(temporary, target);
        }
        catch
        {
            DeleteIfPossible(temporary);
            throw;
        }
    }

    private static void DeleteIfPossible(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static DateOnly? DateInName(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        return DateOnly.TryParseExact(name[Prefix.Length..], DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }
}
