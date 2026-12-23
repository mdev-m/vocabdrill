using System.Globalization;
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

    internal static long ScalarInt64(
        SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction = null,
        params SqliteParameter[] parameters) =>
        Convert.ToInt64(Scalar(connection, sql, transaction, parameters), CultureInfo.InvariantCulture);

    internal static long? ScalarInt64OrNull(
        SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction = null,
        params SqliteParameter[] parameters) =>
        Scalar(connection, sql, transaction, parameters) is { } value
            ? Convert.ToInt64(value, CultureInfo.InvariantCulture)
            : null;

    internal static SqliteParameter NullableParameter(string name, object? value) => new(name, value ?? DBNull.Value);

    internal static List<T> Query<T>(
        SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction,
        Func<SqliteDataReader, T> map,
        params SqliteParameter[] parameters)
    {
        var rows = new List<T>();
        ForEachRow(connection, sql, reader => rows.Add(map(reader)), transaction, parameters);
        return rows;
    }

    internal static void ForEachRow(
        SqliteConnection connection,
        string sql,
        Action<SqliteDataReader> visit,
        SqliteTransaction? transaction = null,
        params SqliteParameter[] parameters)
    {
        using var command = Create(connection, sql, transaction, parameters);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            visit(reader);
        }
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
