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
    public static IReadOnlyList<VocabularyRow> Vocabularies(SqliteConnection connection) =>
        SqliteFile.Rows(
            connection,
            "SELECT Id, FileId, Name, CategoryId, IsCombined, IsArchived, IsMissing, Path FROM Vocabulary ORDER BY Id",
            reader => new VocabularyRow(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt64(3),
                reader.GetInt64(4) != 0,
                reader.GetInt64(5) != 0,
                reader.GetInt64(6) != 0,
                reader.GetString(7)));

    public static IReadOnlyList<CategoryRow> Categories(SqliteConnection connection) =>
        SqliteFile.Rows(
            connection,
            "SELECT Id, Name, IsCombined, IsCollapsed FROM Category ORDER BY Id",
            reader => new CategoryRow(reader.GetInt64(0), reader.GetString(1), reader.GetInt64(2) != 0, reader.GetInt64(3) != 0));

    public static IReadOnlyList<string> CategoryNames(SqliteConnection connection) =>
        SqliteFile.Strings(connection, "SELECT Name FROM Category ORDER BY Id");

    public static long InsertCategory(SqliteConnection connection, string name) =>
        SqliteFile.Scalar(
            connection,
            "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ($name, 0, 0) RETURNING Id",
            ("$name", name));

    public static long InsertCombinedCategory(SqliteConnection connection) =>
        SqliteFile.Scalar(connection, "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ('Combined', 1, 1) RETURNING Id");

    public static long InsertCombinedVocabulary(SqliteConnection connection, string name) =>
        SqliteFile.Scalar(
            connection,
            """
            INSERT INTO Vocabulary (FileId, Name, CategoryId, Notes, IsCombined, IsArchived, IsMissing, Path, Size, Modified, ReadFailed)
            VALUES ('', $name, NULL, '', 1, 0, 0, '', 0, 0, 0) RETURNING Id
            """,
            ("$name", name));

    public static void InsertExercise(SqliteConnection connection, long vocabularyId, string original, string translation) =>
        SqliteFile.Execute(
            connection,
            """
            INSERT INTO Exercise (VocabularyId, Position, Original, Translation, Tip, Recording, SpokenSide, ExerciseType, Metadata, IsRemoved)
            VALUES ($vocabulary, 1, $original, $translation, '', '', 'translation', 'Translation', '', 0)
            """,
            ("$vocabulary", vocabularyId),
            ("$original", original),
            ("$translation", translation));
}
