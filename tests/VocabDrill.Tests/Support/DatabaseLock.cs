using Microsoft.Data.Sqlite;

namespace VocabDrill.Tests.Support;

internal static class DatabaseLock
{
    public static SqliteConnection Hold(SqliteConnection databaseConnection)
    {
        databaseConnection.DefaultTimeout = 1;
        SqliteFile.Execute(databaseConnection, "PRAGMA busy_timeout = 0");
        var connection = SqliteFile.Open(databaseConnection.DataSource);
        SqliteFile.Execute(connection, "BEGIN IMMEDIATE");
        return connection;
    }
}
