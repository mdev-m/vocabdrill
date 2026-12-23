using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class SqliteCommands
{
    private const int CommandTimeoutSeconds = 5;
    private const string BusyTimeout = "PRAGMA busy_timeout = 5000";
    private const int NotADatabase = 26;
    private const int Corrupt = 11;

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
            Execute(connection, BusyTimeout);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    internal static DatabaseCheck Check(string path)
    {
        try
        {
            using var connection = Open(path);
            return Scalar(connection, "PRAGMA quick_check") as string == "ok" ? DatabaseCheck.Valid : DatabaseCheck.Invalid;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode is NotADatabase or Corrupt)
        {
            return DatabaseCheck.Invalid;
        }
        catch (Exception exception) when (exception is SqliteException or IOException or UnauthorizedAccessException)
        {
            return DatabaseCheck.Unavailable;
        }
    }

    internal static void Execute(SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        using var command = Create(connection, sql, transaction);
        command.ExecuteNonQuery();
    }

    internal static object? Scalar(SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        using var command = Create(connection, sql, transaction);
        return command.ExecuteScalar();
    }

    private static SqliteCommand Create(SqliteConnection connection, string sql, SqliteTransaction? transaction)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return command;
    }
}
