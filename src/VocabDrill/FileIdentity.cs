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
        EnsureUniqueIds(paths, newId, File.GetCreationTimeUtc);

    internal static IReadOnlyList<IdResult> EnsureUniqueIds(
        IReadOnlyList<string> paths,
        Func<string> newId,
        Func<string, DateTime> creationTimeUtc)
    {
        var scanned = paths.Select(path => (Result: ReadId(path, out var bytes, out var idOffset), Bytes: bytes, IdOffset: idOffset)).ToList();
        var results = scanned.Select(file => file.Result).ToArray();
        var taken = results.OfType<IdResult.Found>().Select(found => found.Id).ToHashSet();
        var losers = Enumerable.Range(0, paths.Count)
            .Where(index => results[index] is IdResult.Found)
            .GroupBy(index => ((IdResult.Found)results[index]).Id)
            .SelectMany(group => group.OrderBy(index => creationTimeUtc(paths[index])).ThenBy(index => index).Skip(1))
            .ToHashSet();

        for (var index = 0; index < paths.Count; index++)
        {
            if (results[index] is IdResult.Missing || losers.Contains(index))
            {
                var id = UniqueId(newId, taken);
                var bytes = results[index] is IdResult.Missing
                    ? WithIdLine(scanned[index].Bytes, id)
                    : WithReplacedId(scanned[index].Bytes, scanned[index].IdOffset, id);
                if (TryReplace(paths[index], bytes))
                {
                    results[index] = new IdResult.Found(id);
                }
            }
        }

        return results;
    }

    private static string UniqueId(Func<string> newId, HashSet<string> taken)
    {
        var id = newId();
        while (!taken.Add(id))
        {
            id = newId();
        }

        return id;
    }

    private static byte[] WithReplacedId(byte[] bytes, int idOffset, string id)
    {
        var replaced = (byte[])bytes.Clone();
        Encoding.ASCII.GetBytes(id).CopyTo(replaced, idOffset);
        return replaced;
    }

    private static IdResult ReadId(string path, out byte[] bytes) => ReadId(path, out bytes, out _);

    private static IdResult ReadId(string path, out byte[] bytes, out int idOffset)
    {
        idOffset = 0;
        if (!ContentFile.TryReadBytes(path, File.ReadAllBytes, out bytes, out _))
        {
            return new IdResult.Unreadable();
        }

        var text = ContentFile.Decode(bytes);
        if (text is null)
        {
            return new IdResult.Unreadable();
        }

        var lineStart = 0;
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.Trim();
            if (IsIdLine(trimmed))
            {
                var idStart = lineStart + line.Length - line.TrimStart().Length + IdPrefix.Length;
                idOffset = BomLength(bytes) + Encoding.UTF8.GetByteCount(text.AsSpan(0, idStart));
                return new IdResult.Found(trimmed[IdPrefix.Length..]);
            }

            lineStart += line.Length + 1;
        }

        return new IdResult.Missing();
    }

    private static byte[] WithIdLine(byte[] bytes, string id)
    {
        var bomLength = BomLength(bytes);
        var idLine = Encoding.UTF8.GetBytes(IdPrefix + id + LineEnding(bytes));
        return [.. bytes[..bomLength], .. idLine, .. bytes[bomLength..]];
    }

    private static int BomLength(byte[] bytes) => bytes.AsSpan().StartsWith(Utf8Bom) ? Utf8Bom.Length : 0;

    private static string LineEnding(byte[] bytes)
    {
        var newline = Array.IndexOf(bytes, (byte)'\n');
        return newline > 0 && bytes[newline - 1] == (byte)'\r' ? "\r\n" : "\n";
    }

    private static bool TryReplace(string path, byte[] bytes)
    {
        if (IsWriteProtected(path))
        {
            return false;
        }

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

            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(temporaryPath, File.GetUnixFileMode(path));
            }

            File.SetCreationTimeUtc(temporaryPath, creationTime);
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

    private static bool IsWriteProtected(string path) =>
        new FileInfo(path).LinkTarget is not null
        || (!OperatingSystem.IsWindows() && !File.GetUnixFileMode(path).HasFlag(UnixFileMode.UserWrite));

    internal static string NewId(Random random) =>
        string.Concat(Enumerable.Range(0, IdLength).Select(_ => HexDigits[random.Next(HexDigits.Length)]));

    private static bool IsIdLine(string line) =>
        line.Length == IdPrefix.Length + IdLength
        && line.StartsWith(IdPrefix, StringComparison.Ordinal)
        && line[IdPrefix.Length..].All(char.IsAsciiHexDigitLower);
}
