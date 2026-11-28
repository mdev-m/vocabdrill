namespace VocabDrill.Tests.Support;

internal sealed class CaseSensitiveFileSystemFactAttribute : FactAttribute
{
    public CaseSensitiveFileSystemFactAttribute()
    {
        if (!IsTemporaryFolderCaseSensitive())
        {
            Skip = "The temporary folder is on a case-insensitive volume.";
        }
    }

    private static bool IsTemporaryFolderCaseSensitive()
    {
        using var folder = new TemporaryFolder();
        folder.CreateFile("", "probe.txt");
        return !File.Exists(Path.Combine(folder.Path, "PROBE.txt"));
    }
}
