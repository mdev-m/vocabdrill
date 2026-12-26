using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class StoredPracticeItem
{
    internal const string Columns =
        "Exercise.Id, Exercise.Original, Exercise.Translation, Exercise.Tip, Exercise.Recording, Exercise.SpokenSide, Exercise.ExerciseType";

    internal const int ColumnCount = 7;

    internal static PracticeItem Read(SqliteDataReader reader) =>
        new(
            reader.GetInt64(0),
            new Exercise(
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                StoredExerciseType.Parse(reader.GetString(6))),
            StoredSpokenSide.Parse(reader.GetString(5)));
}
