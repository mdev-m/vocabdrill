namespace VocabDrill.Tests;

public sealed class ChosenCategoriesTests
{
    private static readonly VocabularySummary Summary = new(10, 0.0, 0, null);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyOrSpacesOnly_ReturnsAll(string input)
    {
        var choice = ChosenCategories.Parse(input, Menu());

        Assert.IsType<CategoryChoice.All>(choice);
    }

    [Theory]
    [InlineData("1", new long[] { 11 })]
    [InlineData("2; 1,", new long[] { 12, 11 })]
    [InlineData("1, 3, 9", new long[] { 11 })]
    public void Parse_ExampleList_ReturnsChosenCategoryIdsInInputOrder(string input, long[] expected)
    {
        var choice = ChosenCategories.Parse(input, Menu());

        Assert.Equal(expected, Assert.IsType<CategoryChoice.Chosen>(choice).CategoryIds);
    }

    [Theory]
    [InlineData(" 2 ", new long[] { 12 })]
    [InlineData("2,", new long[] { 12 })]
    [InlineData("1;2", new long[] { 11, 12 })]
    [InlineData("1,  2 ,", new long[] { 11, 12 })]
    [InlineData("2, 1, 2", new long[] { 12, 11 })]
    [InlineData("0, 01, 2", new long[] { 12 })]
    [InlineData("99999999999, 1", new long[] { 11 })]
    public void Parse_ValidList_ReturnsChosenCategoryIdsInInputOrder(string input, long[] expected)
    {
        var choice = ChosenCategories.Parse(input, Menu());

        Assert.Equal(expected, Assert.IsType<CategoryChoice.Chosen>(choice).CategoryIds);
    }

    [Theory]
    [InlineData("3")]
    [InlineData("1 2")]
    [InlineData("1-2")]
    [InlineData("a")]
    public void Parse_ExampleInvalidInput_ReturnsNull(string input)
    {
        var choice = ChosenCategories.Parse(input, Menu());

        Assert.Null(choice);
    }

    [Theory]
    [InlineData(",1")]
    [InlineData("1,,2")]
    [InlineData(",")]
    [InlineData("1,;")]
    [InlineData("1.")]
    [InlineData("+1")]
    [InlineData("1, 2a")]
    [InlineData("\t")]
    [InlineData("\t1")]
    [InlineData("1\t,2")]
    [InlineData("1,\u00A02")]
    [InlineData("١")]
    [InlineData("1, ٢")]
    [InlineData("0")]
    [InlineData("01")]
    [InlineData("9, 3")]
    [InlineData("3, 3")]
    public void Parse_InvalidInputOrOnlySkippedNumbers_ReturnsNull(string input)
    {
        var choice = ChosenCategories.Parse(input, Menu());

        Assert.Null(choice);
    }

    [Fact]
    public void Parse_CollapsedCategoryNumber_ReturnsItsId()
    {
        var menu = new SmartMenu(
        [
            Vocabulary(1, 101, "animals"),
            new SmartMenuEntry.Category(1, 11, "French", IsCombined: false, IsCollapsed: true),
            new SmartMenuEntry.Category(2, 12, "Pronunciation", IsCombined: false, IsCollapsed: false),
            Vocabulary(2, 102, "été"),
        ]);

        var choice = ChosenCategories.Parse("1", menu);

        Assert.Equal([11L], Assert.IsType<CategoryChoice.Chosen>(choice).CategoryIds);
    }

    [Fact]
    public void Parse_VocabularyNumberBeyondCategories_IsSkipped()
    {
        var choice = ChosenCategories.Parse("4, 2", Menu());

        Assert.Equal([12L], Assert.IsType<CategoryChoice.Chosen>(choice).CategoryIds);
    }

    [Fact]
    public void Parse_MenuWithoutCategories_ReturnsNullForNumber()
    {
        var choice = ChosenCategories.Parse("1", new SmartMenu([Vocabulary(1, 101, "animals")]));

        Assert.Null(choice);
    }

    [Fact]
    public void Parse_MenuWithoutCategoriesAndEmptyInput_ReturnsAll()
    {
        var choice = ChosenCategories.Parse(string.Empty, new SmartMenu([Vocabulary(1, 101, "animals")]));

        Assert.IsType<CategoryChoice.All>(choice);
    }

    private static SmartMenu Menu() =>
        new(
        [
            Vocabulary(1, 101, "animals"),
            new SmartMenuEntry.Category(1, 11, "French", IsCombined: false, IsCollapsed: false),
            Vocabulary(2, 102, "food"),
            Vocabulary(3, 103, "seasons"),
            new SmartMenuEntry.Category(2, 12, "Pronunciation", IsCombined: false, IsCollapsed: false),
            Vocabulary(4, 104, "été"),
            new SmartMenuEntry.Category(3, 13, "Combined", IsCombined: true, IsCollapsed: false),
            new SmartMenuEntry.Vocabulary(5, 105, "food Combined 1", IsCombined: true, Summary),
        ]);

    private static SmartMenuEntry.Vocabulary Vocabulary(int number, long id, string name) =>
        new(number, id, name, IsCombined: false, Summary);
}
