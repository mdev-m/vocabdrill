namespace VocabDrill;

internal static class FilePractice
{
    internal static PracticeRequest Request(string appFolder, TimeProvider timeProvider, MenuRow row, ReadResult.Exercises content, PracticeSetup setup)
    {
        var id = FileIdentity.ReadId(row.File.Path) is IdResult.Found found ? found.Id : null;
        return new PracticeRequest(content.Items, content.Notes, setup, _ => content.SpokenSide, new PracticeCallbacks(Recorder(appFolder, timeProvider, id)));
    }

    private static Action<long, bool> Recorder(string appFolder, TimeProvider timeProvider, string? id)
    {
        if (id is null)
        {
            return (_, _) => { };
        }

        return (seconds, completed) => StatisticsModule.RecordPractice(appFolder, id, seconds, completed, timeProvider.LocalToday());
    }
}
