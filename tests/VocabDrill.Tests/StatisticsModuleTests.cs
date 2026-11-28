namespace VocabDrill.Tests;

public sealed class StatisticsModuleTests
{
    [Theory]
    [InlineData(5, "0 minutes, 5 seconds")]
    [InlineData(61, "1 minute, 1 second")]
    [InlineData(845, "14 minutes, 5 seconds")]
    [InlineData(5730, "95 minutes, 30 seconds")]
    [InlineData(91200, "1520 minutes, 0 seconds")]
    public void FormatPracticeTime_ExampleSeconds_ReturnsMinutesAndSeconds(long seconds, string expected)
    {
        var result = StatisticsModule.FormatPracticeTime(seconds);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, "0 minutes, 0 seconds")]
    [InlineData(1, "0 minutes, 1 second")]
    [InlineData(2, "0 minutes, 2 seconds")]
    [InlineData(59, "0 minutes, 59 seconds")]
    [InlineData(60, "1 minute, 0 seconds")]
    [InlineData(119, "1 minute, 59 seconds")]
    [InlineData(120, "2 minutes, 0 seconds")]
    [InlineData(121, "2 minutes, 1 second")]
    [InlineData(3599, "59 minutes, 59 seconds")]
    [InlineData(3600, "60 minutes, 0 seconds")]
    [InlineData(3661, "61 minutes, 1 second")]
    public void FormatPracticeTime_BoundarySeconds_ReturnsSingularOrPluralUnits(long seconds, string expected)
    {
        var result = StatisticsModule.FormatPracticeTime(seconds);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(5, "0 minutes")]
    [InlineData(61, "1 minute")]
    [InlineData(845, "14 minutes")]
    [InlineData(5730, "1 hour, 35 minutes")]
    [InlineData(91200, "25 hours, 20 minutes")]
    public void FormatTotalTime_ExampleSeconds_ReturnsHoursAndMinutes(long seconds, string expected)
    {
        var result = StatisticsModule.FormatTotalTime(seconds);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, "0 minutes")]
    [InlineData(59, "0 minutes")]
    [InlineData(60, "1 minute")]
    [InlineData(119, "1 minute")]
    [InlineData(120, "2 minutes")]
    [InlineData(3599, "59 minutes")]
    [InlineData(3600, "1 hour, 0 minutes")]
    [InlineData(3660, "1 hour, 1 minute")]
    [InlineData(3720, "1 hour, 2 minutes")]
    [InlineData(7199, "1 hour, 59 minutes")]
    [InlineData(7200, "2 hours, 0 minutes")]
    [InlineData(7260, "2 hours, 1 minute")]
    public void FormatTotalTime_BoundarySeconds_ReturnsSingularOrPluralUnits(long seconds, string expected)
    {
        var result = StatisticsModule.FormatTotalTime(seconds);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void FormatTotalTime_MoreThanIntMaxValueSeconds_ReturnsUntruncatedHours()
    {
        var result = StatisticsModule.FormatTotalTime(7_730_941_260);

        Assert.Equal("2147483 hours, 41 minutes", result);
    }

    [Fact]
    public void TotalPracticeSeconds_SeveralRecords_ReturnsSumOfAllRecords()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 3, 1840),
            new("0b4d1e85", 0, 0),
            new("c1d2e3f4", 1, 845),
        ];

        var result = StatisticsModule.TotalPracticeSeconds(records);

        Assert.Equal(2685, result);
    }

    [Fact]
    public void TotalPracticeSeconds_OneRecord_ReturnsItsSeconds()
    {
        StatisticsRecord[] records = [new("7f3a9c2e", 3, 1840)];

        var result = StatisticsModule.TotalPracticeSeconds(records);

        Assert.Equal(1840, result);
    }

    [Fact]
    public void TotalPracticeSeconds_NoRecords_ReturnsZero()
    {
        var result = StatisticsModule.TotalPracticeSeconds([]);

        Assert.Equal(0, result);
    }

    [Fact]
    public void TotalPracticeSeconds_SumAboveIntMaxValue_ReturnsExactSum()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 1, 2_147_483_647),
            new("0b4d1e85", 1, 2_147_483_647),
        ];

        var result = StatisticsModule.TotalPracticeSeconds(records);

        Assert.Equal(4_294_967_294, result);
    }
}
