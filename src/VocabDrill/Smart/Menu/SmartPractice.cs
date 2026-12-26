namespace VocabDrill;

internal static class SmartPractice
{
    internal static PracticeRequest Request(SmartDatabase database, TimeProvider timeProvider, long vocabularyId, PracticeSetup setup) =>
        Request(database, timeProvider, vocabularyId, Content(database, vocabularyId), setup);

    internal static PracticeContent Content(SmartDatabase database, long vocabularyId) =>
        new PracticeRows(database.Connection).Load(vocabularyId);

    internal static PracticeRequest Request(SmartDatabase database, TimeProvider timeProvider, long vocabularyId, PracticeContent content, PracticeSetup setup) =>
        Request(database, timeProvider, content, setup, () => vocabularyId, null);

    internal static PracticeRequest NewPractice(SmartDatabase database, TimeProvider timeProvider, IReadOnlyList<PracticeItem> items, PracticeSetup setup, Func<bool> saveCombined)
    {
        long? savedId = null;
        return Request(
            database,
            timeProvider,
            new PracticeContent(string.Empty, items),
            setup,
            () => savedId,
            () => saveCombined()
                ? () => savedId = new CombinedRows(database.Connection).Save([.. items.Select(item => item.Id)])
                : null);
    }

    private static PracticeRequest Request(
        SmartDatabase database,
        TimeProvider timeProvider,
        PracticeContent content,
        PracticeSetup setup,
        Func<long?> vocabularyId,
        Func<Action?>? ending)
    {
        var sides = PracticeItemLookup.ByExercise(content.Items, item => item.SpokenSide);
        var attempts = new AttemptRecorder(database.Connection, timeProvider, content.Items);
        var sessionType = StoredExerciseType.SessionName(content.Items.Select(item => item.Exercise.Type));
        var sessions = new SessionRows(database.Connection);
        return new PracticeRequest(
            [.. content.Items.Select(item => item.Exercise)],
            content.Notes,
            setup,
            exercise => sides[exercise],
            new PracticeCallbacks(
                (seconds, _) => DatabaseWrites.SkipOnFailure(() => sessions.Add(timeProvider.LocalNow(), seconds, sessionType, vocabularyId())),
                attempts.Record,
                ending));
    }
}
