using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class ExerciseDayRows(SqliteConnection connection)
{
    private readonly SqliteConnection _connection = connection;

    internal void AddAttempt(long exerciseId, DateOnly date, bool correct) =>
        throw new NotImplementedException(_connection.DataSource);
}
