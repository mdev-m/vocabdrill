namespace VocabDrill;

internal static class VocabularyTable
{
    private const int ColumnGap = 2;

    internal static IReadOnlyList<string> Render(IReadOnlyList<Exercise> exercises)
    {
        var originalWidth = exercises.Max(exercise => TextLayout.Length(exercise.Original)) + ColumnGap;
        List<string> lines = [TextLayout.SeparatorLine(Messages.Vocabulary)];
        lines.AddRange(exercises.Select(exercise => Row(exercise, originalWidth)));
        lines.Add(string.Empty);
        return lines;
    }

    internal static string Text(IReadOnlyList<Exercise> exercises) =>
        string.Concat(Render(exercises).Select(line => line + "\n"));

    private static string Row(Exercise exercise, int originalWidth) =>
        exercise.Type is ExerciseType.Pronunciation
            ? exercise.Original
            : TextLayout.PadRight(exercise.Original, originalWidth) + exercise.Translation;
}
