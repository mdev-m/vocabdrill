namespace VocabDrill;

internal static class FileIdentity
{
    private const string IdPrefix = "# vocabdrill-id: ";

    private const int IdLength = 8;

    internal static IdResult ReadId(string path)
    {
        if (!ContentFile.TryReadBytes(path, File.ReadAllBytes, out var bytes, out _))
        {
            return new IdResult.Unreadable();
        }

        var text = ContentFile.Decode(bytes);
        if (text is null)
        {
            return new IdResult.Unreadable();
        }

        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.Trim();
            if (IsIdLine(trimmed))
            {
                return new IdResult.Found(trimmed[IdPrefix.Length..]);
            }
        }

        return new IdResult.Missing();
    }

    internal static IdResult EnsureId(string path, Func<string> newId) =>
        throw new NotImplementedException();

    internal static string NewId(Random random) =>
        throw new NotImplementedException();

    private static bool IsIdLine(string line) =>
        line.Length == IdPrefix.Length + IdLength
        && line.StartsWith(IdPrefix, StringComparison.Ordinal)
        && line[IdPrefix.Length..].All(char.IsAsciiHexDigitLower);
}
