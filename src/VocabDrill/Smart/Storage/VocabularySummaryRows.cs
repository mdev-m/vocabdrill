using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class VocabularySummaryRows(SqliteConnection connection)
{
    private readonly SqliteConnection _connection = connection;

    internal IReadOnlyDictionary<long, VocabularySummary> Load() =>
        throw new NotImplementedException(_connection.DataSource);
}
