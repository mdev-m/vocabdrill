namespace VocabDrill.Tests;

public sealed class MenuNumberListTests
{
    private static readonly Dictionary<int, long> Shown = new() { [1] = 101, [2] = 102, [3] = 103 };

    [Theory]
    [InlineData("1, 3", new long[] { 101, 103 })]
    [InlineData("3;1;", new long[] { 103, 101 })]
    [InlineData(" 2 , 1 ", new long[] { 102, 101 })]
    [InlineData("1, 1, 3", new long[] { 101, 103 })]
    [InlineData("1, 4, 0, 01", new long[] { 101 })]
    public void Parse_ValidList_ReturnsShownIdsInInputOrder(string input, long[] expected)
    {
        var ids = MenuNumberList.Parse(input, Shown);

        Assert.Equal(expected, ids);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1 3")]
    [InlineData("1-3")]
    [InlineData("1,,3")]
    [InlineData(",1")]
    [InlineData("a")]
    [InlineData("\t1")]
    [InlineData("١")]
    [InlineData("4, 0")]
    public void Parse_InvalidInputOrOnlySkippedNumbers_ReturnsNull(string input)
    {
        var ids = MenuNumberList.Parse(input, Shown);

        Assert.Null(ids);
    }
}
