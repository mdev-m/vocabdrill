using System.Diagnostics.CodeAnalysis;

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

        return Parse(text, Path.GetDirectoryName(path) ?? "");
    }

    private static ReadResult ToReadResult(Exception failure) => failure switch
    {
        FileNotFoundException or DirectoryNotFoundException => new ReadResult.NotFound(),
        UnauthorizedAccessException => new ReadResult.AccessDenied(),
        _ => new ReadResult.ReadFailed(),
    };

    private const string NotesDelimiter = "----";

    private const string AudioPrefix = "# vocabdrill-audio:";

    private const string RecordingExtension = ".wav";

    private static readonly Dictionary<string, SpokenSide> SpeakLines = new(StringComparer.Ordinal)
    {
        ["# vocabdrill-speak: original"] = SpokenSide.Original,
        ["# vocabdrill-speak: translation"] = SpokenSide.Translation,
    };

    private static readonly Dictionary<string, ExerciseType> TypeLines = new(StringComparer.Ordinal)
    {
        ["# vocabdrill-type: translation"] = ExerciseType.Translation,
        ["# vocabdrill-type: pronunciation"] = ExerciseType.Pronunciation,
    };

    private enum LineKind
    {
        Ignored,
        Exercise,
        NotesOpening,
        NotesText,
        NotesClosing,
    }

    private sealed record ClassifiedLine(string Text, int Number, LineKind Kind);

    private sealed record Entry(string Original, string Translation, string Recording, List<string> Blocks);

    private static ReadResult Parse(string text, string directory)
    {
        var fileNotes = new List<string>();
        var entries = new List<Entry>();
        var block = new List<string>();
        int? openingLine = null;
        var spokenSide = SpokenSide.Translation;
        var exerciseType = ExerciseType.Translation;
        var recording = "";
        foreach (var line in Classify(text.Split('\n')))
        {
            switch (line.Kind)
            {
                case LineKind.Ignored:
                    var comment = line.Text.Trim();
                    if (entries.Count == 0 && SpeakLines.TryGetValue(comment, out var side))
                    {
                        spokenSide = side;
                    }
                    else if (entries.Count == 0 && TypeLines.TryGetValue(comment, out var type))
                    {
                        exerciseType = type;
                    }
                    else if (TryParseRecordingName(comment, out var name))
                    {
                        recording = Path.Combine(directory, name);
                    }

                    break;
                case LineKind.Exercise:
                    if (!TryParseExercise(line.Text, out var exercise))
                    {
                        return new ReadResult.InvalidStructure(line.Number);
                    }

                    entries.Add(new Entry(exercise.Value.Original, exercise.Value.Translation, recording, []));
                    recording = "";
                    break;
                case LineKind.NotesOpening:
                    openingLine = line.Number;
                    block.Clear();
                    break;
                case LineKind.NotesText:
                    block.Add(line.Text.TrimEnd());
                    break;
                case LineKind.NotesClosing:
                    openingLine = null;
                    AddBlock(entries.Count == 0 ? fileNotes : entries[^1].Blocks, block);
                    break;
            }
        }

        if (openingLine is not null)
        {
            return new ReadResult.NotesNotClosed(openingLine.Value);
        }

        if (entries.Count == 0)
        {
            return new ReadResult.Empty();
        }

        var items = entries
            .Select(entry => new Exercise(entry.Original, entry.Translation, JoinBlocks(entry.Blocks), entry.Recording, exerciseType))
            .ToList();
        return new ReadResult.Exercises(items, JoinBlocks(fileNotes), spokenSide);
    }

    private static IEnumerable<ClassifiedLine> Classify(IEnumerable<string> lines)
    {
        var insideNotes = false;
        foreach (var (index, line) in lines.Index())
        {
            LineKind kind;
            if (line.Trim() == NotesDelimiter)
            {
                kind = insideNotes ? LineKind.NotesClosing : LineKind.NotesOpening;
                insideNotes = !insideNotes;
            }
            else if (insideNotes)
            {
                kind = LineKind.NotesText;
            }
            else
            {
                kind = IsIgnored(line) ? LineKind.Ignored : LineKind.Exercise;
            }

            yield return new ClassifiedLine(line, index + 1, kind);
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

        exercise = (Whitespace.Collapse(parts[0]), Whitespace.Collapse(parts[1]));
        return true;
    }

    private static bool TryParseRecordingName(string comment, [NotNullWhen(true)] out string? name)
    {
        name = null;
        if (!comment.StartsWith(AudioPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var candidate = comment[AudioPrefix.Length..].Trim();
        if (!candidate.EndsWith(RecordingExtension, StringComparison.OrdinalIgnoreCase) || candidate.IndexOfAny(['/', '\\']) >= 0)
        {
            return false;
        }

        name = candidate;
        return true;
    }

    internal static int CountExerciseLines(string text) =>
        Classify(text.Split('\n')).Count(line => line.Kind == LineKind.Exercise);

    private static bool IsIgnored(string line)
    {
        var trimmed = line.TrimStart();
        return trimmed.Length == 0 || trimmed[0] == '#';
    }
}
