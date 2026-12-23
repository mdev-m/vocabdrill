using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class SqliteCommands
{
    internal static void Execute(
        SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction = null,
        params SqliteParameter[] parameters)
    {
        using var command = Create(connection, sql, transaction, parameters);
        command.ExecuteNonQuery();
    }

    internal static object? Scalar(
        SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction = null,
        params SqliteParameter[] parameters)
    {
        using var command = Create(connection, sql, transaction, parameters);
        return command.ExecuteScalar();
    }

    internal static List<T> Query<T>(
        SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction,
        Func<SqliteDataReader, T> map,
        params SqliteParameter[] parameters)
    {
        using var command = Create(connection, sql, transaction, parameters);
        using var reader = command.ExecuteReader();
        var rows = new List<T>();
        while (reader.Read())
        {
            rows.Add(map(reader));
        }

        return rows;
    }

    private static SqliteCommand Create(
        SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction,
        SqliteParameter[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        return command;
    }
}
