namespace VocabDrill.Tests;

public sealed class SmartMenuInputTests
{
    private const string VocabularyNotFound = "Vocabulary not found.";

    private const string CategoryNotFound = "Category not found.";

    private const string OnlyCombined =
        "Only a combined vocabulary can be archived here. Move a file to content/Archive to archive it.";

    private static readonly VocabularySummary Summary = new(10, 0.0, 0, null);

    [Theory]
    [InlineData("1", 101)]
    [InlineData("2", 102)]
    [InlineData("4", 104)]
    [InlineData("5", 105)]
    [InlineData(" 3 ", 103)]
    public void Resolve_VocabularyNumber_ReturnsVocabularyWithItsId(string input, long expectedId)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        Assert.Equal(expectedId, Assert.IsType<SmartMenuSelection.Vocabulary>(result).Id);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("6")]
    [InlineData("01")]
    [InlineData("+1")]
    [InlineData("1.0")]
    [InlineData("99999999999")]
    public void Resolve_NumberOutOfRangeOrNotPlainDigits_ReturnsVocabularyNotFound(string input)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        AssertMessage(VocabularyNotFound, result);
    }

    [Fact]
    public void Resolve_NumberOnEmptyMenu_ReturnsVocabularyNotFound()
    {
        var result = SmartMenuInput.Resolve(new SmartMenu([]), "1");

        AssertMessage(VocabularyNotFound, result);
    }

    [Theory]
    [InlineData("7")]
    [InlineData("01")]
    public void Resolve_NumberThatIsNoVocabularyNumber_SelectsVocabularyWithThatName(string name)
    {
        var menu = new SmartMenu([Vocabulary(1, 101, "cat"), Vocabulary(2, 102, name)]);

        var result = SmartMenuInput.Resolve(menu, name);

        Assert.Equal(102, Assert.IsType<SmartMenuSelection.Vocabulary>(result).Id);
    }

    [Theory]
    [InlineData("-c")]
    [InlineData("-s")]
    [InlineData("-t French")]
    public void Resolve_NumberOfVocabularyNamedLikeCommand_SelectsThatVocabulary(string name)
    {
        var menu = new SmartMenu([Vocabulary(1, 101, name)]);

        var result = SmartMenuInput.Resolve(menu, "1");

        Assert.Equal(101, Assert.IsType<SmartMenuSelection.Vocabulary>(result).Id);
    }

    [Theory]
    [InlineData("-s")]
    [InlineData("-statistics")]
    [InlineData("-S")]
    [InlineData(" -Statistics ")]
    public void Resolve_StatisticsCommand_ReturnsStatistics(string input)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        Assert.IsType<SmartMenuSelection.Statistics>(result);
    }

    [Theory]
    [InlineData("-c")]
    [InlineData("-C")]
    [InlineData("  -c  ")]
    [InlineData("-combined")]
    [InlineData("-COMBINED")]
    [InlineData("  -Combined  ")]
    public void Resolve_NewPracticeCommand_ReturnsNewPractice(string input)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        Assert.IsType<SmartMenuSelection.NewPractice>(result);
    }

    [Fact]
    public void Resolve_NewPracticeCommandWithVocabularyNamedLikeIt_ReturnsNewPractice()
    {
        var menu = new SmartMenu([Vocabulary(1, 101, "-c")]);

        var result = SmartMenuInput.Resolve(menu, "-c");

        Assert.IsType<SmartMenuSelection.NewPractice>(result);
    }

    [Fact]
    public void Resolve_CombinedCommandWithVocabularyNamedLikeIt_ReturnsNewPractice()
    {
        var menu = new SmartMenu([Vocabulary(1, 101, "-combined")]);

        var result = SmartMenuInput.Resolve(menu, "-combined");

        Assert.IsType<SmartMenuSelection.NewPractice>(result);
    }

    [Fact]
    public void Resolve_StatisticsCommandWithVocabularyNamedLikeIt_ReturnsStatistics()
    {
        var menu = new SmartMenu([Vocabulary(1, 101, "-statistics")]);

        var result = SmartMenuInput.Resolve(menu, "-statistics");

        Assert.IsType<SmartMenuSelection.Statistics>(result);
    }

    [Theory]
    [InlineData("-c numbers")]
    [InlineData("-s numbers")]
    public void Resolve_CommandWithoutArgumentFollowedByText_ReturnsVocabularyNotFound(string input)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        AssertMessage(VocabularyNotFound, result);
    }

    [Theory]
    [InlineData("-t 1", 11)]
    [InlineData("-t 2", 12)]
    [InlineData("-t 3", 13)]
    [InlineData("-t    3", 13)]
    [InlineData("-T 1", 11)]
    [InlineData(" -t 2 ", 12)]
    public void Resolve_ToggleWithCategoryNumber_ReturnsToggleOfThatCategory(string input, long expectedId)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        Assert.Equal(expectedId, Assert.IsType<SmartMenuSelection.ToggleCategory>(result).CategoryId);
    }

    [Theory]
    [InlineData("-t French", 11)]
    [InlineData("-t french", 11)]
    [InlineData("-T   FRENCH", 11)]
    [InlineData("-t été", 12)]
    [InlineData("-t e\u0301te\u0301", 12)]
    [InlineData("-t combined", 13)]
    public void Resolve_ToggleWithCategoryName_ReturnsToggleOfThatCategory(string input, long expectedId)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        Assert.Equal(expectedId, Assert.IsType<SmartMenuSelection.ToggleCategory>(result).CategoryId);
    }

    [Theory]
    [InlineData("-t 0")]
    [InlineData("-t 4")]
    [InlineData("-t 01")]
    [InlineData("-t German")]
    [InlineData("-t numbers")]
    [InlineData("-t")]
    public void Resolve_ToggleWithUnknownCategory_ReturnsCategoryNotFound(string input)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        AssertMessage(CategoryNotFound, result);
    }

    [Theory]
    [InlineData("-t combined", "combined")]
    [InlineData("-t   COMBINED ", "COMBINED")]
    public void Resolve_ToggleWithNameOfCombinedCategoryAndFolderCombined_ReturnsSeveralCategoriesMessage(
        string input, string name)
    {
        var menu = new SmartMenu(
        [
            Category(1, 21, "Combined"),
            Vocabulary(1, 101, "cat"),
            new SmartMenuEntry.Category(2, 22, "Combined", IsCombined: true, IsCollapsed: true),
        ]);

        var result = SmartMenuInput.Resolve(menu, input);

        AssertMessage($"Several categories are named \"{name}\": 1, 2. Enter the category number.", result);
    }

    [Fact]
    public void Resolve_ToggleWithNumberThatIsAlsoCategoryName_TogglesCategoryWithThatNumber()
    {
        var menu = new SmartMenu([Category(1, 21, "French"), Category(2, 22, "1")]);

        var result = SmartMenuInput.Resolve(menu, "-t 1");

        Assert.Equal(21, Assert.IsType<SmartMenuSelection.ToggleCategory>(result).CategoryId);
    }

    [Fact]
    public void Resolve_ToggleWithNumberThatIsNoCategoryNumber_TogglesCategoryWithThatName()
    {
        var menu = new SmartMenu([Category(1, 21, "French"), Category(2, 22, "5")]);

        var result = SmartMenuInput.Resolve(menu, "-t 5");

        Assert.Equal(22, Assert.IsType<SmartMenuSelection.ToggleCategory>(result).CategoryId);
    }

    [Fact]
    public void Resolve_ToggleWithNoBreakSpaceBeforeArgument_ReturnsToggleOfThatCategory()
    {
        var result = SmartMenuInput.Resolve(Menu(), "-t\u00A0French");

        Assert.Equal(11, Assert.IsType<SmartMenuSelection.ToggleCategory>(result).CategoryId);
    }

    [Fact]
    public void Resolve_ArchiveWithNoBreakSpaceBeforeArgument_ReturnsArchiveOfThatVocabulary()
    {
        var result = SmartMenuInput.Resolve(Menu(), "-a\u00A05");

        Assert.Equal(105, Assert.IsType<SmartMenuSelection.ArchiveCombined>(result).VocabularyId);
    }

    [Fact]
    public void Resolve_ToggleWithNameOfSeveralCategoriesAndInnerSpaces_KeepsInnerSpacesInMessage()
    {
        var menu = new SmartMenu([Category(1, 21, "big cats"), Category(2, 22, "Big Cats")]);

        var result = SmartMenuInput.Resolve(menu, "-t  big   cats ");

        AssertMessage("Several categories are named \"big   cats\": 1, 2. Enter the category number.", result);
    }

    [Fact]
    public void Resolve_ToggleWithoutSpaceBeforeArgument_ReturnsVocabularyNotFound()
    {
        var result = SmartMenuInput.Resolve(Menu(), "-tFrench");

        AssertMessage(VocabularyNotFound, result);
    }

    [Theory]
    [InlineData("-a 5")]
    [InlineData("-A   5")]
    [InlineData(" -a 5 ")]
    public void Resolve_ArchiveWithCombinedVocabularyNumber_ReturnsArchiveOfThatVocabulary(string input)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        Assert.Equal(105, Assert.IsType<SmartMenuSelection.ArchiveCombined>(result).VocabularyId);
    }

    [Theory]
    [InlineData("-a 1")]
    [InlineData("-a 3")]
    [InlineData("-a 4")]
    public void Resolve_ArchiveWithSyncedVocabularyNumber_ReturnsOnlyCombinedMessage(string input)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        AssertMessage(OnlyCombined, result);
    }

    [Theory]
    [InlineData("-a 0")]
    [InlineData("-a 6")]
    [InlineData("-a 05")]
    [InlineData("-a été verbs")]
    [InlineData("-a cat")]
    [InlineData("-a")]
    public void Resolve_ArchiveWithOtherValue_ReturnsVocabularyNotFound(string input)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        AssertMessage(VocabularyNotFound, result);
    }

    [Theory]
    [InlineData("numbers", 102)]
    [InlineData("NUMBERS", 102)]
    [InlineData(" irregular   verbs ", 103)]
    [InlineData("été verbs", 105)]
    [InlineData("e\u0301te\u0301 verbs", 105)]
    public void Resolve_VocabularyName_ReturnsThatVocabulary(string input, long expectedId)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        Assert.Equal(expectedId, Assert.IsType<SmartMenuSelection.Vocabulary>(result).Id);
    }

    [Theory]
    [InlineData("greetings", "greetings")]
    [InlineData("  GREETINGS ", "GREETINGS")]
    public void Resolve_NameOfSeveralVocabularies_ReturnsSeveralVocabulariesMessage(string input, string name)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        AssertMessage($"Several vocabularies are named \"{name}\": 1, 4. Enter the vocabulary number.", result);
    }

    [Theory]
    [InlineData("cat")]
    [InlineData("French")]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_UnknownVocabularyName_ReturnsVocabularyNotFound(string input)
    {
        var result = SmartMenuInput.Resolve(Menu(), input);

        AssertMessage(VocabularyNotFound, result);
    }

    private static void AssertMessage(string expected, SmartMenuSelection result) =>
        Assert.Equal(expected, Assert.IsType<SmartMenuSelection.Message>(result).Text);

    private static SmartMenu Menu() =>
        new(
        [
            Vocabulary(1, 101, "greetings"),
            Vocabulary(2, 102, "numbers"),
            Category(1, 11, "French"),
            Vocabulary(3, 103, "irregular verbs"),
            Vocabulary(4, 104, "Greetings"),
            new SmartMenuEntry.Category(2, 12, "Été", IsCombined: false, IsCollapsed: true),
            new SmartMenuEntry.Category(3, 13, "Combined", IsCombined: true, IsCollapsed: false),
            new SmartMenuEntry.Vocabulary(5, 105, "été verbs", IsCombined: true, Summary),
        ]);

    private static SmartMenuEntry.Category Category(int number, long id, string name) =>
        new(number, id, name, IsCombined: false, IsCollapsed: false);

    private static SmartMenuEntry.Vocabulary Vocabulary(int number, long id, string name) =>
        new(number, id, name, IsCombined: false, Summary);
}
