using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill.Tests.Support;

internal sealed record VocabularyRow(
    long Id,
    string FileId,
    string Name,
    long? CategoryId,
    bool IsCombined,
    bool IsArchived,
    bool IsMissing,
    string Path,
    string Notes,
    long Size,
    long Modified,
    bool ReadFailed);

internal sealed record CategoryRow(long Id, string Name, bool IsCombined, bool IsCollapsed);

internal sealed record ExerciseRow(
    long Id,
    long VocabularyId,
    long Position,
    string Original,
    string Translation,
    string Tip,
    string Recording,
    string SpokenSide,
    string ExerciseType,
    string Metadata,
    bool IsRemoved);

internal sealed record ExerciseDayRow(long ExerciseId, string Date, long Correct, long Wrong);

internal sealed record SessionRow(string SavedAt, long PracticeSeconds, string ExerciseType, long? VocabularyId);

internal static class SmartRows
{
    public static IReadOnlyList<VocabularyRow> Vocabularies(SqliteConnection connection) =>
        SqliteFile.Rows(
            connection,
            "SELECT Id, FileId, Name, CategoryId, IsCombined, IsArchived, IsMissing, Path, Notes, Size, Modified, ReadFailed FROM Vocabulary ORDER BY Id",
            reader => new VocabularyRow(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt64(3),
                reader.GetInt64(4) != 0,
                reader.GetInt64(5) != 0,
                reader.GetInt64(6) != 0,
                reader.GetString(7),
                reader.GetString(8),
                reader.GetInt64(9),
                reader.GetInt64(10),
                reader.GetInt64(11) != 0));

    public static IReadOnlyList<CategoryRow> Categories(SqliteConnection connection) =>
        SqliteFile.Rows(
            connection,
            "SELECT Id, Name, IsCombined, IsCollapsed FROM Category ORDER BY Id",
            reader => new CategoryRow(reader.GetInt64(0), reader.GetString(1), reader.GetInt64(2) != 0, reader.GetInt64(3) != 0));

    public static IReadOnlyList<ExerciseRow> Exercises(SqliteConnection connection) =>
        SqliteFile.Rows(
            connection,
            """
            SELECT Id, VocabularyId, Position, Original, Translation, Tip, Recording, SpokenSide, ExerciseType, Metadata, IsRemoved
            FROM Exercise ORDER BY Id
            """,
            reader => new ExerciseRow(
                reader.GetInt64(0),
                reader.GetInt64(1),
                reader.GetInt64(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7),
                reader.GetString(8),
                reader.GetString(9),
                reader.GetInt64(10) != 0));

    public static IReadOnlyList<ExerciseDayRow> ExerciseDays(SqliteConnection connection) =>
        SqliteFile.Rows(
            connection,
            "SELECT ExerciseId, Date, Correct, Wrong FROM ExerciseDay ORDER BY ExerciseId, Date",
            reader => new ExerciseDayRow(reader.GetInt64(0), reader.GetString(1), reader.GetInt64(2), reader.GetInt64(3)));

    public static IReadOnlyList<string> CategoryNames(SqliteConnection connection) =>
        SqliteFile.Strings(connection, "SELECT Name FROM Category ORDER BY Id");

    public static long InsertCategory(SqliteConnection connection, string name, bool isCollapsed = false) =>
        SqliteFile.Scalar(
            connection,
            "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ($name, 0, $isCollapsed) RETURNING Id",
            ("$name", name),
            ("$isCollapsed", isCollapsed));

    public static long InsertCombinedCategory(SqliteConnection connection, bool isCollapsed = true) =>
        SqliteFile.Scalar(
            connection,
            "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ('Combined', 1, $isCollapsed) RETURNING Id",
            ("$isCollapsed", isCollapsed));

    public static long InsertCombinedVocabulary(
        SqliteConnection connection,
        string name,
        long? categoryId = null,
        bool isArchived = false) =>
        SqliteFile.Scalar(
            connection,
            """
            INSERT INTO Vocabulary (FileId, Name, CategoryId, Notes, IsCombined, IsArchived, IsMissing, Path, Size, Modified, ReadFailed)
            VALUES ('', $name, $categoryId, '', 1, $isArchived, 0, '', 0, 0, 0) RETURNING Id
            """,
            ("$name", name),
            ("$categoryId", (object?)categoryId ?? DBNull.Value),
            ("$isArchived", isArchived));

    public static long InsertSyncedVocabularyAt(
        SqliteConnection connection,
        string fileId,
        string path,
        long? categoryId,
        bool isArchived = false,
        bool isMissing = false) =>
        SqliteFile.Scalar(
            connection,
            """
            INSERT INTO Vocabulary (FileId, Name, CategoryId, Notes, IsCombined, IsArchived, IsMissing, Path, Size, Modified, ReadFailed)
            VALUES ($fileId, $name, $categoryId, '', 0, $isArchived, $isMissing, $path, 0, 0, 0) RETURNING Id
            """,
            ("$fileId", fileId),
            ("$name", Path.GetFileNameWithoutExtension(path)),
            ("$categoryId", (object?)categoryId ?? DBNull.Value),
            ("$isArchived", isArchived),
            ("$isMissing", isMissing),
            ("$path", path));

    public static long InsertSyncedVocabulary(
        SqliteConnection connection,
        string fileId,
        string name,
        bool isArchived = false,
        bool isMissing = false) =>
        SqliteFile.Scalar(
            connection,
            """
            INSERT INTO Vocabulary (FileId, Name, CategoryId, Notes, IsCombined, IsArchived, IsMissing, Path, Size, Modified, ReadFailed)
            VALUES ($fileId, $name, NULL, '', 0, $isArchived, $isMissing, $name || '.txt', 0, 0, 0) RETURNING Id
            """,
            ("$fileId", fileId),
            ("$name", name),
            ("$isArchived", isArchived),
            ("$isMissing", isMissing));

    public static long InsertFood(SqliteConnection connection, bool isArchived = false, bool isMissing = false) =>
        InsertSyncedVocabulary(connection, "7f3a9c2e", "food", isArchived, isMissing);

    public static long InsertSeasons(SqliteConnection connection, bool isArchived = false, bool isMissing = false) =>
        InsertSyncedVocabulary(connection, "0b1c2d3e", "seasons", isArchived, isMissing);

    public static long InsertExercise(
        SqliteConnection connection,
        long vocabularyId,
        long position,
        string original,
        string translation,
        bool isRemoved = false,
        string tip = "",
        string recording = "",
        string spokenSide = "translation",
        string exerciseType = "Translation") =>
        SqliteFile.Scalar(
            connection,
            """
            INSERT INTO Exercise (VocabularyId, Position, Original, Translation, Tip, Recording, SpokenSide, ExerciseType, Metadata, IsRemoved)
            VALUES ($vocabularyId, $position, $original, $translation, $tip, $recording, $spokenSide, $exerciseType, '', $isRemoved) RETURNING Id
            """,
            ("$vocabularyId", vocabularyId),
            ("$position", position),
            ("$original", original),
            ("$translation", translation),
            ("$isRemoved", isRemoved),
            ("$tip", tip),
            ("$recording", recording),
            ("$spokenSide", spokenSide),
            ("$exerciseType", exerciseType));

    public static void SetNotes(SqliteConnection connection, long vocabularyId, string notes) =>
        SqliteFile.Execute(
            connection,
            "UPDATE Vocabulary SET Notes = $notes WHERE Id = $id",
            ("$notes", notes),
            ("$id", vocabularyId));

    public static void InsertCombinedExercise(SqliteConnection connection, long vocabularyId, long exerciseId, long position) =>
        SqliteFile.Execute(
            connection,
            "INSERT INTO CombinedExercise (VocabularyId, ExerciseId, Position) VALUES ($vocabularyId, $exerciseId, $position)",
            ("$vocabularyId", vocabularyId),
            ("$exerciseId", exerciseId),
            ("$position", position));

    public static void InsertExerciseDay(SqliteConnection connection, ExerciseDayRow day) =>
        SqliteFile.Execute(
            connection,
            "INSERT INTO ExerciseDay (ExerciseId, Date, Correct, Wrong) VALUES ($exercise, $date, $correct, $wrong)",
            ("$exercise", day.ExerciseId),
            ("$date", day.Date),
            ("$correct", day.Correct),
            ("$wrong", day.Wrong));

    public static void InsertDay(SqliteConnection connection, long exerciseId, string date, long correct, long wrong) =>
        InsertExerciseDay(connection, new ExerciseDayRow(exerciseId, date, correct, wrong));

    public static void InsertDay(SqliteConnection connection, long exerciseId, DateOnly date, long correct, long wrong) =>
        InsertDay(connection, exerciseId, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), correct, wrong);

    public static IReadOnlyList<SessionRow> Sessions(SqliteConnection connection) =>
        SqliteFile.Rows(
            connection,
            "SELECT SavedAt, PracticeSeconds, ExerciseType, VocabularyId FROM Session ORDER BY Id",
            reader => new SessionRow(
                reader.GetString(0),
                reader.GetInt64(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt64(3)));

    public static void InsertSession(SqliteConnection connection, string savedAt, long practiceSeconds) =>
        SqliteFile.Execute(
            connection,
            "INSERT INTO Session (SavedAt, PracticeSeconds, ExerciseType, VocabularyId) VALUES ($savedAt, $seconds, 'Translation', NULL)",
            ("$savedAt", savedAt),
            ("$seconds", practiceSeconds));

    public static IReadOnlyList<CombinedExerciseRow> CombinedExercises(SqliteConnection connection) =>
        SqliteFile.Rows(
            connection,
            "SELECT VocabularyId, ExerciseId, Position FROM CombinedExercise ORDER BY VocabularyId, Position",
            reader => new CombinedExerciseRow(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2)));

    public static void FailCombinedExerciseInserts(SqliteConnection connection) =>
        SqliteFile.Execute(
            connection,
            "CREATE TRIGGER FailCombinedExercise BEFORE INSERT ON CombinedExercise BEGIN SELECT RAISE(ABORT, 'failed'); END");
}

internal sealed record CombinedExerciseRow(long VocabularyId, long ExerciseId, long Position);
