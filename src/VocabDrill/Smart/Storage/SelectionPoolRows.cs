using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SelectionPoolRows(SqliteConnection connection)
{
    private const string SelectLiveExercisesWithDaysNewestFirst = $"""
        SELECT {StoredPracticeItem.Columns}, ExerciseDay.Date, ExerciseDay.Correct, ExerciseDay.Wrong, Exercise.VocabularyId, Owner.CategoryId
        FROM Exercise
        {LiveExerciseFilter.JoinOwner}
        LEFT JOIN ExerciseDay ON ExerciseDay.ExerciseId = Exercise.Id
        WHERE Exercise.ExerciseType = $exerciseType
            AND {LiveExerciseFilter.Condition}
            AND Owner.IsCombined = 0
            AND Owner.IsArchived = 0
        ORDER BY Exercise.Id, ExerciseDay.Date DESC
        """;

    private const int DateColumn = 6;
    private const int CorrectColumn = 7;
    private const int WrongColumn = 8;
    private const int VocabularyIdColumn = 9;
    private const int CategoryIdColumn = 10;

    internal IReadOnlyList<SelectionCandidate> Load(string exerciseType)
    {
        var candidates = new List<(PracticeItem Item, long VocabularyId, long? CategoryId, ExerciseDayHistory History)>();
        SqliteCommands.ForEachRow(
            connection,
            SelectLiveExercisesWithDaysNewestFirst,
            reader =>
            {
                var id = reader.GetInt64(0);
                if (candidates.Count == 0 || candidates[^1].Item.Id != id)
                {
                    candidates.Add((
                        StoredPracticeItem.Read(reader),
                        reader.GetInt64(VocabularyIdColumn),
                        reader.IsDBNull(CategoryIdColumn) ? null : reader.GetInt64(CategoryIdColumn),
                        new ExerciseDayHistory()));
                }

                if (!reader.IsDBNull(DateColumn))
                {
                    candidates[^1].History.Add(reader.GetString(DateColumn), reader.GetInt32(CorrectColumn), reader.GetInt32(WrongColumn));
                }
            },
            null,
            new SqliteParameter("$exerciseType", exerciseType));
        return candidates
            .Select(candidate => candidate.History.Candidate(candidate.Item, candidate.VocabularyId, candidate.CategoryId))
            .ToList();
    }
}

internal sealed record SelectionCandidate(PracticeItem Item, long VocabularyId, long? CategoryId, double SuccessRate, int Attempts, DateOnly? LastPracticed);
