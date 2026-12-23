namespace VocabDrill;

internal sealed record FileStamp(long Size, long Modified)
{
    internal static FileStamp Of(string path)
    {
        var info = new FileInfo(path);
        return new FileStamp(info.Length, info.LastWriteTimeUtc.Ticks);
    }
}
