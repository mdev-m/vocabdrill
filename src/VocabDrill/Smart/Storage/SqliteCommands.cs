using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class SqliteCommands
{
    private const int CommandTimeoutSeconds = 5;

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
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    internal static bool PassesQuickCheck(string path)
    {
        try
        {
            using var connection = Open(path);
            return Scalar(connection, "PRAGMA quick_check") as string == "ok";
        }
        catch (SqliteException)
        {
            return false;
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
