using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SessionRows(SqliteConnection connection)
{
    internal SqliteConnection Connection { get; } = connection;

    internal void Add(DateTime savedAtLocal, long practiceSeconds, string exerciseType, long? vocabularyId) =>
        throw new NotImplementedException();
}
