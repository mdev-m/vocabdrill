using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class DatabaseSchema
{
    internal static IReadOnlyList<string> Migrations => throw new NotImplementedException();

    internal static MigrationResult Migrate(SqliteConnection connection, IReadOnlyList<string> migrations) =>
        throw new NotImplementedException();
}
