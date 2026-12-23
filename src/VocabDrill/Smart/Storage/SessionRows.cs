using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SessionRows(SqliteConnection connection)
{
    private const string Insert = """
        INSERT INTO Session (SavedAt, PracticeSeconds, ExerciseType, VocabularyId)
        VALUES ($savedAt, $practiceSeconds, $exerciseType, $vocabularyId)
        """;

    internal void Add(DateTime savedAtLocal, long practiceSeconds, string exerciseType, long? vocabularyId) =>
        SqliteCommands.Execute(
            connection,
            Insert,
            null,
            new SqliteParameter("$savedAt", savedAtLocal.ToString(IsoDate.LocalDateTimeFormat, CultureInfo.InvariantCulture)),
            new SqliteParameter("$practiceSeconds", practiceSeconds),
            new SqliteParameter("$exerciseType", exerciseType),
            SqliteCommands.NullableParameter("$vocabularyId", vocabularyId));
}
