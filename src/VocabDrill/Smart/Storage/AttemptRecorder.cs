using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class AttemptRecorder(SqliteConnection connection, TimeProvider timeProvider, IReadOnlyList<PracticeItem> items)
{
    private readonly ExerciseDayRows _days = new(connection);
    private readonly Dictionary<Exercise, long> _ids = PracticeItemLookup.ByExercise(items, item => item.Id);

    internal void Record(Exercise exercise, bool correct) =>
        DatabaseWrites.SkipOnFailure(() => _days.AddAttempt(_ids[exercise], timeProvider.LocalToday(), correct));
}
