namespace VocabDrill;

internal static class SyncPaths
{
    internal static string Relative(string folder, string path) =>
        Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/');
}
