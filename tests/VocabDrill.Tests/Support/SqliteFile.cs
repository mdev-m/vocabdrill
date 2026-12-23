using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill.Tests.Support;

internal static class SqliteFile
{
    public static SqliteConnection Open(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        return connection;
    }

    public static void CreateFailingQuickCheck(string path)
    {
        using (var connection = Open(path))
        {
            Execute(connection, WordTable.Create);
            Execute(
                connection,
                """
                INSERT INTO Word
                WITH RECURSIVE Number (Value) AS (SELECT 1 UNION ALL SELECT Value + 1 FROM Number WHERE Value < 300)
                SELECT 'summer' || Value || printf('%.100c', 'x'), 'été' FROM Number
                """);
        }

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Write);
        stream.Seek(8192, SeekOrigin.Begin);
        stream.Write(Enumerable.Repeat((byte)0xFF, 200).ToArray());
    }

    public static void Execute(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = Command(connection, sql, parameters);
        command.ExecuteNonQuery();
    }

    public static long Scalar(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = Command(connection, sql, parameters);
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public static long UserVersion(SqliteConnection connection) => Scalar(connection, "PRAGMA user_version");

    public static void SetUserVersion(SqliteConnection connection, long version) =>
        Execute(connection, $"PRAGMA user_version = {version}");

    public static IReadOnlyList<string> Strings(SqliteConnection connection, string sql) =>
        Rows(connection, sql, reader => reader.GetString(0));

    public static IReadOnlyList<T> Rows<T>(SqliteConnection connection, string sql, Func<SqliteDataReader, T> row)
    {
        using var command = Command(connection, sql, []);
        using var reader = command.ExecuteReader();
        var rows = new List<T>();
        while (reader.Read())
        {
            rows.Add(row(reader));
        }

        return rows;
    }

    public static IReadOnlyList<string> Tables(SqliteConnection connection) =>
        Strings(connection, "SELECT name FROM sqlite_schema WHERE type = 'table' ORDER BY name");

    public static IReadOnlyList<string> Columns(SqliteConnection connection, string table) =>
        Strings(connection, $"SELECT name FROM pragma_table_info('{table}') ORDER BY name");

    public static IReadOnlyList<string> NullableColumns(SqliteConnection connection, string table) =>
        Strings(
            connection,
            $"""
            SELECT name FROM pragma_table_info('{table}')
            WHERE "notnull" = 0
            AND NOT (pk = 1 AND upper(type) = 'INTEGER' AND NOT EXISTS (SELECT 1 FROM pragma_table_info('{table}') WHERE pk = 2))
            ORDER BY name
            """);

    private static SqliteCommand Command(SqliteConnection connection, string sql, (string Name, object Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command;
    }
}
