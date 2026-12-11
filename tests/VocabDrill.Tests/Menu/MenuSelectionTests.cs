namespace VocabDrill.Tests;

public sealed class MenuSelectionTests
{
    private static readonly MenuRow[] SpecRows =
    [
        new(1, new MenuFile("/content/12.txt", "12", null), 10, 0),
        new(2, new MenuFile("/content/food.txt", "food", null), 35, 0),
        new(3, new MenuFile("/content/French/irregular.txt", "irregular", "French"), 112, 0),
        new(4, new MenuFile("/content/Spanish/irregular.txt", "irregular", "Spanish"), 80, 0),
    ];

    [Theory]
    [InlineData("2", 2)]
    [InlineData("12", 1)]
    [InlineData("1", 1)]
    [InlineData("FOOD", 2)]
    public void Resolve_SpecSelectionExample_SelectsFile(string input, int expectedNumber)
    {
        var result = MenuBuilder.Resolve(SpecRows, input);

        AssertSelected(SpecRows[expectedNumber - 1], result);
    }

    [Fact]
    public void Resolve_NumberOfLastFile_SelectsLastFile()
    {
        var result = MenuBuilder.Resolve(SpecRows, "4");

        AssertSelected(SpecRows[3], result);
    }

    [Fact]
    public void Resolve_SharedName_ReturnsSeveralNamedWithInputAndNumbers()
    {
        var result = MenuBuilder.Resolve(SpecRows, "irregular");

        var several = Assert.IsType<MenuSelection.SeveralNamed>(result);
        Assert.Equal("irregular", several.Name);
        Assert.Equal([3, 4], several.Numbers);
    }

    [Fact]
    public void Resolve_SharedNameInUpperCase_ReturnsSeveralNamedWithTypedName()
    {
        var result = MenuBuilder.Resolve(SpecRows, "IRREGULAR");

        var several = Assert.IsType<MenuSelection.SeveralNamed>(result);
        Assert.Equal("IRREGULAR", several.Name);
    }

    [Fact]
    public void Resolve_SharedNameWithSurroundingSpaces_ReturnsSeveralNamedWithTrimmedName()
    {
        var result = MenuBuilder.Resolve(SpecRows, "  irregular ");

        var several = Assert.IsType<MenuSelection.SeveralNamed>(result);
        Assert.Equal("irregular", several.Name);
    }

    [Fact]
    public void Resolve_SharedNameWithRowsInReverseOrder_ListsNumbersAscending()
    {
        MenuRow[] rows = [SpecRows[3], SpecRows[2], SpecRows[1], SpecRows[0]];

        var result = MenuBuilder.Resolve(rows, "irregular");

        var several = Assert.IsType<MenuSelection.SeveralNamed>(result);
        Assert.Equal([3, 4], several.Numbers);
    }

    [Theory]
    [InlineData("drinks")]
    [InlineData("0")]
    [InlineData("02")]
    [InlineData("+2")]
    [InlineData("5")]
    [InlineData("-1")]
    [InlineData("fo  od")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\u00A0")]
    [InlineData("99999999999999999999")]
    [InlineData("２")]
    [InlineData("٢")]
    public void Resolve_InputMatchingNoNumberOrName_ReturnsNotFound(string input)
    {
        var result = MenuBuilder.Resolve(SpecRows, input);

        Assert.IsType<MenuSelection.NotFound>(result);
    }

    [Theory]
    [InlineData("  2  ")]
    [InlineData("\t2\u00A0")]
    [InlineData("  food ")]
    public void Resolve_InputWithSurroundingWhitespace_SelectsFileTwo(string input)
    {
        var result = MenuBuilder.Resolve(SpecRows, input);

        AssertSelected(SpecRows[1], result);
    }

    [Fact]
    public void Resolve_InputWithDoubleInnerSpace_SelectsFileWithSingleSpace()
    {
        MenuRow[] rows = [Row(1, "irregular verbs"), Row(2, "food")];

        var result = MenuBuilder.Resolve(rows, "irregular  verbs");

        AssertSelected(rows[0], result);
    }

    [Fact]
    public void Resolve_InputWithSingleSpace_SelectsFileNameWithDoubleSpace()
    {
        MenuRow[] rows = [Row(1, "food"), Row(2, "irregular  verbs")];

        var result = MenuBuilder.Resolve(rows, "irregular verbs");

        AssertSelected(rows[1], result);
    }

    [Fact]
    public void Resolve_NfdInput_SelectsNfcFileName()
    {
        MenuRow[] rows = [Row(1, "food"), Row(2, "été")];

        var result = MenuBuilder.Resolve(rows, "e\u0301te\u0301");

        AssertSelected(rows[1], result);
    }

    [Fact]
    public void Resolve_NfcInput_SelectsNfdFileName()
    {
        MenuRow[] rows = [Row(1, "food"), Row(2, "e\u0301te\u0301")];

        var result = MenuBuilder.Resolve(rows, "été");

        AssertSelected(rows[1], result);
    }

    [Fact]
    public void Resolve_InputWithTxtExtension_ReturnsNotFound()
    {
        var result = MenuBuilder.Resolve(SpecRows, "food.txt");

        Assert.IsType<MenuSelection.NotFound>(result);
    }

    [Fact]
    public void Resolve_InputWithoutAccent_ReturnsNotFound()
    {
        MenuRow[] rows = [Row(1, "food"), Row(2, "été")];

        var result = MenuBuilder.Resolve(rows, "ete");

        Assert.IsType<MenuSelection.NotFound>(result);
    }

    [Fact]
    public void Resolve_FullwidthDigit_MatchesAsName()
    {
        MenuRow[] rows = [Row(1, "２"), Row(2, "food")];

        var result = MenuBuilder.Resolve(rows, "２");

        AssertSelected(rows[0], result);
    }

    [Fact]
    public void Resolve_HugeDigitStringEqualToFileName_SelectsThatFile()
    {
        MenuRow[] rows = [Row(1, "food"), Row(2, "99999999999999999999")];

        var result = MenuBuilder.Resolve(rows, "99999999999999999999");

        AssertSelected(rows[1], result);
    }

    [Fact]
    public void Resolve_NumberLookingNameBeyondFileCount_SelectsByName()
    {
        MenuRow[] rows = [Row(1, "food"), Row(2, "3")];

        var result = MenuBuilder.Resolve(rows, "3");

        AssertSelected(rows[1], result);
    }

    [Fact]
    public void Resolve_NumberInRangeThatIsAlsoAName_SelectsByNumber()
    {
        MenuRow[] rows = [Row(1, "2"), Row(2, "food")];

        var result = MenuBuilder.Resolve(rows, "2");

        AssertSelected(rows[1], result);
    }

    [Fact]
    public void Resolve_NoFiles_ReturnsNotFound()
    {
        var result = MenuBuilder.Resolve([], "1");

        Assert.IsType<MenuSelection.NotFound>(result);
    }

    [Theory]
    [InlineData("-s")]
    [InlineData("-S")]
    [InlineData(" -statistics ")]
    [InlineData("-Statistics")]
    [InlineData("-STATISTICS")]
    [InlineData("\t-s\u00A0")]
    public void Resolve_StatisticsCommand_ReturnsStatistics(string input)
    {
        var result = MenuBuilder.Resolve(SpecRows, input);

        Assert.IsType<MenuSelection.Statistics>(result);
    }

    [Theory]
    [InlineData("-stat")]
    [InlineData("s")]
    [InlineData("--s")]
    [InlineData("statistics")]
    [InlineData("- s")]
    [InlineData("-s -s")]
    [InlineData("-statistic")]
    public void Resolve_TextCloseToStatisticsCommand_ReturnsNotFound(string input)
    {
        var result = MenuBuilder.Resolve(SpecRows, input);

        Assert.IsType<MenuSelection.NotFound>(result);
    }

    [Fact]
    public void Resolve_StatisticsCommandWithoutFiles_ReturnsStatistics()
    {
        var result = MenuBuilder.Resolve([], "-s");

        Assert.IsType<MenuSelection.Statistics>(result);
    }

    [Fact]
    public void Resolve_NumberOfFileNamedLikeStatisticsCommand_SelectsThatFile()
    {
        MenuRow[] rows = [Row(1, "food"), Row(2, "-s")];

        var result = MenuBuilder.Resolve(rows, "2");

        AssertSelected(rows[1], result);
    }

    [Theory]
    [InlineData("-s")]
    [InlineData("-statistics")]
    public void Resolve_NameOfFileNamedLikeStatisticsCommand_ReturnsStatistics(string name)
    {
        MenuRow[] rows = [Row(1, "food"), Row(2, name)];

        var result = MenuBuilder.Resolve(rows, name);

        Assert.IsType<MenuSelection.Statistics>(result);
    }

    [Fact]
    public void Resolve_NameOfTwoFilesNamedLikeStatisticsCommand_ReturnsStatistics()
    {
        MenuRow[] rows = [Row(1, "-s"), Row(2, "-S")];

        var result = MenuBuilder.Resolve(rows, "-s");

        Assert.IsType<MenuSelection.Statistics>(result);
    }

    [Theory]
    [InlineData("", 5)]
    [InlineData("3", 3)]
    [InlineData("99", 99)]
    [InlineData("1", 1)]
    [InlineData(" 7 ", 7)]
    [InlineData("   ", 5)]
    [InlineData("\t\u00A0", 5)]
    public void ParseRepetitions_ValidInput_ReturnsRepetitions(string input, int expected)
    {
        var result = MenuBuilder.ParseRepetitions(input, 5);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ParseRepetitions_EmptyInputWithOtherDefault_ReturnsThatDefault()
    {
        var result = MenuBuilder.ParseRepetitions("", 12);

        Assert.Equal(12, result);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("abc")]
    [InlineData("100")]
    [InlineData("2.5")]
    [InlineData("+3")]
    [InlineData("03")]
    [InlineData("3 3")]
    [InlineData("99999999999999999999")]
    [InlineData("３")]
    [InlineData("٣")]
    public void ParseRepetitions_InvalidInput_ReturnsNull(string input)
    {
        var result = MenuBuilder.ParseRepetitions(input, 5);

        Assert.Null(result);
    }

    private static void AssertSelected(MenuRow expected, MenuSelection result)
    {
        var selected = Assert.IsType<MenuSelection.Selected>(result);
        Assert.Same(expected, selected.Row);
    }

    private static MenuRow Row(int number, string name) =>
        new(number, new MenuFile($"/content/{name}.txt", name, null), 10, 0);
}
