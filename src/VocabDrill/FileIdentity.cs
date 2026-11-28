using System.Text;

namespace VocabDrill;

internal static class FileIdentity
{
    private const string IdPrefix = "# vocabdrill-id: ";

    private const int IdLength = 8;

    private const string HexDigits = "0123456789abcdef";

    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    internal static IdResult ReadId(string path) => ReadId(path, out _);

    internal static IdResult EnsureId(string path, Func<string> newId)
    {
        var result = ReadId(path, out var bytes);
        if (result is not IdResult.Missing)
        {
            return result;
        }

        var id = newId();
        return TryReplace(path, WithIdLine(bytes, id)) ? new IdResult.Found(id) : result;
    }

    internal static IReadOnlyList<IdResult> EnsureUniqueIds(IReadOnlyList<string> paths, Func<string> newId) =>
        throw new NotImplementedException();

    private static IdResult ReadId(string path, out byte[] bytes)
    {
        if (!ContentFile.TryReadBytes(path, File.ReadAllBytes, out bytes, out _))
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

    private static byte[] WithIdLine(byte[] bytes, string id)
    {
        var bomLength = bytes.AsSpan().StartsWith(Utf8Bom) ? Utf8Bom.Length : 0;
        var idLine = Encoding.UTF8.GetBytes(IdPrefix + id + LineEnding(bytes));
        return [.. bytes[..bomLength], .. idLine, .. bytes[bomLength..]];
    }

    private static string LineEnding(byte[] bytes)
    {
        var newline = Array.IndexOf(bytes, (byte)'\n');
        return newline > 0 && bytes[newline - 1] == (byte)'\r' ? "\r\n" : "\n";
    }

    private static bool TryReplace(string path, byte[] bytes)
    {
        var temporaryPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, $".{Path.GetFileName(path)}.vocabdrill-tmp");
        var temporaryCreated = false;
        try
        {
            var creationTime = File.GetCreationTimeUtc(path);
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write))
            {
                temporaryCreated = true;
                stream.Write(bytes);
            }

            File.Move(temporaryPath, path, overwrite: true);
            temporaryCreated = false;
            File.SetCreationTimeUtc(path, creationTime);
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

    internal static string NewId(Random random) =>
        string.Concat(Enumerable.Range(0, IdLength).Select(_ => HexDigits[random.Next(HexDigits.Length)]));

    private static bool IsIdLine(string line) =>
        line.Length == IdPrefix.Length + IdLength
        && line.StartsWith(IdPrefix, StringComparison.Ordinal)
        && line[IdPrefix.Length..].All(char.IsAsciiHexDigitLower);
}
