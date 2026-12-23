using Microsoft.Data.Sqlite;

namespace VocabDrill.Tests.Support;

internal sealed record VocabularyRow(
    long Id,
    string FileId,
    string Name,
    long? CategoryId,
    bool IsCombined,
    bool IsArchived,
    bool IsMissing,
    string Path);

internal sealed record CategoryRow(long Id, string Name, bool IsCombined, bool IsCollapsed);

internal static class SmartRows
{
    public static IReadOnlyList<VocabularyRow> Vocabularies(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, FileId, Name, CategoryId, IsCombined, IsArchived, IsMissing, Path FROM Vocabulary ORDER BY Id";
        using var reader = command.ExecuteReader();
        var rows = new List<VocabularyRow>();
        while (reader.Read())
        {
            rows.Add(new VocabularyRow(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt64(3),
                reader.GetInt64(4) != 0,
                reader.GetInt64(5) != 0,
                reader.GetInt64(6) != 0,
                reader.GetString(7)));
        }

        return rows;
    }

    public static IReadOnlyList<CategoryRow> Categories(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, IsCombined, IsCollapsed FROM Category ORDER BY Id";
        using var reader = command.ExecuteReader();
        var rows = new List<CategoryRow>();
        while (reader.Read())
        {
            rows.Add(new CategoryRow(reader.GetInt64(0), reader.GetString(1), reader.GetInt64(2) != 0, reader.GetInt64(3) != 0));
        }

        return rows;
    }

    public static long InsertCategory(SqliteConnection connection, string name)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ($name, 0, 0) RETURNING Id";
        command.Parameters.AddWithValue("$name", name);
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    public static long InsertCombinedCategory(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ('Combined', 1, 1) RETURNING Id";
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    public static long InsertCombinedVocabulary(SqliteConnection connection, string name)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Vocabulary (FileId, Name, CategoryId, Notes, IsCombined, IsArchived, IsMissing, Path, Size, Modified, ReadFailed)
            VALUES ('', $name, NULL, '', 1, 0, 0, '', 0, 0, 0) RETURNING Id
            """;
        command.Parameters.AddWithValue("$name", name);
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    public static void InsertExercise(SqliteConnection connection, long vocabularyId, string original, string translation)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Exercise (VocabularyId, Position, Original, Translation, Tip, Recording, SpokenSide, ExerciseType, Metadata, IsRemoved)
            VALUES ($vocabulary, 1, $original, $translation, '', '', 'translation', 'Translation', '', 0)
            """;
        command.Parameters.AddWithValue("$vocabulary", vocabularyId);
        command.Parameters.AddWithValue("$original", original);
        command.Parameters.AddWithValue("$translation", translation);
        command.ExecuteNonQuery();
    }
}
