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

    private const string NotesDelimiter = "----";

    private enum LineKind
    {
        Ignored,
        Exercise,
        NotesOpening,
        NotesText,
        NotesClosing,
    }

    private static ReadResult Parse(string text)
    {
        var exercises = new List<(string Original, string Translation)>();
        List<List<string>> notes = [[]];
        var block = new List<string>();
        int? openingLine = null;
        var lines = text.Split('\n');
        foreach (var (index, kind) in Classify(lines).Index())
        {
            switch (kind)
            {
                case LineKind.Exercise:
                    if (!TryParseExercise(lines[index], out var exercise))
                    {
                        return new ReadResult.InvalidStructure(index + 1);
                    }

                    exercises.Add(exercise.Value);
                    notes.Add([]);
                    break;
                case LineKind.NotesOpening:
                    openingLine = index + 1;
                    block.Clear();
                    break;
                case LineKind.NotesText:
                    block.Add(lines[index].TrimEnd());
                    break;
                case LineKind.NotesClosing:
                    openingLine = null;
                    AddBlock(notes[^1], block);
                    break;
            }
        }

        if (openingLine is not null)
        {
            return new ReadResult.NotesNotClosed(openingLine.Value);
        }

        if (exercises.Count == 0)
        {
            return new ReadResult.Empty();
        }

        var items = exercises
            .Select((exercise, index) => new Exercise(exercise.Original, exercise.Translation, JoinBlocks(notes[index + 1])))
            .ToList();
        return new ReadResult.Exercises(items, JoinBlocks(notes[0]));
    }

    private static IEnumerable<LineKind> Classify(IEnumerable<string> lines)
    {
        var insideNotes = false;
        foreach (var line in lines)
        {
            if (line.Trim() == NotesDelimiter)
            {
                yield return insideNotes ? LineKind.NotesClosing : LineKind.NotesOpening;
                insideNotes = !insideNotes;
            }
            else if (insideNotes)
            {
                yield return LineKind.NotesText;
            }
            else
            {
                yield return IsIgnored(line) ? LineKind.Ignored : LineKind.Exercise;
            }
        }
    }

    private static void AddBlock(List<string> target, List<string> block)
    {
        var text = string.Join('\n', block).Trim('\n');
        if (text.Length > 0)
        {
            target.Add(text);
        }
    }

    private static string JoinBlocks(List<string> blocks) => string.Join("\n\n", blocks);

    private static bool TryParseExercise(string line, [NotNullWhen(true)] out (string Original, string Translation)? exercise)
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

        exercise = (CollapseWhitespace(parts[0]), CollapseWhitespace(parts[1]));
        return true;
    }

    internal static int CountExerciseLines(string text) =>
        Classify(text.Split('\n')).Count(kind => kind == LineKind.Exercise);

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
