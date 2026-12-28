using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class VocabularySummaryRows(SqliteConnection connection)
{
    private const string WithLiveExercise = $"""
        WITH LiveExercise AS (
            SELECT Exercise.Id, Exercise.VocabularyId FROM Exercise
            {LiveExerciseFilter.JoinOwner}
            WHERE {LiveExerciseFilter.Condition}
        )
        """;
    private const string SelectLiveMembership = WithLiveExercise + """
        ,
        Membership AS (
            SELECT VocabularyId, Id AS ExerciseId FROM LiveExercise
            UNION ALL
            SELECT CombinedExercise.VocabularyId, CombinedExercise.ExerciseId FROM CombinedExercise
            JOIN LiveExercise ON LiveExercise.Id = CombinedExercise.ExerciseId
        )
        SELECT Vocabulary.Id, Membership.ExerciseId FROM Vocabulary
        LEFT JOIN Membership ON Membership.VocabularyId = Vocabulary.Id
        """;
    private const string SelectLiveDaysNewestFirst = WithLiveExercise + """
        SELECT ExerciseDay.ExerciseId, ExerciseDay.Date, ExerciseDay.Correct, ExerciseDay.Wrong FROM ExerciseDay
        JOIN LiveExercise ON LiveExercise.Id = ExerciseDay.ExerciseId
        ORDER BY ExerciseDay.ExerciseId DESC, ExerciseDay.Date DESC
        """;

    internal IReadOnlyDictionary<long, VocabularySummary> Load()
    {
        var histories = LoadHistories();
        return SqliteCommands.Query(
                connection,
                SelectLiveMembership,
                null,
                reader => (VocabularyId: reader.GetInt64(0), ExerciseId: reader.IsDBNull(1) ? (long?)null : reader.GetInt64(1)))
            .GroupBy(row => row.VocabularyId)
            .ToDictionary(
                group => group.Key,
                group => Summary(group
                    .Where(row => row.ExerciseId is not null)
                    .Select(row => histories.GetValueOrDefault(row.ExerciseId!.Value) ?? new ExerciseDayHistory())
                    .ToList()));
    }

    private Dictionary<long, ExerciseDayHistory> LoadHistories()
    {
        var histories = new Dictionary<long, ExerciseDayHistory>();
        SqliteCommands.ForEachRow(
            connection,
            SelectLiveDaysNewestFirst,
            reader =>
            {
                var exerciseId = reader.GetInt64(0);
                if (!histories.TryGetValue(exerciseId, out var history))
                {
                    history = new ExerciseDayHistory();
                    histories[exerciseId] = history;
                }

                history.Add(reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3));
            });
        return histories;
    }

    private static VocabularySummary Summary(List<ExerciseDayHistory> exercises) =>
        new(
            exercises.Count,
            SuccessRates.VocabularyRate(exercises.Select(exercise => exercise.Rate)),
            exercises.Select(exercise => exercise.Repetitions).DefaultIfEmpty().Min(),
            exercises.Max(exercise => exercise.LastPracticed));
}
