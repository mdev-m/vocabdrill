using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class CombinedRows(SqliteConnection connection)
{
    private const string SelectSource = """
        SELECT Vocabulary.Id, Vocabulary.Name
        FROM Exercise
        JOIN Vocabulary ON Vocabulary.Id = Exercise.VocabularyId
        WHERE Exercise.Id = $id
        """;
    private const string SelectCombinedNames = "SELECT Name FROM Vocabulary WHERE IsCombined = 1";
    private const string SelectCombinedCategory = "SELECT Id FROM Category WHERE IsCombined = 1 ORDER BY Id LIMIT 1";
    private const string InsertCombinedCategory =
        "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ('Combined', 1, 1) RETURNING Id";
    private const string InsertVocabulary = """
        INSERT INTO Vocabulary (FileId, Name, CategoryId, Notes, IsCombined, IsArchived, IsMissing, Path, Size, Modified, ReadFailed)
        VALUES ('', $name, $categoryId, '', 1, 0, 0, '', 0, 0, 0)
        RETURNING Id
        """;
    private const string InsertExercise =
        "INSERT INTO CombinedExercise (VocabularyId, ExerciseId, Position) VALUES ($vocabularyId, $exerciseId, $position)";

    internal long? Save(IReadOnlyList<long> exerciseIds) =>
        DatabaseWrites.SkipOnFailure<long?>(() => Store(exerciseIds), null);

    private long Store(IReadOnlyList<long> exerciseIds)
    {
        using var transaction = connection.BeginTransaction();
        var name = CombinedNames.Name(Sources(exerciseIds, transaction), CombinedVocabularyNames(transaction));
        var id = SqliteCommands.ScalarInt64(
            connection,
            InsertVocabulary,
            transaction,
            new SqliteParameter("$name", name),
            new SqliteParameter("$categoryId", CombinedCategory(transaction)));
        for (var index = 0; index < exerciseIds.Count; index++)
        {
            SqliteCommands.Execute(
                connection,
                InsertExercise,
                transaction,
                new SqliteParameter("$vocabularyId", id),
                new SqliteParameter("$exerciseId", exerciseIds[index]),
                new SqliteParameter("$position", index + 1));
        }

        transaction.Commit();
        return id;
    }

    private List<CombinedSource> Sources(IReadOnlyList<long> exerciseIds, SqliteTransaction transaction) =>
        exerciseIds
            .SelectMany(exerciseId => SqliteCommands.Query(
                connection,
                SelectSource,
                transaction,
                reader => (Id: reader.GetInt64(0), Name: reader.GetString(1)),
                new SqliteParameter("$id", exerciseId)))
            .GroupBy(vocabulary => vocabulary)
            .Select(group => new CombinedSource(group.Key.Name, group.Count()))
            .ToList();

    private List<string> CombinedVocabularyNames(SqliteTransaction transaction) =>
        SqliteCommands.Query(connection, SelectCombinedNames, transaction, reader => reader.GetString(0));

    private long CombinedCategory(SqliteTransaction transaction) =>
        SqliteCommands.ScalarInt64OrNull(connection, SelectCombinedCategory, transaction)
            ?? SqliteCommands.ScalarInt64(connection, InsertCombinedCategory, transaction);
}
