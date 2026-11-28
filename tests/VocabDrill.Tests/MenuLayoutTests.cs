using System.Globalization;

namespace VocabDrill.Tests;

public sealed class MenuLayoutTests
{
    [Fact]
    public void HeaderLine_Always_ReturnsColumnTitles()
    {
        var header = MenuLayout.HeaderLine();

        Assert.Equal(
            "No.    File name                                              Words  Completions",
            header,
            StringComparer.Ordinal);
    }

    [Fact]
    public void Underline_Always_ReturnsEightyUnderscores()
    {
        var underline = MenuLayout.Underline();

        Assert.Equal(
            "________________________________________________________________________________",
            underline,
            StringComparer.Ordinal);
    }

    [Theory]
    [InlineData(1, "greetings", 24, 3, "1      greetings                                              24     3")]
    [InlineData(3, "irregular verbs", 112, 1, "3      irregular verbs                                        112    1")]
    public void RowLine_LayoutExampleRow_ReturnsAlignedColumnsWithoutTrailingSpaces(
        int number, string name, int words, int completions, string expected)
    {
        var line = MenuLayout.RowLine(Row(number, name, words, completions));

        Assert.Equal(expected, line, StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_FourDigitNumber_PadsNumberToFiveColumns()
    {
        var line = MenuLayout.RowLine(Row(3000, "cat", 2, 0));

        Assert.Equal(
            "3000   cat                                                    2      0",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_FiveDigitWordsAndTenDigitCompletions_FillsTheirColumns()
    {
        var line = MenuLayout.RowLine(Row(12, "summer", 99999, 2147483647));

        Assert.Equal(
            "12     summer                                                 99999  2147483647",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_NameOfFiftyThreeCharacters_KeepsWholeName()
    {
        var line = MenuLayout.RowLine(Row(1, "summer holiday words from the french seaside villages", 24, 3));

        Assert.Equal(
            "1      summer holiday words from the french seaside villages  24     3",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_NameOfFiftyFourCharacters_CutsToFiftyTwoPlusEllipsis()
    {
        var line = MenuLayout.RowLine(Row(1, "summer holiday words from all the french seaside towns", 24, 3));

        Assert.Equal(
            "1      summer holiday words from all the french seaside tow…  24     3",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_DecomposedShortName_PadsByUserPerceivedCharacters()
    {
        var line = MenuLayout.RowLine(Row(1, "été", 24, 3));

        Assert.Equal(
            "1      été                                                    24     3",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_DecomposedNameOfFiftyThreeUserPerceivedCharacters_KeepsWholeName()
    {
        var line = MenuLayout.RowLine(Row(1, "summer holiday words from the french été seaside town", 24, 3));

        Assert.Equal(
            "1      summer holiday words from the french été seaside town  24     3",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_DecomposedNameOfFiftyFourUserPerceivedCharacters_CutsToFiftyTwoPlusEllipsis()
    {
        var line = MenuLayout.RowLine(Row(1, "summer holiday words from the french seaside, étés été", 24, 3));

        Assert.Equal(
            "1      summer holiday words from the french seaside, étés é…  24     3",
            line,
            StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("French", "==================================== FRENCH ====================================")]
    [InlineData("Verbs 1", "=================================== VERBS 1 ====================================")]
    public void SeparatorLine_CategorySeparatorExample_ReturnsCenteredUpperCaseName(string category, string expected)
    {
        var line = MenuLayout.SeparatorLine(category);

        Assert.Equal(expected, line, StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_LowerCaseAccentedName_UpperCasesAccents()
    {
        var line = MenuLayout.SeparatorLine("été");

        Assert.Equal(
            "===================================== ÉTÉ ======================================",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_DecomposedName_CentersByUserPerceivedCharacters()
    {
        var line = MenuLayout.SeparatorLine("été");

        Assert.Equal(
            "===================================== ÉTÉ ======================================",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_TurkishCurrentCulture_UpperCasesWithInvariantCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        string line;
        try
        {
            line = MenuLayout.SeparatorLine("Irregular verbs");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        Assert.Equal(
            "=============================== IRREGULAR VERBS ================================",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_NameOfSeventyFourCharacters_KeepsWholeName()
    {
        var line = MenuLayout.SeparatorLine("french verbs and nouns for the summer holiday at the seaside village of ni");

        Assert.Equal(
            "== FRENCH VERBS AND NOUNS FOR THE SUMMER HOLIDAY AT THE SEASIDE VILLAGE OF NI ==",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_NameOfSeventyFiveCharacters_CutsToSeventyThreePlusEllipsis()
    {
        var line = MenuLayout.SeparatorLine("french verbs and nouns for the summer holiday at the seaside village of nic");

        Assert.Equal(
            "== FRENCH VERBS AND NOUNS FOR THE SUMMER HOLIDAY AT THE SEASIDE VILLAGE OF N… ==",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_DecomposedNameOfSeventyFiveUserPerceivedCharacters_CutsToSeventyThreePlusEllipsis()
    {
        var line = MenuLayout.SeparatorLine("french verbs and nouns for the summer holiday at the seaside villages été a");

        Assert.Equal(
            "== FRENCH VERBS AND NOUNS FOR THE SUMMER HOLIDAY AT THE SEASIDE VILLAGES ÉTÉ… ==",
            line,
            StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("French")]
    [InlineData("Verbs 1")]
    [InlineData("été")]
    [InlineData("été")]
    [InlineData("french verbs and nouns for the summer holiday at the seaside village of ni")]
    [InlineData("french verbs and nouns for the summer holiday at the seaside village of nic")]
    [InlineData("french verbs and nouns for the summer holiday at the seaside villages été a")]
    public void SeparatorLine_AnyName_IsEightyUserPerceivedCharactersLong(string category)
    {
        var line = MenuLayout.SeparatorLine(category);

        Assert.Equal(80, new StringInfo(line).LengthInTextElements);
    }

    [Fact]
    public void Render_LayoutExample_ReturnsExampleScreenLines()
    {
        var lines = MenuLayout.Render(LayoutExampleRows(), 0, 3, 91200, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    File name                                              Words  Completions",
                "________________________________________________________________________________",
                "1      greetings                                              24     3",
                "2      numbers                                                40     0",
                "==================================== FRENCH ====================================",
                "3      irregular verbs                                        112    1",
                "4      food                                                   35     5",
                "",
                "Total practice time: 25 hours, 20 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_LayoutExample_MarksOnlyRowsAtOrAboveThresholdAsSuccess()
    {
        var lines = MenuLayout.Render(LayoutExampleRows(), 0, 3, 91200, []);

        Assert.Equal(
            [false, false, false, false, true, false, false, false, true, false, false],
            lines.Select(line => line.Success));
    }

    [Theory]
    [InlineData(3, 3, true)]
    [InlineData(2, 3, false)]
    [InlineData(99, 99, true)]
    [InlineData(98, 99, false)]
    public void Render_CompletionsAroundThreshold_MarksRowSuccessOnlyAtOrAboveThreshold(
        int completions, int threshold, bool expected)
    {
        var lines = MenuLayout.Render([Row(1, "cat", 2, completions)], 0, threshold, 0, []);

        var row = Assert.Single(
            lines,
            line => line.Text == "1      cat                                                    2      " + completions.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(expected, row.Success);
    }

    [Fact]
    public void Render_TwoMessages_ShowsMessagesFirstInGivenOrder()
    {
        var lines = MenuLayout.Render(
            [Row(1, "cat", 2, 3)],
            0,
            3,
            0,
            ["Theme file Solar.json is invalid. Using Dark.", "Please widen the window to at least 80 columns."]);

        AssertTexts(
            [
                "Theme file Solar.json is invalid. Using Dark.",
                "Please widen the window to at least 80 columns.",
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    File name                                              Words  Completions",
                "________________________________________________________________________________",
                "1      cat                                                    2      3",
                "",
                "Total practice time: 0 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_TwoMessages_DoesNotMarkMessagesAsSuccess()
    {
        var lines = MenuLayout.Render(
            [Row(1, "cat", 2, 3)],
            0,
            3,
            0,
            ["Theme file Solar.json is invalid. Using Dark.", "Please widen the window to at least 80 columns."]);

        Assert.Equal([false, false, false, false, false, false, true, false, false], lines.Select(line => line.Success));
    }

    [Fact]
    public void Render_NoFiles_ShowsNoFilesMessageInListAreaWithoutPageLine()
    {
        var lines = MenuLayout.Render([], 0, 3, 0, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    File name                                              Words  Completions",
                "________________________________________________________________________________",
                "No files found. Add .txt files to the content folder.",
                "",
                "Total practice time: 0 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_NoFiles_MarksNoLineAsSuccess()
    {
        var lines = MenuLayout.Render([], 0, 1, 0, []);

        Assert.All(lines, line => Assert.False(line.Success));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(100, 1)]
    [InlineData(101, 2)]
    [InlineData(250, 3)]
    [InlineData(3000, 30)]
    public void PageCount_FileCount_ReturnsPagesOfHundredFilesAndAtLeastOne(int fileCount, int expected)
    {
        var pages = MenuLayout.PageCount(fileCount);

        Assert.Equal(expected, pages);
    }

    [Fact]
    public void Render_FirstOfThreePages_ShowsFilesOneToHundredThenFirstPageLine()
    {
        var lines = MenuLayout.Render(Lessons(250), 0, 3, 0, []);

        Assert.Equal(107, lines.Count);
        Assert.Equal("1      lesson 1                                               10     0", lines[4].Text, StringComparer.Ordinal);
        Assert.Equal("100    lesson 100                                             10     0", lines[103].Text, StringComparer.Ordinal);
        Assert.Equal("1–100 of 250. Press → for the next page.", lines[104].Text, StringComparer.Ordinal);
        Assert.Equal("", lines[105].Text, StringComparer.Ordinal);
        Assert.Equal("Total practice time: 0 minutes", lines[106].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_MiddleOfThreePages_ShowsFilesHundredOneToTwoHundredThenMiddlePageLine()
    {
        var lines = MenuLayout.Render(Lessons(250), 1, 3, 0, []);

        Assert.Equal(107, lines.Count);
        Assert.Equal("101    lesson 101                                             10     0", lines[4].Text, StringComparer.Ordinal);
        Assert.Equal("200    lesson 200                                             10     0", lines[103].Text, StringComparer.Ordinal);
        Assert.Equal(
            "101–200 of 250. Press ← for the previous page, → for the next page.",
            lines[104].Text,
            StringComparer.Ordinal);
        Assert.Equal("", lines[105].Text, StringComparer.Ordinal);
        Assert.Equal("Total practice time: 0 minutes", lines[106].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_LastOfThreePages_ShowsRemainingFilesThenLastPageLine()
    {
        var lines = MenuLayout.Render(Lessons(250), 2, 3, 0, []);

        Assert.Equal(57, lines.Count);
        Assert.Equal("201    lesson 201                                             10     0", lines[4].Text, StringComparer.Ordinal);
        Assert.Equal("250    lesson 250                                             10     0", lines[53].Text, StringComparer.Ordinal);
        Assert.Equal("201–250 of 250. Press ← for the previous page.", lines[54].Text, StringComparer.Ordinal);
        Assert.Equal("", lines[55].Text, StringComparer.Ordinal);
        Assert.Equal("Total practice time: 0 minutes", lines[56].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_ExactlyHundredFiles_ShowsNoPageLine()
    {
        var lines = MenuLayout.Render(Lessons(100), 0, 3, 0, []);

        Assert.Equal(106, lines.Count);
        Assert.Equal("100    lesson 100                                             10     0", lines[103].Text, StringComparer.Ordinal);
        Assert.Equal("", lines[104].Text, StringComparer.Ordinal);
        Assert.Equal("Total practice time: 0 minutes", lines[105].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_CategoryContinuingOnNextPage_RepeatsSeparatorAtTopOfPage()
    {
        var rows = Lessons(102, number => number >= 99 ? "French" : null);

        var lines = MenuLayout.Render(rows, 1, 3, 0, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    File name                                              Words  Completions",
                "________________________________________________________________________________",
                "==================================== FRENCH ====================================",
                "101    lesson 101                                             10     0",
                "102    lesson 102                                             10     0",
                "101–102 of 102. Press ← for the previous page.",
                "",
                "Total practice time: 0 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_CategoryStartingAtFirstFileOfPage_ShowsSeparatorOnce()
    {
        var rows = Lessons(102, number => number >= 101 ? "French" : null);

        var lines = MenuLayout.Render(rows, 1, 3, 0, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    File name                                              Words  Completions",
                "________________________________________________________________________________",
                "==================================== FRENCH ====================================",
                "101    lesson 101                                             10     0",
                "102    lesson 102                                             10     0",
                "101–102 of 102. Press ← for the previous page.",
                "",
                "Total practice time: 0 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_FilesWithoutCategoryOnNextPage_ShowsNoSeparator()
    {
        var lines = MenuLayout.Render(Lessons(102), 1, 3, 0, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    File name                                              Words  Completions",
                "________________________________________________________________________________",
                "101    lesson 101                                             10     0",
                "102    lesson 102                                             10     0",
                "101–102 of 102. Press ← for the previous page.",
                "",
                "Total practice time: 0 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_TwoCategoriesOnOnePage_ShowsEachSeparatorBeforeItsRows()
    {
        MenuRow[] rows =
        [
            new(1, new MenuFile("/content/French/food.txt", "food", "French"), 35, 0),
            new(2, new MenuFile("/content/French/irregular.txt", "irregular", "French"), 112, 0),
            new(3, new MenuFile("/content/Spanish/irregular.txt", "irregular", "Spanish"), 80, 0),
        ];

        var lines = MenuLayout.Render(rows, 0, 3, 0, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    File name                                              Words  Completions",
                "________________________________________________________________________________",
                "==================================== FRENCH ====================================",
                "1      food                                                   35     0",
                "2      irregular                                              112    0",
                "=================================== SPANISH ====================================",
                "3      irregular                                              80     0",
                "",
                "Total practice time: 0 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_TwoMessagesOnFirstOfThreePages_ShowsMessagesFirstAndPageLineAfterList()
    {
        var lines = MenuLayout.Render(
            Lessons(250),
            0,
            3,
            0,
            ["Theme file Solar.json is invalid. Using Dark.", "Please widen the window to at least 80 columns."]);

        Assert.Equal(109, lines.Count);
        AssertTexts(
            [
                "Theme file Solar.json is invalid. Using Dark.",
                "Please widen the window to at least 80 columns.",
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    File name                                              Words  Completions",
                "________________________________________________________________________________",
                "1      lesson 1                                               10     0",
            ],
            [.. lines.Take(7)]);
        AssertTexts(
            [
                "100    lesson 100                                             10     0",
                "1–100 of 250. Press → for the next page.",
                "",
                "Total practice time: 0 minutes",
            ],
            [.. lines.Skip(105)]);
    }

    private static void AssertTexts(string[] expected, IReadOnlyList<MenuLine> lines) =>
        Assert.Equal(expected, lines.Select(line => line.Text), StringComparer.Ordinal);

    private static MenuRow[] LayoutExampleRows() =>
    [
        Row(1, "greetings", 24, 3),
        Row(2, "numbers", 40, 0),
        new(3, new MenuFile("/content/French/irregular verbs.txt", "irregular verbs", "French"), 112, 1),
        new(4, new MenuFile("/content/French/food.txt", "food", "French"), 35, 5),
    ];

    private static MenuRow[] Lessons(int count) => Lessons(count, _ => null);

    private static MenuRow[] Lessons(int count, Func<int, string?> category) =>
    [
        .. Enumerable.Range(1, count).Select(number =>
            new MenuRow(number, new MenuFile($"/content/lesson {number}.txt", $"lesson {number}", category(number)), 10, 0)),
    ];

    private static MenuRow Row(int number, string name, int words, int completions) =>
        new(number, new MenuFile($"/content/{name}.txt", name, null), words, completions);
}
