using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class ExerciseDayRows(SqliteConnection connection)
{
    internal const string DateFormat = "yyyy-MM-dd";

    private const string Upsert = """
        INSERT INTO ExerciseDay (ExerciseId, Date, Correct, Wrong) VALUES ($exerciseId, $date, $correct, $wrong)
        ON CONFLICT (ExerciseId, Date) DO UPDATE SET Correct = Correct + excluded.Correct, Wrong = Wrong + excluded.Wrong
        """;

    internal void AddAttempt(long exerciseId, DateOnly date, bool correct) =>
        SqliteCommands.Execute(
            connection,
            Upsert,
            null,
            new SqliteParameter("$exerciseId", exerciseId),
            new SqliteParameter("$date", date.ToString(DateFormat, CultureInfo.InvariantCulture)),
            new SqliteParameter("$correct", correct ? 1 : 0),
            new SqliteParameter("$wrong", correct ? 0 : 1));
}
