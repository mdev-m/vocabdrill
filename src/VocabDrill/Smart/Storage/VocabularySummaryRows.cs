using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class VocabularySummaryRows(SqliteConnection connection)
{
    private const string LiveExercise = """
        WITH LiveExercise AS (
            SELECT Exercise.Id, Exercise.VocabularyId FROM Exercise
            JOIN Vocabulary Owner ON Owner.Id = Exercise.VocabularyId
            WHERE Exercise.IsRemoved = 0 AND Owner.IsMissing = 0
        )
        """;
    private const string SelectLiveMembership = LiveExercise + """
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
    private const string SelectLiveDaysNewestFirst = LiveExercise + """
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
                    .Select(row => histories.GetValueOrDefault(row.ExerciseId!.Value, ExerciseHistory.Unpracticed))
                    .ToList()));
    }

    private Dictionary<long, ExerciseHistory> LoadHistories()
    {
        var days = new Dictionary<long, (SuccessRates.NewestFirstDays Days, DateOnly LastPracticed)>();
        SuccessRates.NewestFirstDays? current = null;
        var currentId = 0L;
        SqliteCommands.ForEachRow(
            connection,
            SelectLiveDaysNewestFirst,
            reader =>
            {
                var exerciseId = reader.GetInt64(0);
                if (current is null || exerciseId != currentId)
                {
                    current = new SuccessRates.NewestFirstDays();
                    currentId = exerciseId;
                    days[exerciseId] = (current, DateOnly.ParseExact(reader.GetString(1), IsoDate.Format, CultureInfo.InvariantCulture));
                }

                current.Add(reader.GetInt32(2), reader.GetInt32(3));
            });
        return days.ToDictionary(pair => pair.Key, pair => new ExerciseHistory(pair.Value.Days.Rate, pair.Value.LastPracticed));
    }

    private static VocabularySummary Summary(List<ExerciseHistory> exercises) =>
        new(
            exercises.Count,
            SuccessRates.VocabularyRate(exercises.Select(exercise => exercise.Rate)),
            exercises.Max(exercise => exercise.LastPracticed));

    private sealed record ExerciseHistory(double Rate, DateOnly? LastPracticed)
    {
        internal static ExerciseHistory Unpracticed { get; } = new(0d, null);
    }
}
