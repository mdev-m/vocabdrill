using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class SqliteCommands
{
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
