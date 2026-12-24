using Microsoft.Data.Sqlite;

namespace VocabDrill.Tests.Support;

internal static class AppSmartDatabase
{
    internal static string DatabasePath(this TemporaryFolder folder) => Path.Combine(folder.Path, ".vocabdrill", "vocabdrill.db");

    internal static SmartDatabase OpenSmartDatabase(this TemporaryFolder folder, TimeProvider clock) =>
        Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(folder.Path, clock)).Database;

    internal static void AddCombined(this TemporaryFolder folder, TimeProvider clock, params (string Original, long Position)[] members)
    {
        using var database = folder.OpenSmartDatabase(clock);
        ContentSync.Run(database, folder.Path, new ScriptedIds().Next);
        var exercises = SmartRows.Exercises(database.Connection);
        var category = SmartRows.InsertCombinedCategory(database.Connection, isCollapsed: false);
        var combined = SmartRows.InsertCombinedVocabulary(database.Connection, "animals Combined 1", category);
        foreach (var (original, position) in members)
        {
            SmartRows.InsertCombinedExercise(database.Connection, combined, exercises.Single(exercise => exercise.Original == original).Id, position);
        }
    }

    internal static void AddDays(this TemporaryFolder folder, TimeProvider clock, params (string Original, string Date, long Correct, long Wrong)[] days)
    {
        using var database = folder.OpenSmartDatabase(clock);
        ContentSync.Run(database, folder.Path, new ScriptedIds().Next);
        var exercises = SmartRows.Exercises(database.Connection);
        foreach (var (original, date, correct, wrong) in days)
        {
            SmartRows.InsertDay(database.Connection, exercises.Single(exercise => exercise.Original == original).Id, date, correct, wrong);
        }
    }

    internal static void AddSession(this TemporaryFolder folder, TimeProvider clock, string savedAt, long practiceSeconds)
    {
        using var database = folder.OpenSmartDatabase(clock);
        SmartRows.InsertSession(database.Connection, savedAt, practiceSeconds);
    }

    internal static void FailCombinedExerciseInserts(this TemporaryFolder folder)
    {
        using var connection = SqliteFile.Open(folder.DatabasePath());
        SmartRows.FailCombinedExerciseInserts(connection);
    }

    internal static T Stored<T>(this TemporaryFolder folder, Func<SqliteConnection, T> read)
    {
        using var connection = SqliteFile.Open(folder.DatabasePath());
        return read(connection);
    }

    internal static IReadOnlyList<SessionRow> StoredSessions(this TemporaryFolder folder) => folder.Stored(SmartRows.Sessions);

    internal static IReadOnlyList<ExerciseDayRow> StoredExerciseDays(this TemporaryFolder folder) => folder.Stored(SmartRows.ExerciseDays);

    internal static IReadOnlyList<CombinedExerciseRow> StoredCombinedExercises(this TemporaryFolder folder) => folder.Stored(SmartRows.CombinedExercises);

    internal static IReadOnlyList<VocabularyRow> StoredCombinedVocabularies(this TemporaryFolder folder) =>
        [.. folder.Stored(SmartRows.Vocabularies).Where(vocabulary => vocabulary.IsCombined)];

    internal static long StoredExerciseId(this TemporaryFolder folder, string original) =>
        folder.Stored(SmartRows.Exercises).Single(exercise => exercise.Original == original).Id;

    internal static long StoredVocabularyId(this TemporaryFolder folder, string name) =>
        folder.Stored(SmartRows.Vocabularies).Single(vocabulary => vocabulary.Name == name).Id;
}
