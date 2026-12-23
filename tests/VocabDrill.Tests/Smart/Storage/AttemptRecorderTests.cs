using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class AttemptRecorderTests : IDisposable
{
    private readonly ManualTimeProvider _clock = new();

    private readonly TemporaryFolder _folder = new();

    private readonly SmartDatabase _database;

    private readonly PracticeItem _cat;

    private readonly PracticeItem _summer;

    public AttemptRecorderTests()
    {
        _clock.SetWallClock(new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero));
        _database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, _clock)).Database;
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        _cat = new PracticeItem(
            SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat"),
            new Exercise("cat", "chat"),
            SpokenSide.Translation);
        _summer = new PracticeItem(
            SmartRows.InsertExercise(_database.Connection, food, 2, "summer", "été"),
            new Exercise("summer", "été"),
            SpokenSide.Translation);
    }

    public void Dispose()
    {
        _database.Dispose();
        _folder.Dispose();
    }

    [Theory]
    [InlineData(true, 1, 0)]
    [InlineData(false, 0, 1)]
    public void Record_Answer_AddsAttemptOfExerciseForToday(bool correct, long expectedCorrect, long expectedWrong)
    {
        var recorder = Recorder(_cat, _summer);

        recorder.Record(_cat.Exercise, correct);

        Assert.Equal([new ExerciseDayRow(_cat.Id, "2026-12-23", expectedCorrect, expectedWrong)], Days());
    }

    [Fact]
    public void Record_SecondExercise_AddsAttemptOfItsId()
    {
        var recorder = Recorder(_cat, _summer);

        recorder.Record(_summer.Exercise, correct: true);

        Assert.Equal([new ExerciseDayRow(_summer.Id, "2026-12-23", 1, 0)], Days());
    }

    [Fact]
    public void Record_TwoExercisesWithSameText_AddsAttemptOfTheAnsweredOne()
    {
        var seasons = SmartRows.InsertSyncedVocabulary(_database.Connection, "0b1c2d3e", "seasons");
        var otherCat = new PracticeItem(
            SmartRows.InsertExercise(_database.Connection, seasons, 1, "cat", "chat"),
            new Exercise("cat", "chat"),
            SpokenSide.Translation);
        var recorder = Recorder(_cat, otherCat);

        recorder.Record(otherCat.Exercise, correct: true);

        Assert.Equal([new ExerciseDayRow(otherCat.Id, "2026-12-23", 1, 0)], Days());
    }

    [Fact]
    public void Record_SeveralAnswersSameDay_AddsThemToOneRow()
    {
        var recorder = Recorder(_cat, _summer);

        recorder.Record(_cat.Exercise, correct: false);
        recorder.Record(_cat.Exercise, correct: true);
        recorder.Record(_cat.Exercise, correct: true);

        Assert.Equal([new ExerciseDayRow(_cat.Id, "2026-12-23", 2, 1)], Days());
    }

    [Fact]
    public void Record_AnswerAfterMidnight_CountsForNewDate()
    {
        _clock.SetWallClock(new DateTimeOffset(2026, 12, 23, 23, 59, 30, TimeSpan.Zero));
        var recorder = Recorder(_cat, _summer);

        recorder.Record(_cat.Exercise, correct: true);
        _clock.Advance(TimeSpan.FromSeconds(40));
        recorder.Record(_cat.Exercise, correct: false);

        Assert.Equal(
            [new ExerciseDayRow(_cat.Id, "2026-12-23", 1, 0), new ExerciseDayRow(_cat.Id, "2026-12-24", 0, 1)],
            Days());
    }

    [Fact]
    public void Record_LocalDateAheadOfUtc_CountsForLocalDate()
    {
        _clock.Zone = TimeZoneInfo.CreateCustomTimeZone("UTC+03", TimeSpan.FromHours(3), "UTC+03", "UTC+03");
        _clock.SetWallClock(new DateTimeOffset(2026, 12, 23, 22, 30, 0, TimeSpan.Zero));
        var recorder = Recorder(_cat, _summer);

        recorder.Record(_cat.Exercise, correct: true);

        Assert.Equal([new ExerciseDayRow(_cat.Id, "2026-12-24", 1, 0)], Days());
    }

    [Fact]
    public void Record_DatabaseLockedByAnotherConnection_DoesNotThrowAndAddsNothing()
    {
        var recorder = Recorder(_cat, _summer);

        using (DatabaseLock.Hold(_database.Connection))
        {
            recorder.Record(_cat.Exercise, correct: true);
        }

        Assert.Empty(Days());
    }

    [Fact]
    public void Record_AfterLockReleased_AddsLaterAnswer()
    {
        var recorder = Recorder(_cat, _summer);
        using (DatabaseLock.Hold(_database.Connection))
        {
            recorder.Record(_cat.Exercise, correct: true);
        }

        recorder.Record(_cat.Exercise, correct: false);

        Assert.Equal([new ExerciseDayRow(_cat.Id, "2026-12-23", 0, 1)], Days());
    }

    private AttemptRecorder Recorder(params PracticeItem[] items) => new(_database.Connection, _clock, items);

    private IReadOnlyList<ExerciseDayRow> Days() => SmartRows.ExerciseDays(_database.Connection);
}
