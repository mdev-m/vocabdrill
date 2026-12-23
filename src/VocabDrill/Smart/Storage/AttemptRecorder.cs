using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class AttemptRecorder(SqliteConnection connection, TimeProvider timeProvider, IReadOnlyList<PracticeItem> items)
{
    private readonly ExerciseDayRows _days = new(connection);

    internal void Record(Exercise exercise, bool correct) =>
        DatabaseWrites.SkipOnFailure(() => _days.AddAttempt(IdOf(exercise), timeProvider.LocalToday(), correct));

    private long IdOf(Exercise exercise) => items.First(item => ReferenceEquals(item.Exercise, exercise)).Id;
}
