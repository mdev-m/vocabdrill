using System.Text;

namespace VocabDrill;

internal static class FileIdentity
{
    private const string IdPrefix = "# vocabdrill-id: ";
    private const int IdLength = 8;

    internal static string? ReadId(string path)
    {
        var text = File.ReadAllText(path, Encoding.UTF8);
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.Trim();
            if (IsIdLine(trimmed))
            {
                return trimmed[IdPrefix.Length..];
            }
        }

        return null;
    }

    private static bool IsIdLine(string trimmed) =>
        trimmed.Length == IdPrefix.Length + IdLength
        && trimmed.StartsWith(IdPrefix, StringComparison.Ordinal)
        && trimmed[IdPrefix.Length..].All(IsLowerHexDigit);

    private static bool IsLowerHexDigit(char character) =>
        character is >= '0' and <= '9' or >= 'a' and <= 'f';
}
