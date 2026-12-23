namespace VocabDrill.Tests;

public sealed class SuccessRatesTests
{
    private static readonly DateOnly FirstDate = new(2026, 11, 1);

    [Fact]
    public void ExerciseRate_NoDays_Returns0()
    {
        var rate = SuccessRates.ExerciseRate([]);

        Assert.Equal(0d, rate);
    }

    [Fact]
    public void ExerciseRate_OneDateWithCorrect5AndWrong1_ReturnsFiveSixths()
    {
        var rate = SuccessRates.ExerciseRate([new AttemptDay(new DateOnly(2026, 12, 20), 5, 1)]);

        Assert.Equal(5d / 6, rate, 12);
    }

    [Fact]
    public void ExerciseRate_OneDateWithCorrect0AndWrong5_Returns0()
    {
        var rate = SuccessRates.ExerciseRate([new AttemptDay(new DateOnly(2026, 12, 20), 0, 5)]);

        Assert.Equal(0d, rate);
    }

    [Fact]
    public void ExerciseRate_31DatesWithWrongOldest_IgnoresOldestAndReturns1()
    {
        AttemptDay[] days = [new(FirstDate, 0, 50), .. CorrectDays(FirstDate.AddDays(1), 30)];

        var rate = SuccessRates.ExerciseRate(days);

        Assert.Equal(1d, rate);
    }

    [Fact]
    public void ExerciseRate_31DatesWithWrongOldestGivenLast_IgnoresOldestAndReturns1()
    {
        AttemptDay[] days = [.. CorrectDays(FirstDate.AddDays(1), 30), new(FirstDate, 0, 50)];

        var rate = SuccessRates.ExerciseRate(days);

        Assert.Equal(1d, rate);
    }

    [Fact]
    public void ExerciseRate_30DatesWithWrongOldest_CountsOldest()
    {
        AttemptDay[] days = [new(FirstDate, 0, 1), .. CorrectDays(FirstDate.AddDays(1), 29)];

        var rate = SuccessRates.ExerciseRate(days);

        Assert.Equal(29d / 30, rate, 12);
    }

    [Fact]
    public void ExerciseRate_TwoDates_DividesCorrectByAllAttempts()
    {
        var rate = SuccessRates.ExerciseRate(
        [
            new AttemptDay(new DateOnly(2026, 12, 20), 1, 0),
            new AttemptDay(new DateOnly(2026, 12, 21), 1, 3),
        ]);

        Assert.Equal(0.4, rate, 12);
    }

    [Fact]
    public void VocabularyRate_RatesOneHalfAndZero_ReturnsOneHalf()
    {
        var rate = SuccessRates.VocabularyRate([1d, 0.5, 0d]);

        Assert.Equal(0.5, rate, 12);
    }

    [Fact]
    public void VocabularyRate_RatesOneHalfAndZero_IsShownAs50()
    {
        var percent = SuccessRates.Percent(SuccessRates.VocabularyRate([1d, 0.5, 0d]));

        Assert.Equal(50, percent);
    }

    [Fact]
    public void VocabularyRate_OneRate_ReturnsThatRate()
    {
        var rate = SuccessRates.VocabularyRate([0.25]);

        Assert.Equal(0.25, rate);
    }

    [Fact]
    public void VocabularyRate_NoRates_Returns0()
    {
        var rate = SuccessRates.VocabularyRate([]);

        Assert.Equal(0d, rate);
    }

    [Theory]
    [InlineData(0d, 0)]
    [InlineData(5d / 6, 83)]
    [InlineData(1d, 100)]
    [InlineData(796d / 1000, 79)]
    [InlineData(2d / 3, 66)]
    [InlineData(199d / 200, 99)]
    [InlineData(29d / 100, 29)]
    [InlineData(57d / 100, 57)]
    [InlineData(1d / 100, 1)]
    [InlineData(1d / 101, 0)]
    public void Percent_Rate_ReturnsWholePercentRoundedDown(double rate, int expected)
    {
        var percent = SuccessRates.Percent(rate);

        Assert.Equal(expected, percent);
    }

    private static IEnumerable<AttemptDay> CorrectDays(DateOnly first, int count) =>
        Enumerable.Range(0, count).Select(offset => new AttemptDay(first.AddDays(offset), 1, 0));
}
