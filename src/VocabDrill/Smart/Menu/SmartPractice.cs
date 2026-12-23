namespace VocabDrill;

internal static class SmartPractice
{
    private const string ExerciseType = "Translation";

    internal static PracticeRequest Request(SmartDatabase database, TimeProvider timeProvider, long vocabularyId, PracticeSetup setup) =>
        Request(database, timeProvider, vocabularyId, Content(database, vocabularyId), setup);

    internal static PracticeContent Content(SmartDatabase database, long vocabularyId) =>
        new PracticeRows(database.Connection).Load(vocabularyId);

    internal static PracticeRequest Request(SmartDatabase database, TimeProvider timeProvider, long vocabularyId, PracticeContent content, PracticeSetup setup)
    {
        var sides = content.Items.ToDictionary<PracticeItem, Exercise, SpokenSide>(item => item.Exercise, item => item.SpokenSide, ReferenceEqualityComparer.Instance);
        var attempts = new AttemptRecorder(database.Connection, timeProvider, content.Items);
        var sessions = new SessionRows(database.Connection);
        return new PracticeRequest(
            [.. content.Items.Select(item => item.Exercise)],
            content.Notes,
            setup,
            exercise => sides[exercise],
            new PracticeCallbacks(
                (seconds, _) => DatabaseWrites.SkipOnFailure(() => sessions.Add(timeProvider.LocalNow(), seconds, ExerciseType, vocabularyId)),
                attempts.Record));
    }
}
