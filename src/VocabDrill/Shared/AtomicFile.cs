namespace VocabDrill;

internal static class AtomicFile
{
    private const string TemporarySuffix = ".vocabdrill-tmp";

    internal static bool TryReplace(string path, ReadOnlySpan<byte> bytes, KeptMetadata kept)
    {
        var temporaryPath = TemporaryPath(path);
        var temporaryCreated = false;
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write))
            {
                temporaryCreated = true;
                stream.Write(bytes);
            }

            CopyMetadata(path, temporaryPath, kept);
            File.Move(temporaryPath, path, overwrite: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (temporaryCreated)
            {
                TryDelete(temporaryPath);
            }

            return false;
        }
    }

    internal static bool LacksUserWrite(string path) =>
        !OperatingSystem.IsWindows() && !File.GetUnixFileMode(path).HasFlag(UnixFileMode.UserWrite);

    private static void CopyMetadata(string path, string temporaryPath, KeptMetadata kept)
    {
        if (kept.HasFlag(KeptMetadata.UnixFileMode) && !OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(temporaryPath, File.GetUnixFileMode(path));
        }

        if (kept.HasFlag(KeptMetadata.CreationTime))
        {
            File.SetCreationTimeUtc(temporaryPath, File.GetCreationTimeUtc(path));
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string TemporaryPath(string path) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, $".{Path.GetFileName(path)}{TemporarySuffix}");
}
