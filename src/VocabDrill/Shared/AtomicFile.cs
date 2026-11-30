namespace VocabDrill;

internal static class AtomicFile
{
    private const string TemporarySuffix = ".vocabdrill-tmp";

    internal static bool TryReplace(string path, byte[] bytes)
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

            if (!OperatingSystem.IsWindows() && File.Exists(path))
            {
                File.SetUnixFileMode(temporaryPath, File.GetUnixFileMode(path));
            }

            File.Move(temporaryPath, path, overwrite: true);
            temporaryCreated = false;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (temporaryCreated)
            {
                File.Delete(temporaryPath);
            }

            return false;
        }
    }

    private static string TemporaryPath(string path) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, $".{Path.GetFileName(path)}{TemporarySuffix}");
}
