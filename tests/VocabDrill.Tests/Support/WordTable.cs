using Microsoft.Data.Sqlite;

namespace VocabDrill.Tests.Support;

internal static class WordTable
{
    public const string Create = "CREATE TABLE Word (Original TEXT, Translation TEXT)";
    public const string InsertSummer = "INSERT INTO Word VALUES ('summer', 'été')";
    public const string SelectOriginals = "SELECT Original FROM Word";

    public static void Insert(SqliteConnection connection, string original, string translation)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Word VALUES ($original, $translation)";
        command.Parameters.AddWithValue("$original", original);
        command.Parameters.AddWithValue("$translation", translation);
        command.ExecuteNonQuery();
    }

    public static void CreateFile(string path, string original, string translation, long userVersion = 0)
    {
        using var connection = SqliteFile.Open(path);
        SqliteFile.Execute(connection, Create);
        Insert(connection, original, translation);
        SqliteFile.SetUserVersion(connection, userVersion);
    }
}
