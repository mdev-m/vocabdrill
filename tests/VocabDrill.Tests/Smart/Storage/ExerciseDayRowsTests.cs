using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class ExerciseDayRowsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private static readonly DateOnly Today = new(2026, 12, 23);

    private readonly TemporaryFolder _folder = new();

    private readonly SmartDatabase _database;

    private readonly long _cat;

    private readonly long _summer;

    public ExerciseDayRowsTests()
    {
        _database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, Clock)).Database;
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        _cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");
        _summer = SmartRows.InsertExercise(_database.Connection, food, 2, "summer", "été");
    }

    public void Dispose()
    {
        _database.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void AddAttempt_FirstCorrectOfDay_AddsRowWithCorrect1()
    {
        Rows().AddAttempt(_cat, Today, correct: true);

        Assert.Equal([new ExerciseDayRow(_cat, "2026-12-23", 1, 0)], Days());
    }

    [Fact]
    public void AddAttempt_FirstWrongOfDay_AddsRowWithWrong1()
    {
        Rows().AddAttempt(_cat, Today, correct: false);

        Assert.Equal([new ExerciseDayRow(_cat, "2026-12-23", 0, 1)], Days());
    }

    [Fact]
    public void AddAttempt_TwoCorrectSameDay_IncrementsCorrectOfOneRow()
    {
        Rows().AddAttempt(_cat, Today, correct: true);

        Rows().AddAttempt(_cat, Today, correct: true);

        Assert.Equal([new ExerciseDayRow(_cat, "2026-12-23", 2, 0)], Days());
    }

    [Fact]
    public void AddAttempt_CorrectThenWrongSameDay_KeepsCorrectAndIncrementsWrong()
    {
        Rows().AddAttempt(_cat, Today, correct: true);

        Rows().AddAttempt(_cat, Today, correct: false);

        Assert.Equal([new ExerciseDayRow(_cat, "2026-12-23", 1, 1)], Days());
    }

    [Fact]
    public void AddAttempt_ExistingRowOfDay_AddsToStoredCounts()
    {
        SmartRows.InsertExerciseDay(_database.Connection, new ExerciseDayRow(_cat, "2026-12-23", 5, 1));

        Rows().AddAttempt(_cat, Today, correct: false);

        Assert.Equal([new ExerciseDayRow(_cat, "2026-12-23", 5, 2)], Days());
    }

    [Fact]
    public void AddAttempt_NextDay_AddsSeparateRow()
    {
        Rows().AddAttempt(_cat, Today, correct: true);

        Rows().AddAttempt(_cat, Today.AddDays(1), correct: false);

        Assert.Equal(
            [new ExerciseDayRow(_cat, "2026-12-23", 1, 0), new ExerciseDayRow(_cat, "2026-12-24", 0, 1)],
            Days());
    }

    [Fact]
    public void AddAttempt_OtherExerciseSameDay_AddsSeparateRow()
    {
        Rows().AddAttempt(_cat, Today, correct: true);

        Rows().AddAttempt(_summer, Today, correct: true);

        Assert.Equal(
            [new ExerciseDayRow(_cat, "2026-12-23", 1, 0), new ExerciseDayRow(_summer, "2026-12-23", 1, 0)],
            Days());
    }

    [Fact]
    public void AddAttempt_SingleDigitMonthAndDay_StoresDateAsYearMonthDayWithLeadingZeros()
    {
        Rows().AddAttempt(_cat, new DateOnly(2027, 3, 4), correct: true);

        Assert.Equal("2027-03-04", Assert.Single(Days()).Date);
    }

    private ExerciseDayRows Rows() => new(_database.Connection);

    private IReadOnlyList<ExerciseDayRow> Days() => SmartRows.ExerciseDays(_database.Connection);
}
