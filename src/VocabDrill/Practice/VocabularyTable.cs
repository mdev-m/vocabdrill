namespace VocabDrill;

internal static class VocabularyTable
{
    private const int ColumnGap = 2;

    internal static IReadOnlyList<string> Render(IReadOnlyList<Exercise> exercises)
    {
        var originalWidth = exercises.Max(exercise => TextLayout.Length(exercise.Original)) + ColumnGap;
        List<string> lines = [TextLayout.SeparatorLine(Messages.Vocabulary)];
        lines.AddRange(exercises.Select(exercise => TextLayout.PadRight(exercise.Original, originalWidth) + exercise.Translation));
        lines.Add(string.Empty);
        return lines;
    }

    internal static string Text(IReadOnlyList<Exercise> exercises) =>
        string.Concat(Render(exercises).Select(line => line + "\n"));
}
