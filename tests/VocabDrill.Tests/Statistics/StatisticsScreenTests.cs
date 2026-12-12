using System.Globalization;

namespace VocabDrill.Tests;

public sealed class StatisticsScreenTests
{
    private const string SeparatorLine = "================================== STATISTICS ==================================";

    private const string HeaderLine = "Date        Day        Practice time";

    private const string Underline = "________________________________________________________________________________";

    private const string ReturnLine = "Press Esc or Enter to return to the menu.";

    private static readonly DateOnly NewestDate = new(2026, 12, 11);

    [Fact]
    public void Render_SpecScreenExample_ReturnsExampleLines()
    {
        DayPractice[] days =
        [
            new(new DateOnly(2026, 12, 11), 3900),
            new(new DateOnly(2026, 12, 10), 2700),
            new(new DateOnly(2026, 12, 7), 1200),
        ];

        var lines = StatisticsScreen.Render(days, 91200, 0);

        Assert.Equal(
            [
                SeparatorLine,
                HeaderLine,
                Underline,
                "2026-12-11  Friday     1 hour, 5 minutes",
                "2026-12-10  Thursday   45 minutes",
                "2026-12-07  Monday     20 minutes",
                "Earlier                23 hours, 10 minutes",
                "",
                "Total practice time: 25 hours, 20 minutes",
                ReturnLine,
            ],
            lines);
    }

    [Fact]
    public void Render_ExampleRecords_ReturnsExampleScreen()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 1, 900, Days: new Dictionary<DateOnly, long>
            {
                [new DateOnly(2026, 12, 2)] = 30,
                [new DateOnly(2026, 12, 4)] = 600,
            }),
            new("0b4d1e85", 2, 7200, Days: new Dictionary<DateOnly, long>
            {
                [new DateOnly(2026, 11, 29)] = 0,
                [new DateOnly(2026, 12, 4)] = 1200,
            }),
        ];

        var lines = StatisticsScreen.Render(StatisticsModule.PracticeDays(records), 8100, 0);

        Assert.Equal(
            [
                SeparatorLine,
                HeaderLine,
                Underline,
                "2026-12-04  Friday     30 minutes",
                "2026-12-02  Wednesday  0 minutes",
                "Earlier                1 hour, 44 minutes",
                "",
                "Total practice time: 2 hours, 15 minutes",
                ReturnLine,
            ],
            lines);
    }

    [Fact]
    public void Render_NoDays_ShowsNoPracticeInListArea()
    {
        var lines = StatisticsScreen.Render([], 0, 0);

        Assert.Equal(
            [
                SeparatorLine,
                HeaderLine,
                Underline,
                "No practice yet.",
                "",
                "Total practice time: 0 minutes",
                ReturnLine,
            ],
            lines);
    }

    [Fact]
    public void Render_NoDaysWithTotalTime_ShowsOnlyEarlierRowWithoutNoPractice()
    {
        var lines = StatisticsScreen.Render([], 1840, 0);

        Assert.Equal(
            [
                SeparatorLine,
                HeaderLine,
                Underline,
                "Earlier                30 minutes",
                "",
                "Total practice time: 30 minutes",
                ReturnLine,
            ],
            lines);
    }

    [Theory]
    [InlineData(2026, 12, 7, "2026-12-07  Monday     10 minutes")]
    [InlineData(2026, 12, 8, "2026-12-08  Tuesday    10 minutes")]
    [InlineData(2026, 12, 9, "2026-12-09  Wednesday  10 minutes")]
    [InlineData(2026, 12, 10, "2026-12-10  Thursday   10 minutes")]
    [InlineData(2026, 12, 11, "2026-12-11  Friday     10 minutes")]
    [InlineData(2026, 12, 12, "2026-12-12  Saturday   10 minutes")]
    [InlineData(2026, 12, 13, "2026-12-13  Sunday     10 minutes")]
    public void Render_OneDay_ShowsDateWeekdayAndTimeInColumns(int year, int month, int day, string expected)
    {
        var lines = StatisticsScreen.Render([new DayPractice(new DateOnly(year, month, day), 600)], 600, 0);

        Assert.Equal(expected, lines[3], StringComparer.Ordinal);
    }

    [Theory]
    [InlineData(1, "2026-12-11  Friday     0 minutes")]
    [InlineData(59, "2026-12-11  Friday     0 minutes")]
    [InlineData(60, "2026-12-11  Friday     1 minute")]
    [InlineData(3660, "2026-12-11  Friday     1 hour, 1 minute")]
    [InlineData(91200, "2026-12-11  Friday     25 hours, 20 minutes")]
    public void Render_DaySeconds_ShowsTimeInTotalFormat(long seconds, string expected)
    {
        var lines = StatisticsScreen.Render([new DayPractice(NewestDate, seconds)], seconds, 0);

        Assert.Equal(expected, lines[3], StringComparer.Ordinal);
    }

    [Fact]
    public void Render_FrenchCurrentCulture_ShowsInvariantDateAndEnglishWeekday()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
        try
        {
            var lines = StatisticsScreen.Render([new DayPractice(new DateOnly(2026, 12, 9), 600)], 600, 0);

            Assert.Equal("2026-12-09  Wednesday  10 minutes", lines[3], StringComparer.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Render_TotalEqualToSumOfDays_ShowsNoEarlierRow()
    {
        DayPractice[] days = [new(new DateOnly(2026, 12, 4), 1800), new(new DateOnly(2026, 12, 2), 30)];

        var lines = StatisticsScreen.Render(days, 1830, 0);

        Assert.Equal(
            [
                SeparatorLine,
                HeaderLine,
                Underline,
                "2026-12-04  Friday     30 minutes",
                "2026-12-02  Wednesday  0 minutes",
                "",
                "Total practice time: 30 minutes",
                ReturnLine,
            ],
            lines);
    }

    [Theory]
    [InlineData(599)]
    [InlineData(600)]
    public void Render_TotalNotAboveSumOfDays_ShowsOnlyDateRow(long totalSeconds)
    {
        var lines = StatisticsScreen.Render([new DayPractice(NewestDate, 600)], totalSeconds, 0);

        Assert.Equal("", lines[4], StringComparer.Ordinal);
    }

    [Theory]
    [InlineData(601, "Earlier                0 minutes")]
    [InlineData(659, "Earlier                0 minutes")]
    [InlineData(660, "Earlier                1 minute")]
    [InlineData(4260, "Earlier                1 hour, 1 minute")]
    public void Render_TotalAboveSumOfDays_ShowsEarlierRowWithDifferenceAfterDates(long totalSeconds, string expected)
    {
        var lines = StatisticsScreen.Render([new DayPractice(NewestDate, 600)], totalSeconds, 0);

        Assert.Equal("2026-12-11  Friday     10 minutes", lines[3], StringComparer.Ordinal);
        Assert.Equal(expected, lines[4], StringComparer.Ordinal);
        Assert.Equal("", lines[5], StringComparer.Ordinal);
    }

    [Fact]
    public void Render_DaySumsAboveIntMaxValueWithEarlier_ShowsExactDifference()
    {
        DayPractice[] days = [new(NewestDate, 4_294_967_294)];

        var lines = StatisticsScreen.Render(days, 4_294_970_954, 0);

        Assert.Equal("Earlier                1 hour, 1 minute", lines[4], StringComparer.Ordinal);
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(0, 600, 1)]
    [InlineData(1, 600, 1)]
    [InlineData(29, 18000, 1)]
    [InlineData(30, 18000, 1)]
    [InlineData(30, 18001, 2)]
    [InlineData(31, 18600, 2)]
    [InlineData(35, 21000, 2)]
    [InlineData(59, 36000, 2)]
    [InlineData(60, 36000, 2)]
    [InlineData(60, 36001, 3)]
    [InlineData(61, 36600, 3)]
    [InlineData(75, 45000, 3)]
    public void PageCount_DaysAndTotal_ReturnsPagesOfThirtyRowsCountingEarlierAndAtLeastOne(int dayCount, long totalSeconds, int expected)
    {
        var pages = StatisticsScreen.PageCount(ConsecutiveDays(dayCount), totalSeconds);

        Assert.Equal(expected, pages);
    }

    [Fact]
    public void Render_TwentyNineDaysAndEarlier_ShowsThirtyRowsWithoutPageLine()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(29), 18000, 0);

        Assert.Equal(36, lines.Count);
        Assert.Equal("2026-11-13  Friday     10 minutes", lines[31], StringComparer.Ordinal);
        Assert.Equal("Earlier                10 minutes", lines[32], StringComparer.Ordinal);
        Assert.Equal("", lines[33], StringComparer.Ordinal);
    }

    [Fact]
    public void Render_FirstPageOfThirtyDaysAndEarlier_ShowsThirtyDatesThenPageLineOfThirtyOneRows()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(30), 18600, 0);

        Assert.Equal(37, lines.Count);
        Assert.Equal("2026-11-12  Thursday   10 minutes", lines[32], StringComparer.Ordinal);
        Assert.Equal("1–30 of 31. Press → for the next page.", lines[33], StringComparer.Ordinal);
    }

    [Fact]
    public void Render_SecondPageOfThirtyDaysAndEarlier_ShowsOnlyEarlierRow()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(30), 18600, 1);

        Assert.Equal(
            [
                SeparatorLine,
                HeaderLine,
                Underline,
                "Earlier                10 minutes",
                "31–31 of 31. Press ← for the previous page.",
                "",
                "Total practice time: 5 hours, 10 minutes",
                ReturnLine,
            ],
            lines);
    }

    [Fact]
    public void Render_LastPageOfThirtyFiveDaysAndEarlier_ShowsOldestDatesThenEarlierRow()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(35), 21600, 1);

        Assert.Equal(
            [
                SeparatorLine,
                HeaderLine,
                Underline,
                "2026-11-11  Wednesday  10 minutes",
                "2026-11-10  Tuesday    10 minutes",
                "2026-11-09  Monday     10 minutes",
                "2026-11-08  Sunday     10 minutes",
                "2026-11-07  Saturday   10 minutes",
                "Earlier                10 minutes",
                "31–36 of 36. Press ← for the previous page.",
                "",
                "Total practice time: 6 hours, 0 minutes",
                ReturnLine,
            ],
            lines);
    }

    [Fact]
    public void Render_ThirtyDays_ShowsAllRowsWithoutPageLine()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(30), 18000, 0);

        Assert.Equal(36, lines.Count);
        Assert.Equal("2026-12-11  Friday     10 minutes", lines[3], StringComparer.Ordinal);
        Assert.Equal("2026-11-12  Thursday   10 minutes", lines[32], StringComparer.Ordinal);
        Assert.Equal("", lines[33], StringComparer.Ordinal);
        Assert.Equal("Total practice time: 5 hours, 0 minutes", lines[34], StringComparer.Ordinal);
        Assert.Equal(ReturnLine, lines[35], StringComparer.Ordinal);
    }

    [Fact]
    public void Render_FirstOfTwoPages_ShowsThirtyNewestRowsThenFirstPageLine()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(35), 21000, 0);

        Assert.Equal(37, lines.Count);
        Assert.Equal(SeparatorLine, lines[0], StringComparer.Ordinal);
        Assert.Equal("2026-12-11  Friday     10 minutes", lines[3], StringComparer.Ordinal);
        Assert.Equal("2026-11-12  Thursday   10 minutes", lines[32], StringComparer.Ordinal);
        Assert.Equal("1–30 of 35. Press → for the next page.", lines[33], StringComparer.Ordinal);
        Assert.Equal("", lines[34], StringComparer.Ordinal);
        Assert.Equal("Total practice time: 5 hours, 50 minutes", lines[35], StringComparer.Ordinal);
        Assert.Equal(ReturnLine, lines[36], StringComparer.Ordinal);
    }

    [Fact]
    public void Render_LastOfTwoPages_ShowsFiveOldestRowsThenLastPageLine()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(35), 21000, 1);

        Assert.Equal(
            [
                SeparatorLine,
                HeaderLine,
                Underline,
                "2026-11-11  Wednesday  10 minutes",
                "2026-11-10  Tuesday    10 minutes",
                "2026-11-09  Monday     10 minutes",
                "2026-11-08  Sunday     10 minutes",
                "2026-11-07  Saturday   10 minutes",
                "31–35 of 35. Press ← for the previous page.",
                "",
                "Total practice time: 5 hours, 50 minutes",
                ReturnLine,
            ],
            lines);
    }

    [Fact]
    public void Render_MiddleOfThreePages_ShowsRowsThirtyOneToSixtyThenMiddlePageLine()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(75), 45000, 1);

        Assert.Equal(37, lines.Count);
        Assert.Equal("2026-11-11  Wednesday  10 minutes", lines[3], StringComparer.Ordinal);
        Assert.Equal("2026-10-13  Tuesday    10 minutes", lines[32], StringComparer.Ordinal);
        Assert.Equal(
            "31–60 of 75. Press ← for the previous page, → for the next page.",
            lines[33],
            StringComparer.Ordinal);
        Assert.Equal("", lines[34], StringComparer.Ordinal);
        Assert.Equal("Total practice time: 12 hours, 30 minutes", lines[35], StringComparer.Ordinal);
        Assert.Equal(ReturnLine, lines[36], StringComparer.Ordinal);
    }

    [Fact]
    public void Render_LastOfThreePages_ShowsRowsSixtyOneToSeventyFiveThenLastPageLine()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(75), 45000, 2);

        Assert.Equal(22, lines.Count);
        Assert.Equal("2026-10-12  Monday     10 minutes", lines[3], StringComparer.Ordinal);
        Assert.Equal("2026-09-28  Monday     10 minutes", lines[17], StringComparer.Ordinal);
        Assert.Equal("61–75 of 75. Press ← for the previous page.", lines[18], StringComparer.Ordinal);
        Assert.Equal("", lines[19], StringComparer.Ordinal);
        Assert.Equal("Total practice time: 12 hours, 30 minutes", lines[20], StringComparer.Ordinal);
        Assert.Equal(ReturnLine, lines[21], StringComparer.Ordinal);
    }

    [Fact]
    public void Render_ManyDaysAndEarlier_ShowsNoLineWithTrailingSpaces()
    {
        var lines = StatisticsScreen.Render(ConsecutiveDays(29), 18000, 0);

        Assert.All(lines, line => Assert.False(line.EndsWith(' '), line));
    }

    private static DayPractice[] ConsecutiveDays(int count) =>
        [.. Enumerable.Range(0, count).Select(offset => new DayPractice(NewestDate.AddDays(-offset), 600))];
}
