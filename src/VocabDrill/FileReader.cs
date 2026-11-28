using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace VocabDrill;

internal static class FileReader
{
    private const char ByteOrderMark = '\uFEFF';

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    internal static ReadResult Read(string path) => Read(path, File.ReadAllBytes);

    internal static ReadResult Read(string path, Func<string, byte[]> readAllBytes)
    {
        if (!TryReadBytes(path, readAllBytes, out var bytes, out var failure))
        {
            return failure;
        }

        if (!TryDecode(bytes, out var text))
        {
            return new ReadResult.InvalidEncoding();
        }

        return Parse(text);
    }

    private static bool TryReadBytes(
        string path,
        Func<string, byte[]> readAllBytes,
        out byte[] bytes,
        [NotNullWhen(false)] out ReadResult? failure)
    {
        bytes = [];
        try
        {
            bytes = readAllBytes(path);
            failure = null;
        }
        catch (FileNotFoundException)
        {
            failure = new ReadResult.NotFound();
        }
        catch (DirectoryNotFoundException)
        {
            failure = new ReadResult.NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            failure = new ReadResult.AccessDenied();
        }
        catch (IOException exception)
        {
            failure = new ReadResult.ReadFailed(exception.Message);
        }

        return failure is null;
    }

    private static ReadResult Parse(string text)
    {
        var exercises = new List<Exercise>();
        var lines = text.Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            if (IsIgnored(line))
            {
                continue;
            }

            if (!TryParseExercise(line, out var exercise))
            {
                return new ReadResult.InvalidStructure(index + 1);
            }

            exercises.Add(exercise);
        }

        if (exercises.Count == 0)
        {
            return new ReadResult.Empty();
        }

        return new ReadResult.Exercises(exercises);
    }

    private static bool TryDecode(byte[] bytes, out string text)
    {
        try
        {
            text = StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            text = string.Empty;
            return false;
        }

        if (text.StartsWith(ByteOrderMark))
        {
            text = text[1..];
        }

        return true;
    }

    private static bool TryParseExercise(string line, [NotNullWhen(true)] out Exercise? exercise)
    {
        var parts = line.Split('\t')
            .Select(part => part.Trim())
            .Where(part => part.Length > 0)
            .ToArray();
        if (parts.Length != 2)
        {
            exercise = null;
            return false;
        }

        exercise = new Exercise(CollapseWhitespace(parts[0]), CollapseWhitespace(parts[1]));
        return true;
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
