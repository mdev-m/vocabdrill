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
            Execute(connection, "CREATE TABLE Word (Original TEXT, Translation TEXT)");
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

    public static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public static long Scalar(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    public static long UserVersion(SqliteConnection connection) => Scalar(connection, "PRAGMA user_version");

    public static void SetUserVersion(SqliteConnection connection, long version) =>
        Execute(connection, $"PRAGMA user_version = {version}");

    public static IReadOnlyList<string> Strings(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var values = new List<string>();
        while (reader.Read())
        {
            values.Add(reader.GetString(0));
        }

        return values;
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
}
