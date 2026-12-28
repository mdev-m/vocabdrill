namespace VocabDrill.Tests;

public sealed class ChosenVocabulariesTests
{
    private static readonly VocabularySummary Summary = new(10, 0.0, 0, null);

    [Theory]
    [InlineData("1, 3", new long[] { 101, 103 })]
    [InlineData("3;1;", new long[] { 103, 101 })]
    [InlineData("1 ,3 ,", new long[] { 101, 103 })]
    [InlineData("1, 1, 3", new long[] { 101, 103 })]
    [InlineData("1, 4, 9", new long[] { 101 })]
    [InlineData("01, 1", new long[] { 101 })]
    public void Parse_ExampleList_ReturnsChosenVocabularyIdsInInputOrder(string input, long[] expected)
    {
        var chosen = ChosenVocabularies.Parse(input, Menu());

        Assert.Equal(expected, chosen);
    }

    [Theory]
    [InlineData("2", new long[] { 102 })]
    [InlineData(" 2 ", new long[] { 102 })]
    [InlineData("1;3,2", new long[] { 101, 103, 102 })]
    [InlineData("2,", new long[] { 102 })]
    [InlineData("2 , ", new long[] { 102 })]
    [InlineData("1,  3", new long[] { 101, 103 })]
    [InlineData("3, 0, 2", new long[] { 103, 102 })]
    [InlineData("99999999999, 1", new long[] { 101 })]
    [InlineData("3, 1, 3", new long[] { 103, 101 })]
    public void Parse_ValidList_ReturnsChosenVocabularyIdsInInputOrder(string input, long[] expected)
    {
        var chosen = ChosenVocabularies.Parse(input, Menu());

        Assert.Equal(expected, chosen);
    }

    [Theory]
    [InlineData("1 3")]
    [InlineData("1-3")]
    [InlineData("1,,3")]
    [InlineData(",1")]
    [InlineData("a")]
    [InlineData("1.")]
    [InlineData("")]
    [InlineData("4")]
    [InlineData("9, 0")]
    public void Parse_ExampleInvalidInput_ReturnsNull(string input)
    {
        var chosen = ChosenVocabularies.Parse(input, Menu());

        Assert.Null(chosen);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(",")]
    [InlineData(";")]
    [InlineData("1,;")]
    [InlineData("1, 3,,")]
    [InlineData("+1")]
    [InlineData("1/3")]
    [InlineData("1&3")]
    [InlineData("1, 3a")]
    [InlineData("1\t,3")]
    [InlineData("\t1")]
    [InlineData("1,\u00A03")]
    [InlineData("١")]
    [InlineData("1, ٣")]
    [InlineData("0")]
    [InlineData("01")]
    [InlineData("99999999999")]
    [InlineData("4, 4")]
    public void Parse_InvalidInputOrOnlySkippedNumbers_ReturnsNull(string input)
    {
        var chosen = ChosenVocabularies.Parse(input, Menu());

        Assert.Null(chosen);
    }

    [Fact]
    public void Parse_EmptyMenu_ReturnsNull()
    {
        var chosen = ChosenVocabularies.Parse("1", new SmartMenu([]));

        Assert.Null(chosen);
    }

    private static SmartMenu Menu() =>
        new(
        [
            Vocabulary(1, 101, "animals"),
            new SmartMenuEntry.Category(1, 11, "French", IsCombined: false, IsCollapsed: false),
            Vocabulary(2, 102, "food"),
            Vocabulary(3, 103, "seasons"),
            new SmartMenuEntry.Category(2, 12, "Été", IsCombined: false, IsCollapsed: true),
            new SmartMenuEntry.Category(3, 13, "Combined", IsCombined: true, IsCollapsed: false),
            new SmartMenuEntry.Vocabulary(4, 104, "animals Combined 1", IsCombined: true, Summary),
        ]);

    private static SmartMenuEntry.Vocabulary Vocabulary(int number, long id, string name) =>
        new(number, id, name, IsCombined: false, Summary);
}
