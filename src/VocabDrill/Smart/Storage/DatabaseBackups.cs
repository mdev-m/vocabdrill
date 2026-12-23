using System.Globalization;

namespace VocabDrill;

internal static class DatabaseBackups
{
    private const string Prefix = "vocabdrill-";
    private const string Extension = ".db";
    private const string DateFormat = "yyyy-MM-dd";
    private const int KeptBackups = 5;

    internal static IEnumerable<string> NewestFirst(string folder) =>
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
            using var source = SqliteCommands.Open(databasePath);
            using var destination = SqliteCommands.Open(target);
            source.BackupDatabase(destination);
        }

        foreach (var old in NewestFirst(folder).Skip(KeptBackups))
        {
            File.Delete(old);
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
