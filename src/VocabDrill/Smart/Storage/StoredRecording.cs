namespace VocabDrill;

internal static class StoredRecording
{
    internal static PracticeItem Resolve(PracticeItem item, string appFolder)
    {
        var exercise = item.Exercise;
        if (exercise.Recording.Length == 0)
        {
            return item;
        }

        var recording = Path.Combine(appFolder, exercise.Recording.Replace('/', Path.DirectorySeparatorChar));
        return item with { Exercise = new Exercise(exercise.Original, exercise.Translation, exercise.Tip, recording, exercise.Type) };
    }
}
