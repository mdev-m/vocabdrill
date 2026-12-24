using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class CombinedRows(SqliteConnection connection)
{
    private const string SelectSources = """
        SELECT Vocabulary.Name, COUNT(*)
        FROM json_each($ids) AS Ids
        JOIN Exercise ON Exercise.Id = Ids.value
        JOIN Vocabulary ON Vocabulary.Id = Exercise.VocabularyId
        GROUP BY Vocabulary.Id
        """;
    private const string SelectCombinedNames = "SELECT Name FROM Vocabulary WHERE IsCombined = 1";
    private const string SelectCombinedCategory = "SELECT Id FROM Category WHERE IsCombined = 1 ORDER BY Id LIMIT 1";
    private const string InsertCombinedCategory =
        "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ($name, 1, 1) RETURNING Id";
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
        InsertExercises(id, exerciseIds, transaction);
        transaction.Commit();
        return id;
    }

    private void InsertExercises(long vocabularyId, IReadOnlyList<long> exerciseIds, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = InsertExercise;
        command.Parameters.AddWithValue("$vocabularyId", vocabularyId);
        var exerciseId = command.Parameters.Add("$exerciseId", SqliteType.Integer);
        var position = command.Parameters.Add("$position", SqliteType.Integer);
        command.Prepare();
        for (var index = 0; index < exerciseIds.Count; index++)
        {
            exerciseId.Value = exerciseIds[index];
            position.Value = index + 1;
            command.ExecuteNonQuery();
        }
    }

    private List<CombinedSource> Sources(IReadOnlyList<long> exerciseIds, SqliteTransaction transaction) =>
        SqliteCommands.Query(
            connection,
            SelectSources,
            transaction,
            reader => new CombinedSource(reader.GetString(0), reader.GetInt32(1)),
            new SqliteParameter("$ids", JsonArray(exerciseIds)));

    private static string JsonArray(IReadOnlyList<long> ids) =>
        $"[{string.Join(',', ids.Select(id => id.ToString(CultureInfo.InvariantCulture)))}]";

    private List<string> CombinedVocabularyNames(SqliteTransaction transaction) =>
        SqliteCommands.Query(connection, SelectCombinedNames, transaction, reader => reader.GetString(0));

    private long CombinedCategory(SqliteTransaction transaction) =>
        SqliteCommands.ScalarInt64OrNull(connection, SelectCombinedCategory, transaction)
            ?? SqliteCommands.ScalarInt64(
                connection,
                InsertCombinedCategory,
                transaction,
                new SqliteParameter("$name", CombinedNames.Combined));
}
