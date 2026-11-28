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
    [InlineData("\t ")]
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
    [InlineData("\t2 ")]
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

        var result = MenuBuilder.Resolve(rows, "été");

        AssertSelected(rows[1], result);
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
    [InlineData("", 5)]
    [InlineData("3", 3)]
    [InlineData("99", 99)]
    [InlineData("1", 1)]
    [InlineData(" 7 ", 7)]
    [InlineData("   ", 5)]
    [InlineData("\t ", 5)]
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

    [Fact]
    public void MenuPrompt_Always_ReturnsSpecText()
    {
        Assert.Equal("Enter a file name or number:", Messages.MenuPrompt);
    }

    [Fact]
    public void FileNotFound_Always_ReturnsSpecText()
    {
        Assert.Equal("File not found.", Messages.FileNotFound);
    }

    [Fact]
    public void InvalidRepetitions_Always_ReturnsSpecText()
    {
        Assert.Equal("Invalid input. Enter a number from 1 to 99.", Messages.InvalidRepetitions);
    }

    [Fact]
    public void RepetitionsPrompt_DefaultFive_ReturnsSpecText()
    {
        Assert.Equal("Enter repetitions per word (5):", Messages.RepetitionsPrompt(5));
    }

    [Fact]
    public void RepetitionsPrompt_DefaultTwelve_ShowsTwelve()
    {
        Assert.Equal("Enter repetitions per word (12):", Messages.RepetitionsPrompt(12));
    }

    [Fact]
    public void DuplicateNames_TwoNumbers_ReturnsSpecText()
    {
        var message = Messages.DuplicateNames("irregular", [3, 4]);

        Assert.Equal("Several files are named \"irregular\": 3, 4. Enter the file number.", message);
    }

    [Fact]
    public void DuplicateNames_ThreeNumbers_SeparatesWithCommaAndSpace()
    {
        var message = Messages.DuplicateNames("food", [2, 17, 105]);

        Assert.Equal("Several files are named \"food\": 2, 17, 105. Enter the file number.", message);
    }

    private static void AssertSelected(MenuRow expected, MenuSelection result)
    {
        var selected = Assert.IsType<MenuSelection.Selected>(result);
        Assert.Same(expected, selected.Row);
    }

    private static MenuRow Row(int number, string name) =>
        new(number, new MenuFile($"/content/{name}.txt", name, null), 10, 0);
}
