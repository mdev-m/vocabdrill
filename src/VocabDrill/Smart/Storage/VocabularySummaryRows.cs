using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class VocabularySummaryRows(SqliteConnection connection)
{
    private const string SelectLiveMembership = """
        WITH LiveExercise AS (
            SELECT Exercise.Id, Exercise.VocabularyId FROM Exercise
            JOIN Vocabulary Owner ON Owner.Id = Exercise.VocabularyId
            WHERE Exercise.IsRemoved = 0 AND Owner.IsMissing = 0
        ),
        Membership AS (
            SELECT VocabularyId, Id AS ExerciseId FROM LiveExercise
            UNION ALL
            SELECT CombinedExercise.VocabularyId, CombinedExercise.ExerciseId FROM CombinedExercise
            JOIN LiveExercise ON LiveExercise.Id = CombinedExercise.ExerciseId
        )
        SELECT Vocabulary.Id, Membership.ExerciseId FROM Vocabulary
        LEFT JOIN Membership ON Membership.VocabularyId = Vocabulary.Id
        """;
    private const string SelectDays = "SELECT ExerciseId, Date, Correct, Wrong FROM ExerciseDay";

    internal IReadOnlyDictionary<long, VocabularySummary> Load()
    {
        var days = SqliteCommands.Query(
                connection,
                SelectDays,
                null,
                reader => (
                    ExerciseId: reader.GetInt64(0),
                    Day: new AttemptDay(
                        DateOnly.ParseExact(reader.GetString(1), ExerciseDayRows.DateFormat, CultureInfo.InvariantCulture),
                        reader.GetInt32(2),
                        reader.GetInt32(3))))
            .ToLookup(row => row.ExerciseId, row => row.Day);
        return SqliteCommands.Query(
                connection,
                SelectLiveMembership,
                null,
                reader => (VocabularyId: reader.GetInt64(0), ExerciseId: reader.IsDBNull(1) ? (long?)null : reader.GetInt64(1)))
            .GroupBy(row => row.VocabularyId)
            .ToDictionary(
                group => group.Key,
                group => Summary(group.Where(row => row.ExerciseId is not null).Select(row => days[row.ExerciseId!.Value]).ToList()));
    }

    private static VocabularySummary Summary(List<IEnumerable<AttemptDay>> exercises) =>
        new(
            exercises.Count,
            SuccessRates.VocabularyRate(exercises.Select(SuccessRates.ExerciseRate)),
            exercises.SelectMany(days => days).Select(day => (DateOnly?)day.Date).Max());
}
