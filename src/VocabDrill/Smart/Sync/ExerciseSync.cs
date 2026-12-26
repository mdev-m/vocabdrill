namespace VocabDrill;

internal sealed class ExerciseSync(ExerciseRows exercises, string appFolder)
{
    internal void Run(long vocabularyId, ReadResult.Exercises read)
    {
        var stored = exercises.Load(vocabularyId);
        var matches = ExerciseMatcher.Match(stored, read.Items);
        for (var index = 0; index < read.Items.Count; index++)
        {
            var values = ToValues(index + 1, read.Items[index], read.SpokenSide);
            if (matches[index] is { } id)
            {
                exercises.Update(id, values);
            }
            else
            {
                exercises.Add(vocabularyId, values);
            }
        }

        var matched = matches.OfType<long>().ToHashSet();
        foreach (var exercise in stored.Where(exercise => !matched.Contains(exercise.Id)))
        {
            exercises.MarkRemoved(exercise.Id);
        }
    }

    private ExerciseValues ToValues(int position, Exercise line, SpokenSide spokenSide) =>
        new(
            position,
            line.Original,
            line.Translation,
            line.Tip,
            line.Recording.Length == 0 ? "" : SyncPaths.Relative(appFolder, line.Recording),
            spokenSide,
            line.Type);
}
