namespace VocabDrill.Tests;

public sealed class LargestRemainderTests
{
    [Theory]
    [InlineData(20, new[] { 40, 30, 20, 10 }, new[] { 8, 6, 4, 2 })]
    [InlineData(7, new[] { 40, 30, 20, 10 }, new[] { 3, 2, 1, 1 })]
    [InlineData(3, new[] { 40, 30, 20, 10 }, new[] { 1, 1, 1, 0 })]
    [InlineData(1, new[] { 40, 30, 20, 10 }, new[] { 1, 0, 0, 0 })]
    [InlineData(99, new[] { 40, 30, 20, 10 }, new[] { 39, 30, 20, 10 })]
    [InlineData(20, new[] { 33, 33, 34 }, new[] { 7, 6, 7 })]
    [InlineData(1, new[] { 10, 90 }, new[] { 0, 1 })]
    [InlineData(10, new[] { 100 }, new[] { 10 })]
    [InlineData(0, new[] { 40, 30, 20, 10 }, new[] { 0, 0, 0, 0 })]
    [InlineData(5, new[] { 0, 100 }, new[] { 0, 5 })]
    public void Split_TotalAndPercents_ReturnsWholePartsPlusPlacesLeftToLargestFractions(int total, int[] percents, int[] expected)
    {
        var counts = LargestRemainder.Split(total, percents);

        Assert.Equal(expected, counts);
    }

    [Theory]
    [InlineData(3, new[] { 50, 50 }, new[] { 2, 1 })]
    [InlineData(5, new[] { 30, 30, 40 }, new[] { 2, 1, 2 })]
    [InlineData(1, new[] { 0, 50, 50 }, new[] { 0, 1, 0 })]
    [InlineData(2, new[] { 25, 25, 25, 25 }, new[] { 1, 1, 0, 0 })]
    public void Split_TiedFractions_GivesPlaceToEarlierItem(int total, int[] percents, int[] expected)
    {
        var counts = LargestRemainder.Split(total, percents);

        Assert.Equal(expected, counts);
    }
}
