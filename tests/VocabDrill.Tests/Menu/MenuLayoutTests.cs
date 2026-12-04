using System.Globalization;

namespace VocabDrill.Tests;

public sealed class MenuLayoutTests
{
    private static readonly PracticeTotals NoPractice = new(0, 0, 0);

    private static readonly PracticeTotals LayoutExampleTotals = new(2100, 7800, 91200);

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

    [Fact]
    public void Render_LayoutExample_ReturnsExampleScreenLines()
    {
        var lines = MenuLayout.Render(LayoutExampleRows(), 0, 3, LayoutExampleTotals, []);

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
                "Today practice time: 35 minutes",
                "Week practice time: 2 hours, 10 minutes",
                "Total practice time: 25 hours, 20 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_LayoutExample_MarksOnlyRowsAtOrAboveThresholdAsSuccess()
    {
        var lines = MenuLayout.Render(LayoutExampleRows(), 0, 3, LayoutExampleTotals, []);

        Assert.Equal(
            [false, false, false, false, true, false, false, false, true, false, false, false, false],
            lines.Select(line => line.Success));
    }

    [Theory]
    [InlineData(0, 0, 0, "0 minutes", "0 minutes", "0 minutes")]
    [InlineData(2700, 3660, 5730, "45 minutes", "1 hour, 1 minute", "1 hour, 35 minutes")]
    [InlineData(59, 7800, 91200, "0 minutes", "2 hours, 10 minutes", "25 hours, 20 minutes")]
    public void Render_PracticeTotals_EndsWithTodayWeekAndTotalLinesInOrder(
        long todaySeconds, long weekSeconds, long totalSeconds, string today, string week, string total)
    {
        var lines = MenuLayout.Render([Row(1, "cat", 2, 0)], 0, 3, new PracticeTotals(todaySeconds, weekSeconds, totalSeconds), []);

        AssertTexts(
            [
                "",
                "Today practice time: " + today,
                "Week practice time: " + week,
                "Total practice time: " + total,
            ],
            [.. lines.TakeLast(4)]);
    }

    [Theory]
    [InlineData(3, 3, true)]
    [InlineData(2, 3, false)]
    [InlineData(99, 99, true)]
    [InlineData(98, 99, false)]
    public void Render_CompletionsAroundThreshold_MarksRowSuccessOnlyAtOrAboveThreshold(
        int completions, int threshold, bool expected)
    {
        var lines = MenuLayout.Render([Row(1, "cat", 2, completions)], 0, threshold, NoPractice, []);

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
            NoPractice,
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
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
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
            NoPractice,
            ["Theme file Solar.json is invalid. Using Dark.", "Please widen the window to at least 80 columns."]);

        Assert.Equal([false, false, false, false, false, false, true, false, false, false, false], lines.Select(line => line.Success));
    }

    [Fact]
    public void Render_NoFiles_ShowsNoFilesMessageInListAreaWithoutPageLine()
    {
        var lines = MenuLayout.Render([], 0, 3, NoPractice, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    File name                                              Words  Completions",
                "________________________________________________________________________________",
                "No files found. Add .txt files to the content folder.",
                "",
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
                "Total practice time: 0 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_NoFiles_MarksNoLineAsSuccess()
    {
        var lines = MenuLayout.Render([], 0, 1, NoPractice, []);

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
        var lines = MenuLayout.Render(Lessons(250), 0, 3, NoPractice, []);

        Assert.Equal(109, lines.Count);
        Assert.Equal("1      lesson 1                                               10     0", lines[4].Text, StringComparer.Ordinal);
        Assert.Equal("100    lesson 100                                             10     0", lines[103].Text, StringComparer.Ordinal);
        Assert.Equal("1–100 of 250. Press → for the next page.", lines[104].Text, StringComparer.Ordinal);
        Assert.Equal("", lines[105].Text, StringComparer.Ordinal);
        Assert.Equal("Today practice time: 0 minutes", lines[106].Text, StringComparer.Ordinal);
        Assert.Equal("Week practice time: 0 minutes", lines[107].Text, StringComparer.Ordinal);
        Assert.Equal("Total practice time: 0 minutes", lines[108].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_MiddleOfThreePages_ShowsFilesHundredOneToTwoHundredThenMiddlePageLine()
    {
        var lines = MenuLayout.Render(Lessons(250), 1, 3, NoPractice, []);

        Assert.Equal(109, lines.Count);
        Assert.Equal("101    lesson 101                                             10     0", lines[4].Text, StringComparer.Ordinal);
        Assert.Equal("200    lesson 200                                             10     0", lines[103].Text, StringComparer.Ordinal);
        Assert.Equal(
            "101–200 of 250. Press ← for the previous page, → for the next page.",
            lines[104].Text,
            StringComparer.Ordinal);
        Assert.Equal("", lines[105].Text, StringComparer.Ordinal);
        Assert.Equal("Today practice time: 0 minutes", lines[106].Text, StringComparer.Ordinal);
        Assert.Equal("Week practice time: 0 minutes", lines[107].Text, StringComparer.Ordinal);
        Assert.Equal("Total practice time: 0 minutes", lines[108].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_LastOfThreePages_ShowsRemainingFilesThenLastPageLine()
    {
        var lines = MenuLayout.Render(Lessons(250), 2, 3, NoPractice, []);

        Assert.Equal(59, lines.Count);
        Assert.Equal("201    lesson 201                                             10     0", lines[4].Text, StringComparer.Ordinal);
        Assert.Equal("250    lesson 250                                             10     0", lines[53].Text, StringComparer.Ordinal);
        Assert.Equal("201–250 of 250. Press ← for the previous page.", lines[54].Text, StringComparer.Ordinal);
        Assert.Equal("", lines[55].Text, StringComparer.Ordinal);
        Assert.Equal("Today practice time: 0 minutes", lines[56].Text, StringComparer.Ordinal);
        Assert.Equal("Week practice time: 0 minutes", lines[57].Text, StringComparer.Ordinal);
        Assert.Equal("Total practice time: 0 minutes", lines[58].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_ExactlyHundredFiles_ShowsNoPageLine()
    {
        var lines = MenuLayout.Render(Lessons(100), 0, 3, NoPractice, []);

        Assert.Equal(108, lines.Count);
        Assert.Equal("100    lesson 100                                             10     0", lines[103].Text, StringComparer.Ordinal);
        Assert.Equal("", lines[104].Text, StringComparer.Ordinal);
        Assert.Equal("Today practice time: 0 minutes", lines[105].Text, StringComparer.Ordinal);
        Assert.Equal("Week practice time: 0 minutes", lines[106].Text, StringComparer.Ordinal);
        Assert.Equal("Total practice time: 0 minutes", lines[107].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_CategoryContinuingOnNextPage_RepeatsSeparatorAtTopOfPage()
    {
        var rows = Lessons(102, number => number >= 99 ? "French" : null);

        var lines = MenuLayout.Render(rows, 1, 3, NoPractice, []);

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
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
                "Total practice time: 0 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_CategoryStartingAtFirstFileOfPage_ShowsSeparatorOnce()
    {
        var rows = Lessons(102, number => number >= 101 ? "French" : null);

        var lines = MenuLayout.Render(rows, 1, 3, NoPractice, []);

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
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
                "Total practice time: 0 minutes",
            ],
            lines);
    }

    [Fact]
    public void Render_FilesWithoutCategoryOnNextPage_ShowsNoSeparator()
    {
        var lines = MenuLayout.Render(Lessons(102), 1, 3, NoPractice, []);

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
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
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

        var lines = MenuLayout.Render(rows, 0, 3, NoPractice, []);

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
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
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
            NoPractice,
            ["Theme file Solar.json is invalid. Using Dark.", "Please widen the window to at least 80 columns."]);

        Assert.Equal(111, lines.Count);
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
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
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
