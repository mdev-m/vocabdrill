namespace VocabDrill.Tests;

public sealed class SuccessThresholdsTests
{
    [Theory]
    [InlineData(1.0, 2, false)]
    [InlineData(1.0, 3, true)]
    [InlineData(0.8, 4, true)]
    [InlineData(0.8, 3, true)]
    [InlineData(0.79, 4, false)]
    [InlineData(0.6666666666666666, 0, false)]
    public void IsReached_DefaultThresholds_RequiresRateFrom80AndRepetitionsFrom3(double rate, int repetitions, bool expected)
    {
        var reached = new SuccessThresholds(80, 3).IsReached(Summary(rate, repetitions));

        Assert.Equal(expected, reached);
    }

    [Theory]
    [InlineData(0.7999, 80, false)]
    [InlineData(0.8, 80, true)]
    [InlineData(0.5700000000000001, 57, true)]
    [InlineData(0.5699999999999999, 57, true)]
    [InlineData(0.0, 0, true)]
    [InlineData(0.0099, 1, false)]
    [InlineData(0.01, 1, true)]
    [InlineData(0.9999, 100, false)]
    [InlineData(1.0, 100, true)]
    public void IsReached_RateAroundThreshold_IncludesThreshold(double rate, int successRate, bool expected)
    {
        var reached = new SuccessThresholds(successRate, 3).IsReached(Summary(rate, 4));

        Assert.Equal(expected, reached);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 1, false)]
    [InlineData(1, 1, true)]
    [InlineData(98, 99, false)]
    [InlineData(99, 99, true)]
    public void IsReached_RepetitionsAroundThreshold_IncludesThreshold(int repetitions, int threshold, bool expected)
    {
        var reached = new SuccessThresholds(80, threshold).IsReached(Summary(1.0, repetitions));

        Assert.Equal(expected, reached);
    }

    private static VocabularySummary Summary(double rate, int repetitions) => new(3, rate, repetitions, new DateOnly(2026, 12, 20));
}
