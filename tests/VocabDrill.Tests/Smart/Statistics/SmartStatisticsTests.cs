using System.Globalization;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SmartStatisticsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private static readonly DateOnly Wednesday = new(2026, 12, 23);

    private readonly TemporaryFolder _folder = new();

    private readonly SmartDatabase _database;

    public SmartStatisticsTests()
    {
        _database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, Clock)).Database;
    }

    public void Dispose()
    {
        _database.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void Totals_NoSessionsAndNoRecords_ReturnsZeros()
    {
        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(0, 0, 0), totals);
    }

    [Fact]
    public void Totals_OneSessionToday_ReturnsItsSecondsForTodayWeekAndTotal()
    {
        AddSession("2026-12-23T14:30:05", 754);

        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(754, 754, 754), totals);
    }

    [Fact]
    public void Totals_TwoSessionsToday_ReturnsTheirSum()
    {
        AddSession("2026-12-23T09:00:00", 300);
        AddSession("2026-12-23T18:00:00", 450);

        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(750, 750, 750), totals);
    }

    [Theory]
    [InlineData("2026-12-23T00:00:00")]
    [InlineData("2026-12-23T23:59:59")]
    public void Totals_SessionAtEdgeOfToday_CountsForToday(string savedAt)
    {
        AddSession(savedAt, 120);

        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(120, 120, 120), totals);
    }

    [Theory]
    [InlineData("2026-12-22T23:59:59")]
    [InlineData("2026-12-24T00:00:00")]
    public void Totals_SessionOfAnotherDayOfThisWeek_CountsForWeekNotToday(string savedAt)
    {
        AddSession(savedAt, 120);

        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(0, 120, 120), totals);
    }

    [Fact]
    public void Totals_SessionOnMondayOfThisWeek_CountsForWeek()
    {
        AddSession("2026-12-21T00:00:00", 120);

        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(0, 120, 120), totals);
    }

    [Fact]
    public void Totals_SessionOnSundayOfLastWeek_CountsForTotalOnly()
    {
        AddSession("2026-12-20T23:59:59", 120);

        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(0, 0, 120), totals);
    }

    [Fact]
    public void Totals_TodayIsSundayWithSessionsOnMondayAndSunday_CountsBothForWeek()
    {
        AddSession("2026-12-21T00:00:00", 100);
        AddSession("2026-12-27T23:59:59", 20);

        var totals = SmartStatistics.Totals(_database, [], new DateOnly(2026, 12, 27));

        Assert.Equal(new PracticeTotals(20, 120, 120), totals);
    }

    [Fact]
    public void Totals_TodayIsMondayWithSessionOnSundayBefore_DoesNotCountItForWeek()
    {
        AddSession("2026-12-20T23:59:59", 100);
        AddSession("2026-12-21T00:00:00", 20);

        var totals = SmartStatistics.Totals(_database, [], new DateOnly(2026, 12, 21));

        Assert.Equal(new PracticeTotals(20, 20, 120), totals);
    }

    [Fact]
    public void Totals_SessionAfterThisWeek_CountsForTotalOnly()
    {
        AddSession("2026-12-28T00:00:00", 120);

        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(0, 0, 120), totals);
    }

    [Fact]
    public void Totals_SessionsOfEarlierYears_CountForTotal()
    {
        AddSession("2024-03-04T10:00:00", 1000);
        AddSession("2025-12-23T10:00:00", 200);
        AddSession("2026-12-23T10:00:00", 30);

        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(30, 30, 1230), totals);
    }

    [Fact]
    public void Totals_SessionsAboveIntMaxValue_ReturnsExactTotal()
    {
        AddSession("2026-12-23T10:00:00", int.MaxValue);
        AddSession("2026-12-23T11:00:00", int.MaxValue);

        var totals = SmartStatistics.Totals(_database, [], Wednesday);

        Assert.Equal(new PracticeTotals(4_294_967_294, 4_294_967_294, 4_294_967_294), totals);
    }

    [Fact]
    public void Totals_OnlyStatisticsRecords_ReturnsTotalsOfStatisticsJson()
    {
        StatisticsRecord[] records =
        [
            Record("7f3a9c2e", 1840, ("2026-12-23", 600), ("2026-12-21", 360), ("2026-12-20", 880)),
            Record("0b4d1e85", 61),
        ];

        var totals = SmartStatistics.Totals(_database, records, Wednesday);

        Assert.Equal(new PracticeTotals(600, 960, 1901), totals);
    }

    [Fact]
    public void Totals_SessionsAndStatisticsRecords_AddsBothSources()
    {
        AddSession("2026-12-23T14:30:05", 754);
        AddSession("2026-12-22T09:00:00", 100);
        AddSession("2026-12-20T09:00:00", 40);
        StatisticsRecord[] records = [Record("7f3a9c2e", 1840, ("2026-12-23", 600), ("2026-12-21", 360), ("2026-12-20", 880))];

        var totals = SmartStatistics.Totals(_database, records, Wednesday);

        Assert.Equal(new PracticeTotals(1354, 1814, 2734), totals);
    }

    [Fact]
    public void Totals_SessionAndStatisticsRecordOnSameDayOfThisWeek_AddsThemForThatDay()
    {
        AddSession("2026-12-22T09:00:00", 100);
        StatisticsRecord[] records = [Record("7f3a9c2e", 300, ("2026-12-22", 300))];

        var totals = SmartStatistics.Totals(_database, records, Wednesday);

        Assert.Equal(new PracticeTotals(0, 400, 400), totals);
    }

    [Fact]
    public void Totals_SessionAndStatisticsRecordToday_AddsThemForToday()
    {
        AddSession("2026-12-23T09:00:00", 100);
        StatisticsRecord[] records = [Record("7f3a9c2e", 300, ("2026-12-23", 300))];

        var totals = SmartStatistics.Totals(_database, records, Wednesday);

        Assert.Equal(new PracticeTotals(400, 400, 400), totals);
    }

    [Fact]
    public void PracticeDays_NoSessionsAndNoRecords_ReturnsEmpty()
    {
        var days = SmartStatistics.PracticeDays(_database, []);

        Assert.Empty(days);
    }

    [Fact]
    public void PracticeDays_OneSession_ReturnsItsLocalDateAndSeconds()
    {
        AddSession("2026-12-23T14:30:05", 754);

        var days = SmartStatistics.PracticeDays(_database, []);

        Assert.Equal([new DayPractice(new DateOnly(2026, 12, 23), 754)], days);
    }

    [Fact]
    public void PracticeDays_TwoSessionsOnOneDate_ReturnsTheirSum()
    {
        AddSession("2026-12-23T00:00:00", 300);
        AddSession("2026-12-23T23:59:59", 450);

        var days = SmartStatistics.PracticeDays(_database, []);

        Assert.Equal([new DayPractice(new DateOnly(2026, 12, 23), 750)], days);
    }

    [Fact]
    public void PracticeDays_OnlyStatisticsRecords_ReturnsDaysOfAllRecordsSummedByDate()
    {
        StatisticsRecord[] records =
        [
            Record("7f3a9c2e", 1840, ("2026-12-23", 600), ("2026-12-21", 360)),
            Record("0b4d1e85", 900, ("2026-12-21", 40)),
        ];

        var days = SmartStatistics.PracticeDays(_database, records);

        Assert.Equal([new DayPractice(new DateOnly(2026, 12, 23), 600), new DayPractice(new DateOnly(2026, 12, 21), 400)], days);
    }

    [Fact]
    public void PracticeDays_SessionAndStatisticsRecordOnSameDate_ReturnsOneDayWithTheirSum()
    {
        AddSession("2026-12-22T09:00:00", 100);
        StatisticsRecord[] records = [Record("7f3a9c2e", 300, ("2026-12-22", 300))];

        var days = SmartStatistics.PracticeDays(_database, records);

        Assert.Equal([new DayPractice(new DateOnly(2026, 12, 22), 400)], days);
    }

    [Fact]
    public void PracticeDays_SessionsAndRecordsOnDifferentDates_ReturnsNewestFirst()
    {
        AddSession("2026-12-20T09:00:00", 40);
        AddSession("2026-12-23T09:00:00", 754);
        StatisticsRecord[] records = [Record("7f3a9c2e", 1840, ("2025-12-31", 600), ("2026-12-21", 360))];

        var days = SmartStatistics.PracticeDays(_database, records);

        Assert.Equal(
            [
                new DayPractice(new DateOnly(2026, 12, 23), 754),
                new DayPractice(new DateOnly(2026, 12, 21), 360),
                new DayPractice(new DateOnly(2026, 12, 20), 40),
                new DayPractice(new DateOnly(2025, 12, 31), 600),
            ],
            days);
    }

    [Fact]
    public void PracticeDays_SessionOfZeroSecondsAndRecordDayOfZeroSeconds_ReturnsNoRowForThem()
    {
        AddSession("2026-12-23T09:00:00", 0);
        AddSession("2026-12-22T09:00:00", 61);
        StatisticsRecord[] records = [Record("7f3a9c2e", 0, ("2026-12-21", 0))];

        var days = SmartStatistics.PracticeDays(_database, records);

        Assert.Equal([new DayPractice(new DateOnly(2026, 12, 22), 61)], days);
    }

    [Fact]
    public void PracticeDays_SessionsAboveIntMaxValueOnOneDate_ReturnsExactSum()
    {
        AddSession("2026-12-23T10:00:00", int.MaxValue);
        AddSession("2026-12-23T11:00:00", int.MaxValue);

        var days = SmartStatistics.PracticeDays(_database, []);

        Assert.Equal([new DayPractice(new DateOnly(2026, 12, 23), 4_294_967_294)], days);
    }

    private static StatisticsRecord Record(string fileId, long totalSeconds, params (string Date, long Seconds)[] days) =>
        new(
            fileId,
            1,
            totalSeconds,
            days.Length == 0 ? null : days.ToDictionary(day => DateOnly.ParseExact(day.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture), day => day.Seconds));

    private void AddSession(string savedAt, long practiceSeconds) =>
        SmartRows.InsertSession(_database.Connection, savedAt, practiceSeconds);
}
