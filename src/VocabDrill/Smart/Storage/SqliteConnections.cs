using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class SqliteConnections
{
    private const int CommandTimeoutSeconds = 5;
    private const string BusyTimeout = "PRAGMA busy_timeout = 5000";

    internal static SqliteConnection Open(string dataSource)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = dataSource,
            Pooling = false,
            DefaultTimeout = CommandTimeoutSeconds,
        }.ToString());
        try
        {
            connection.Open();
            SqliteCommands.Execute(connection, BusyTimeout);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
