using System.Globalization;

namespace VocabDrill;

internal static class DatabaseFileNames
{
    internal const string Extension = ".db";
    internal const string BackupPrefix = BaseName + "-";
    internal const string Database = BaseName + Extension;

    private const string BaseName = "vocabdrill";

    internal static string Corrupted(DateTimeOffset now) =>
        string.Create(CultureInfo.InvariantCulture, $"{BaseName}.corrupted-{now:yyyy-MM-dd-HHmmss}{Extension}");
}
