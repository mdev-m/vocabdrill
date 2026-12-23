using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class PracticeRows(SqliteConnection connection)
{
    private const string SelectNotes = "SELECT Notes FROM Vocabulary WHERE Id = $vocabularyId";
    private const string SelectLiveMembers = $"""
        SELECT {StoredPracticeItem.Columns}
        FROM (
            SELECT Id AS ExerciseId, Position FROM Exercise WHERE VocabularyId = $vocabularyId
            UNION ALL
            SELECT ExerciseId, Position FROM CombinedExercise WHERE VocabularyId = $vocabularyId
        ) Member
        JOIN Exercise ON Exercise.Id = Member.ExerciseId
        JOIN Vocabulary Owner ON Owner.Id = Exercise.VocabularyId
        WHERE Exercise.IsRemoved = 0 AND Owner.IsMissing = 0
        ORDER BY Member.Position, Exercise.Id
        """;

    internal PracticeContent Load(long vocabularyId) =>
        new(
            Notes(vocabularyId),
            SqliteCommands.Query(connection, SelectLiveMembers, null, StoredPracticeItem.Read, VocabularyParameter(vocabularyId)));

    private string Notes(long vocabularyId) =>
        SqliteCommands.Scalar(connection, SelectNotes, null, VocabularyParameter(vocabularyId)) as string ?? string.Empty;

    private static SqliteParameter VocabularyParameter(long vocabularyId) => new("$vocabularyId", vocabularyId);
}

internal sealed record PracticeContent(string Notes, IReadOnlyList<PracticeItem> Items);

internal sealed record PracticeItem(long Id, Exercise Exercise, SpokenSide SpokenSide);
