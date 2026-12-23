using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class ExerciseRows(SqliteConnection connection, SqliteTransaction transaction)
{
    private const string SelectByVocabulary = """
        SELECT Id, Original, Translation FROM Exercise WHERE VocabularyId = $vocabularyId ORDER BY IsRemoved, Position, Id
        """;
    private const string Insert = """
        INSERT INTO Exercise (VocabularyId, Position, Original, Translation, Tip, Recording, SpokenSide, ExerciseType, Metadata, IsRemoved)
        VALUES ($vocabularyId, $position, $original, $translation, $tip, $recording, $spokenSide, 'Translation', '', 0)
        """;
    private const string UpdateValues = """
        UPDATE Exercise SET Position = $position, Original = $original, Translation = $translation, Tip = $tip,
            Recording = $recording, SpokenSide = $spokenSide, IsRemoved = 0
        WHERE Id = $id
        """;
    private const string MarkRemovedById = "UPDATE Exercise SET IsRemoved = 1 WHERE Id = $id";

    internal List<StoredExercise> Load(long vocabularyId) =>
        SqliteCommands.Query(
            connection,
            SelectByVocabulary,
            transaction,
            reader => new StoredExercise(reader.GetInt64(0), reader.GetString(1), reader.GetString(2)),
            new SqliteParameter("$vocabularyId", vocabularyId));

    internal void Add(long vocabularyId, ExerciseValues values) =>
        SqliteCommands.Execute(
            connection,
            Insert,
            transaction,
            [new SqliteParameter("$vocabularyId", vocabularyId), .. Parameters(values)]);

    internal void Update(long id, ExerciseValues values) =>
        SqliteCommands.Execute(
            connection,
            UpdateValues,
            transaction,
            [new SqliteParameter("$id", id), .. Parameters(values)]);

    internal void MarkRemoved(long id) =>
        SqliteCommands.Execute(connection, MarkRemovedById, transaction, new SqliteParameter("$id", id));

    private static string StoredName(SpokenSide side) => side == SpokenSide.Original ? "original" : "translation";

    private static SqliteParameter[] Parameters(ExerciseValues values) =>
    [
        new("$position", values.Position),
        new("$original", values.Original),
        new("$translation", values.Translation),
        new("$tip", values.Tip),
        new("$recording", values.Recording),
        new("$spokenSide", StoredName(values.SpokenSide)),
    ];
}
