using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class AttemptRecorder
{
    internal AttemptRecorder(SqliteConnection connection, TimeProvider timeProvider, IReadOnlyList<PracticeItem> items) =>
        throw new NotImplementedException();

    internal void Record(Exercise exercise, bool correct) => throw new NotImplementedException();
}
