using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace VocabDrill;

internal static class FileReader
{
    internal static ReadResult Read(string path) => Read(path, File.ReadAllBytes);

    internal static ReadResult Read(string path, Func<string, byte[]> readAllBytes)
    {
        if (!ContentFile.TryReadBytes(path, readAllBytes, out var bytes, out var failure))
        {
            return ToReadResult(failure);
        }

        var text = ContentFile.Decode(bytes);
        if (text is null)
        {
            return new ReadResult.InvalidEncoding();
        }

        return Parse(text);
    }

    private static ReadResult ToReadResult(Exception failure) => failure switch
    {
        FileNotFoundException or DirectoryNotFoundException => new ReadResult.NotFound(),
        UnauthorizedAccessException => new ReadResult.AccessDenied(),
        _ => new ReadResult.ReadFailed(),
    };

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

        return new ReadResult.Exercises(exercises, string.Empty);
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

    internal static int CountExerciseLines(string text) => text.Split('\n').Count(line => !IsIgnored(line));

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
