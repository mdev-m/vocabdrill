using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SmartMenuRows(SqliteConnection connection)
{
    private const string SelectShownCandidates = """
        SELECT Id, Name, Path, CategoryId, IsCombined FROM Vocabulary WHERE IsArchived = 0 AND IsMissing = 0
        """;
    private const string SelectCategories = "SELECT Id, Name, IsCombined, IsCollapsed FROM Category";
    private const string ToggleCategory = "UPDATE Category SET IsCollapsed = 1 - IsCollapsed WHERE Id = $id";
    private const string ArchiveVocabulary = "UPDATE Vocabulary SET IsArchived = 1 WHERE Id = $id";

    internal IReadOnlyList<MenuVocabularyRow> LoadVocabularies() =>
        SqliteCommands.Query(
            connection,
            SelectShownCandidates,
            null,
            reader => new MenuVocabularyRow(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt64(3),
                reader.GetInt64(4) != 0));

    internal IReadOnlyDictionary<long, MenuCategoryRow> LoadCategories() =>
        SqliteCommands.Query(
                connection,
                SelectCategories,
                null,
                reader => new MenuCategoryRow(
                    reader.GetInt64(0),
                    reader.GetString(1),
                    reader.GetInt64(2) != 0,
                    reader.GetInt64(3) != 0))
            .ToDictionary(category => category.Id);

    internal void ToggleCollapsed(long categoryId) =>
        SqliteCommands.Execute(connection, ToggleCategory, null, new SqliteParameter("$id", categoryId));

    internal void Archive(long vocabularyId) =>
        SqliteCommands.Execute(connection, ArchiveVocabulary, null, new SqliteParameter("$id", vocabularyId));
}

internal sealed record MenuVocabularyRow(long Id, string Name, string Path, long? CategoryId, bool IsCombined);

internal sealed record MenuCategoryRow(long Id, string Name, bool IsCombined, bool IsCollapsed);
