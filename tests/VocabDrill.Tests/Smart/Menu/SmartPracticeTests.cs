using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SmartPracticeTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryDatabase _store = new(Clock);

    public void Dispose() => _store.Dispose();

    [Fact]
    public void Saved_DatabaseLockedByAnotherConnection_DoesNotThrowAndAddsNoSession()
    {
        var food = SmartRows.InsertSyncedVocabulary(_store.Connection, "7f3a9c2e", "food");
        SmartRows.InsertExercise(_store.Connection, food, 1, "cat", "chat");
        var request = SmartPractice.Request(_store.Database, Clock, food, new PracticeSetup(1, false));

        using (DatabaseLock.Hold(_store.Connection))
        {
            request.Callbacks.Saved(5, true);
        }

        Assert.Empty(SmartRows.Sessions(_store.Connection));
    }
}
