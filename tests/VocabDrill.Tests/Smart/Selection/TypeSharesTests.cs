namespace VocabDrill.Tests;

public sealed class TypeSharesTests
{
    private const int TypeCount = 4;

    [Theory]
    [InlineData("1 - 30, 3 - 20; 4 - 50;", new[] { 30, 0, 20, 50 })]
    [InlineData("2 - 70, 1", new[] { 30, 70, 0, 0 })]
    [InlineData("4 - 80", new[] { 0, 0, 0, 100 })]
    [InlineData("4", new[] { 0, 0, 0, 100 })]
    [InlineData("1-50", new[] { 100, 0, 0, 0 })]
    [InlineData("1- 50", new[] { 100, 0, 0, 0 })]
    [InlineData("1 -50 ,", new[] { 100, 0, 0, 0 })]
    [InlineData("1-80, 2-15, 3-10, 4-5", new[] { 80, 15, 5, 0 })]
    [InlineData("2-40, 3-50", new[] { 0, 40, 60, 0 })]
    [InlineData("1-30, 1-20, 2-20", new[] { 50, 50, 0, 0 })]
    [InlineData("1-100, 2", new[] { 100, 0, 0, 0 })]
    [InlineData("1-30 & 2-30 / 3-40", new[] { 30, 30, 40, 0 })]
    public void Parse_ExampleInput_ReturnsShares(string input, int[] expected)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Equal(expected, shares);
    }

    [Theory]
    [InlineData("1, 2-50")]
    [InlineData("1-50 2-50")]
    [InlineData("1-")]
    [InlineData("1-,")]
    [InlineData("5-50")]
    [InlineData("6-50")]
    [InlineData("1-0")]
    [InlineData("1-101")]
    [InlineData("a-50")]
    [InlineData("1-50%")]
    [InlineData("")]
    public void Parse_ExampleInvalidInput_ReturnsNull(string input)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Null(shares);
    }

    [Theory]
    [InlineData("1-10, 2-20; 3-30 / 4-15 & 1-25", new[] { 35, 20, 30, 15 })]
    [InlineData("1-10;2-20/3-30&4-40", new[] { 10, 20, 30, 40 })]
    public void Parse_MixedSeparators_ReturnsShares(string input, int[] expected)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Equal(expected, shares);
    }

    [Theory]
    [InlineData("1-30, 2-70,", new[] { 30, 70, 0, 0 })]
    [InlineData("1-30, 2-70;", new[] { 30, 70, 0, 0 })]
    [InlineData("1-30, 2-70 /", new[] { 30, 70, 0, 0 })]
    [InlineData("1-30, 2-70 &", new[] { 30, 70, 0, 0 })]
    [InlineData("2-70, 1,", new[] { 30, 70, 0, 0 })]
    [InlineData("1-30, 2-70, ", new[] { 30, 70, 0, 0 })]
    [InlineData("1-30, 2-70;   ", new[] { 30, 70, 0, 0 })]
    [InlineData("2-70, 1, ", new[] { 30, 70, 0, 0 })]
    public void Parse_OneSeparatorAfterLastPair_ReturnsShares(string input, int[] expected)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Equal(expected, shares);
    }

    [Theory]
    [InlineData("1-30, 2-70,,")]
    [InlineData("1-30, 2-70, ;")]
    [InlineData("1-30,, 2-70")]
    [InlineData(",1-30, 2-70")]
    [InlineData(",")]
    public void Parse_ExtraSeparator_ReturnsNull(string input)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Null(shares);
    }

    [Theory]
    [InlineData("1  -  30  ,  2  -  70", new[] { 30, 70, 0, 0 })]
    [InlineData("1-30 ;2-70", new[] { 30, 70, 0, 0 })]
    [InlineData("1 - 30 / 2 - 70 &", new[] { 30, 70, 0, 0 })]
    public void Parse_SpacesAroundDashAndSeparators_ReturnsShares(string input, int[] expected)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Equal(expected, shares);
    }

    [Theory]
    [InlineData(" 1-30, 2-70 ", new[] { 30, 70, 0, 0 })]
    [InlineData("   1-30, 2-70,   ", new[] { 30, 70, 0, 0 })]
    [InlineData(" 4 ", new[] { 0, 0, 0, 100 })]
    public void Parse_SpacesAtBothEdges_ReturnsShares(string input, int[] expected)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Equal(expected, shares);
    }

    [Theory]
    [InlineData("1-30,\t2-70")]
    [InlineData("1\t-30, 2-70")]
    [InlineData("1-\t30, 2-70")]
    [InlineData("\t1-30, 2-70")]
    [InlineData("1-30, 2-70\t")]
    [InlineData("1-30, 2-70,\t")]
    [InlineData("\t")]
    public void Parse_Tabs_ReturnsNull(string input)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Null(shares);
    }

    [Theory]
    [InlineData("3", new[] { 0, 0, 100, 0 })]
    [InlineData("1-1, 2", new[] { 1, 99, 0, 0 })]
    [InlineData("1-30, 1", new[] { 100, 0, 0, 0 })]
    [InlineData("1-30, 2-30, 3", new[] { 30, 30, 40, 0 })]
    public void Parse_TypeAloneAtEnd_TakesTheRest(string input, int[] expected)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Equal(expected, shares);
    }

    [Theory]
    [InlineData("1, 2")]
    [InlineData("1-30, 2, 3-20")]
    [InlineData("2, 1-50")]
    public void Parse_TypeAloneNotAtEnd_ReturnsNull(string input)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Null(shares);
    }

    [Theory]
    [InlineData("1-\u0665\u0660")]
    [InlineData("\u0661-50")]
    [InlineData("1-\uFF15\uFF10")]
    [InlineData("\uFF11-50")]
    public void Parse_NonAsciiDigits_ReturnsNull(string input)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Null(shares);
    }

    [Fact]
    public void Parse_PercentWithLeadingZero_ReturnsShares()
    {
        int[] expected = [50, 50, 0, 0];

        var shares = TypeShares.Parse("1-050, 2-50", TypeCount);

        Assert.Equal(expected, shares);
    }

    [Theory]
    [InlineData("1-100", new[] { 100, 0, 0, 0 })]
    [InlineData("2-1", new[] { 0, 100, 0, 0 })]
    [InlineData("1-99, 2-1", new[] { 99, 1, 0, 0 })]
    public void Parse_PercentAtBoundary_ReturnsShares(string input, int[] expected)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Equal(expected, shares);
    }

    [Theory]
    [InlineData("1-0, 2-50")]
    [InlineData("1-50, 2-101")]
    [InlineData("1--50")]
    [InlineData("1-+50")]
    public void Parse_PercentOutOfRange_ReturnsNull(string input)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Null(shares);
    }

    [Theory]
    [InlineData("0-50")]
    [InlineData("0")]
    [InlineData("1-50, 0")]
    public void Parse_TypeZero_ReturnsNull(string input)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Null(shares);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("chat")]
    [InlineData("1-50, été")]
    [InlineData("1-30.5")]
    public void Parse_TextOrOtherCharacters_ReturnsNull(string input)
    {
        var shares = TypeShares.Parse(input, TypeCount);

        Assert.Null(shares);
    }

    [Fact]
    public void Parse_SingleType_ReturnsOneShare()
    {
        int[] expected = [100];

        var shares = TypeShares.Parse("1-40", 1);

        Assert.Equal(expected, shares);
    }

    [Fact]
    public void Parse_TypeAboveTypeCount_ReturnsNull()
    {
        var shares = TypeShares.Parse("2-40", 1);

        Assert.Null(shares);
    }

    [Theory]
    [InlineData(20, new[] { 33, 33, 34 }, new[] { 7, 6, 7 })]
    [InlineData(20, new[] { 80, 15, 5, 0 }, new[] { 16, 3, 1, 0 })]
    [InlineData(10, new[] { 0, 100, 0, 0 }, new[] { 0, 10, 0, 0 })]
    [InlineData(5, new[] { 50, 0, 50, 0 }, new[] { 3, 0, 2, 0 })]
    public void Words_TotalAndPercents_SplitsByLargestRemainder(int total, int[] percents, int[] expected)
    {
        var words = TypeShares.Words(total, percents);

        Assert.Equal(expected, words);
    }
}
