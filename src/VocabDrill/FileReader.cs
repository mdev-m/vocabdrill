using System.Text;

namespace VocabDrill;

internal static class FileReader
{
    private const char ByteOrderMark = '﻿';

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    internal static ReadResult Read(string path)
    {
        string text;
        try
        {
            text = StrictUtf8.GetString(File.ReadAllBytes(path));
        }
        catch (DecoderFallbackException)
        {
            return new ReadResult.InvalidEncoding();
        }

        if (text.Length > 0 && text[0] == ByteOrderMark)
        {
            text = text[1..];
        }

        var exercises = new List<Exercise>();
        var lines = text.Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index].TrimEnd('\r');
            if (IsIgnored(line))
            {
                continue;
            }

            var parts = line.Split('\t')
                .Select(part => part.Trim())
                .Where(part => part.Length > 0)
                .ToArray();
            if (parts.Length != 2)
            {
                return new ReadResult.InvalidStructure(index + 1);
            }

            exercises.Add(new Exercise(CollapseWhitespace(parts[0]), CollapseWhitespace(parts[1])));
        }

        return new ReadResult.Exercises(exercises);
    }

    private static bool IsIgnored(string line)
    {
        var trimmed = line.TrimStart();
        return trimmed.Length == 0 || trimmed[0] == '#';
    }

    private static string CollapseWhitespace(string part)
    {
        var builder = new StringBuilder(part.Length);
        var previousWasWhitespace = false;
        foreach (var character in part)
        {
            var isWhitespace = char.IsWhiteSpace(character);
            if (!isWhitespace)
            {
                builder.Append(character);
            }
            else if (!previousWasWhitespace)
            {
                builder.Append(' ');
            }

            previousWasWhitespace = isWhitespace;
        }

        return builder.ToString();
    }
}
