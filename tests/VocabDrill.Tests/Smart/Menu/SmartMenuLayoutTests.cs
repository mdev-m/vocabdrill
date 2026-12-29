using System.Globalization;

namespace VocabDrill.Tests;

public sealed class SmartMenuLayoutTests
{
    private static readonly SuccessThresholds DefaultThresholds = new(80, 3);

    private static readonly SuccessThresholds ZeroThresholds = new(0, 0);

    private static readonly PracticeTotals NoPractice = new(0, 0, 0);

    private static readonly PracticeTotals LayoutExampleTotals = new(2100, 7800, 91200);

    [Fact]
    public void HeaderLine_Always_ReturnsColumnTitles()
    {
        var header = SmartMenuLayout.HeaderLine();

        Assert.Equal(
            "No.    Vocabulary                              Words  Rate  Reps  Last practiced",
            header,
            StringComparer.Ordinal);
    }

    [Theory]
    [InlineData(1, "greetings", 24, 0.85, 4, "2026-12-20", "1      greetings                               24     85%   4     2026-12-20")]
    [InlineData(2, "numbers", 40, 0.0, 0, null, "2      numbers                                 40     0%    0")]
    [InlineData(3, "irregular verbs", 112, 0.41, 2, "2026-12-22", "3      irregular verbs                         112    41%   2     2026-12-22")]
    public void RowLine_LayoutExampleRow_ReturnsAlignedColumnsWithoutTrailingSpaces(
        int number, string name, int words, double rate, int repetitions, string? lastPracticed, string expected)
    {
        var line = SmartMenuLayout.RowLine(Vocabulary(number, name, words, rate, repetitions, lastPracticed));

        Assert.Equal(expected, line, StringComparer.Ordinal);
    }

    [Theory]
    [InlineData(0.0, "1      cat                                     2      0%    4")]
    [InlineData(0.796, "1      cat                                     2      79%   4")]
    [InlineData(0.8, "1      cat                                     2      80%   4")]
    [InlineData(0.9999, "1      cat                                     2      99%   4")]
    [InlineData(0.7999999999999999, "1      cat                                     2      80%   4")]
    [InlineData(1.0, "1      cat                                     2      100%  4")]
    public void RowLine_Rate_ShowsWholePercentRoundedDown(double rate, string expected)
    {
        var line = SmartMenuLayout.RowLine(Vocabulary(1, "cat", 2, rate, 4, null));

        Assert.Equal(expected, line, StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_FiveDigitNumberAndWordsWithFullRateAndFourDigitRepetitions_FillsTheirColumns()
    {
        var line = SmartMenuLayout.RowLine(Vocabulary(12345, "summer", 99999, 1.0, 9999, "2027-01-05"));

        Assert.Equal(
            "12345  summer                                  99999  100%  9999  2027-01-05",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_LastPracticedUnderFrenchCulture_ShowsIsoDate()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        try
        {
            var line = SmartMenuLayout.RowLine(Vocabulary(1, "été", 24, 0.85, 4, "2027-01-05"));

            Assert.Equal(
                "1      été                                     24     85%   4     2027-01-05",
                line,
                StringComparer.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void RowLine_NameOfThirtyEightCharacters_KeepsWholeName()
    {
        var line = SmartMenuLayout.RowLine(Vocabulary(1, "summer holiday words from french coast", 24, 0.85, 4, "2026-12-20"));

        Assert.Equal(
            "1      summer holiday words from french coast  24     85%   4     2026-12-20",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_NameOfThirtyNineCharacters_CutsToThirtySevenPlusEllipsis()
    {
        var line = SmartMenuLayout.RowLine(Vocabulary(1, "summer holiday words from french shores", 24, 0.85, 4, "2026-12-20"));

        Assert.Equal(
            "1      summer holiday words from french shor…  24     85%   4     2026-12-20",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_DecomposedShortName_PadsByUserPerceivedCharacters()
    {
        var line = SmartMenuLayout.RowLine(Vocabulary(1, "e\u0301te\u0301", 24, 0.85, 4, "2026-12-20"));

        Assert.Equal(
            "1      e\u0301te\u0301                                     24     85%   4     2026-12-20",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_DecomposedNameOfThirtyEightUserPerceivedCharacters_KeepsWholeName()
    {
        var line = SmartMenuLayout.RowLine(
            Vocabulary(1, "summer holiday words in my french e\u0301te\u0301s", 24, 0.85, 4, "2026-12-20"));

        Assert.Equal(
            "1      summer holiday words in my french e\u0301te\u0301s  24     85%   4     2026-12-20",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_DecomposedNameOfThirtyNineUserPerceivedCharacters_CutsToThirtySevenPlusEllipsis()
    {
        var line = SmartMenuLayout.RowLine(
            Vocabulary(1, "summer holiday words for my french e\u0301te\u0301s", 24, 0.85, 4, "2026-12-20"));

        Assert.Equal(
            "1      summer holiday words for my french e\u0301t…  24     85%   4     2026-12-20",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void Render_LayoutExample_ReturnsExampleScreenLines()
    {
        var lines = SmartMenuLayout.Render(LayoutExampleMenu(), 0, DefaultThresholds, LayoutExampleTotals, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    Vocabulary                              Words  Rate  Reps  Last practiced",
                "________________________________________________________________________________",
                "1      greetings                               24     85%   4     2026-12-20",
                "2      numbers                                 40     0%    0",
                "================================== 1. FRENCH ===================================",
                "3      irregular verbs                         112    41%   2     2026-12-22",
                "================================= 2. COMBINED ==================================",
                "",
                "Today practice time: 35 minutes",
                "Week practice time: 2 hours, 10 minutes",
                "Total practice time: 25 hours, 20 minutes",
                "",
                "Commands: -s statistics, -t toggle category, -c new practice",
            ],
            lines);
    }

    [Fact]
    public void Render_LayoutExample_MarksOnlyRowReachingBothThresholdsAsSuccess()
    {
        var lines = SmartMenuLayout.Render(LayoutExampleMenu(), 0, DefaultThresholds, LayoutExampleTotals, []);

        Assert.Equal(
            [false, false, false, false, true, false, false, false, false, false, false, false, false, false, false],
            lines.Select(line => line.Success));
    }

    [Theory]
    [InlineData(0.8, 3, true)]
    [InlineData(1.0, 2, false)]
    [InlineData(0.79, 4, false)]
    public void Render_RateAndRepetitions_MarksRowSuccessOnlyWhenBothThresholdsAreReached(double rate, int repetitions, bool expected)
    {
        var menu = new SmartMenu([Vocabulary(1, "cat", 2, rate, repetitions, null)]);

        var lines = SmartMenuLayout.Render(menu, 0, DefaultThresholds, NoPractice, []);

        var row = Assert.Single(lines, line => line.Text.StartsWith("1      cat", StringComparison.Ordinal));
        Assert.Equal(expected, row.Success);
    }

    [Fact]
    public void Render_NoEntries_ShowsNoVocabulariesMessageInListAreaWithoutPageLine()
    {
        var lines = SmartMenuLayout.Render(new SmartMenu([]), 0, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    Vocabulary                              Words  Rate  Reps  Last practiced",
                "________________________________________________________________________________",
                "No vocabularies found. Add .txt files to the content folder.",
                "",
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
                "Total practice time: 0 minutes",
                "",
                "Commands: -s statistics, -t toggle category, -c new practice",
            ],
            lines);
    }

    [Fact]
    public void Render_NoEntriesWithZeroThresholds_MarksNoLineAsSuccess()
    {
        var lines = SmartMenuLayout.Render(new SmartMenu([]), 0, ZeroThresholds, NoPractice, []);

        Assert.All(lines, line => Assert.False(line.Success));
    }

    [Fact]
    public void Render_OnlyCollapsedCategories_ShowsTheirSeparatorsWithoutNoVocabulariesMessage()
    {
        var menu = new SmartMenu([Category(1, "French", isCollapsed: true), Category(2, "Travel", isCollapsed: true)]);

        var lines = SmartMenuLayout.Render(menu, 0, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    Vocabulary                              Words  Rate  Reps  Last practiced",
                "________________________________________________________________________________",
                "================================== 1. FRENCH ===================================",
                "================================== 2. TRAVEL ===================================",
                "",
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
                "Total practice time: 0 minutes",
                "",
                "Commands: -s statistics, -t toggle category, -c new practice",
            ],
            lines);
    }

    [Fact]
    public void Render_CategoryNameLongerThanSeparator_CutsNumberedTitleToSeventyThreePlusEllipsis()
    {
        var menu = new SmartMenu(
        [
            Category(1, "vocabulary of the french seaside villages and the long summer holiday words"),
            Vocabulary(1, "cat", 2, 0.0, 4, null),
        ]);

        var lines = SmartMenuLayout.Render(menu, 0, DefaultThresholds, NoPractice, []);

        Assert.Equal(
            "== 1. VOCABULARY OF THE FRENCH SEASIDE VILLAGES AND THE LONG SUMMER HOLIDAY … ==",
            lines[4].Text,
            StringComparer.Ordinal);
    }

    [Fact]
    public void Render_TwoMessages_ShowsMessagesFirstInGivenOrder()
    {
        var menu = new SmartMenu([Vocabulary(1, "cat", 2, 0.85, 4, null)]);

        var lines = SmartMenuLayout.Render(
            menu,
            0,
            DefaultThresholds,
            NoPractice,
            ["French/food.txt: The file is empty.", "Please widen the window to at least 80 columns."]);

        AssertTexts(
            [
                "French/food.txt: The file is empty.",
                "Please widen the window to at least 80 columns.",
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    Vocabulary                              Words  Rate  Reps  Last practiced",
                "________________________________________________________________________________",
                "1      cat                                     2      85%   4",
                "",
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
                "Total practice time: 0 minutes",
                "",
                "Commands: -s statistics, -t toggle category, -c new practice",
            ],
            lines);
    }

    [Fact]
    public void Render_TwoMessages_DoesNotMarkMessagesAsSuccess()
    {
        var menu = new SmartMenu([Vocabulary(1, "cat", 2, 0.85, 4, null)]);

        var lines = SmartMenuLayout.Render(
            menu,
            0,
            DefaultThresholds,
            NoPractice,
            ["French/food.txt: The file is empty.", "Please widen the window to at least 80 columns."]);

        Assert.Equal([false, false, false, false, false, false, true, false, false, false, false, false, false], lines.Select(line => line.Success));
    }

    [Theory]
    [InlineData(0, 0, 0, "0 minutes", "0 minutes", "0 minutes")]
    [InlineData(2700, 3660, 5730, "45 minutes", "1 hour, 1 minute", "1 hour, 35 minutes")]
    [InlineData(59, 7800, 91200, "0 minutes", "2 hours, 10 minutes", "25 hours, 20 minutes")]
    public void Render_PracticeTotals_ShowsTodayWeekAndTotalLinesInOrderBeforeCommandsLine(
        long todaySeconds, long weekSeconds, long totalSeconds, string today, string week, string total)
    {
        var menu = new SmartMenu([Vocabulary(1, "cat", 2, 0.0, 4, null)]);

        var lines = SmartMenuLayout.Render(menu, 0, DefaultThresholds, new PracticeTotals(todaySeconds, weekSeconds, totalSeconds), []);

        AssertTexts(
            [
                "",
                "Today practice time: " + today,
                "Week practice time: " + week,
                "Total practice time: " + total,
                "",
                "Commands: -s statistics, -t toggle category, -c new practice",
            ],
            [.. lines.TakeLast(6)]);
    }

    [Fact]
    public void Render_SecondOfTwoPages_EndsWithCommandsLineAfterTotalPracticeTime()
    {
        var lines = SmartMenuLayout.Render(new SmartMenu([.. Lessons(101)]), 1, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "Total practice time: 0 minutes",
                "",
                "Commands: -s statistics, -t toggle category, -c new practice",
            ],
            [.. lines.TakeLast(3)]);
    }

    [Fact]
    public void Render_RowAboveZeroThresholds_DoesNotMarkCommandsLineAsSuccess()
    {
        var menu = new SmartMenu([Vocabulary(1, "cat", 2, 1.0, 4, null)]);

        var lines = SmartMenuLayout.Render(menu, 0, ZeroThresholds, NoPractice, []);

        var commands = Assert.Single(
            lines,
            line => string.Equals(line.Text, "Commands: -s statistics, -t toggle category, -c new practice", StringComparison.Ordinal));
        Assert.False(commands.Success);
    }

    [Fact]
    public void Render_RowAboveZeroThresholds_PutsPlainEmptyLineBetweenTotalTimeAndCommandsLines()
    {
        var menu = new SmartMenu([Vocabulary(1, "cat", 2, 1.0, 4, null)]);

        var lines = SmartMenuLayout.Render(menu, 0, ZeroThresholds, NoPractice, []);

        var commandsIndex = lines.ToList().FindIndex(
            line => string.Equals(line.Text, "Commands: -s statistics, -t toggle category, -c new practice", StringComparison.Ordinal));
        Assert.Equal("", lines[commandsIndex - 1].Text, StringComparer.Ordinal);
        Assert.False(lines[commandsIndex - 1].Success);
        Assert.Equal("Total practice time: 0 minutes", lines[commandsIndex - 2].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_ExpandedCombinedCategory_ShowsCombinedSeparatorBeforeItsRows()
    {
        var menu = new SmartMenu(
        [
            Category(1, "French"),
            Vocabulary(1, "food", 35, 0.5, 3, "2026-12-21"),
            new SmartMenuEntry.Category(2, 2, "Combined", IsCombined: true, IsCollapsed: false),
            new SmartMenuEntry.Vocabulary(2, 7, "hard words", IsCombined: true, new VocabularySummary(20, 0.3, 0, new DateOnly(2026, 12, 22))),
        ]);

        var lines = SmartMenuLayout.Render(menu, 0, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "================================== 1. FRENCH ===================================",
                "1      food                                    35     50%   3     2026-12-21",
                "================================= 2. COMBINED ==================================",
                "2      hard words                              20     30%   0     2026-12-22",
            ],
            [.. lines.Skip(4).Take(4)]);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(100, 1)]
    [InlineData(101, 2)]
    [InlineData(250, 3)]
    public void PageCount_VocabularyCount_ReturnsPagesOfHundredVocabulariesAndAtLeastOne(int vocabularyCount, int expected)
    {
        var pages = SmartMenuLayout.PageCount(new SmartMenu([.. Lessons(vocabularyCount)]));

        Assert.Equal(expected, pages);
    }

    [Fact]
    public void PageCount_HundredVocabulariesAndCollapsedCategories_CountsOnlyVocabularies()
    {
        var menu = new SmartMenu(
        [
            .. Lessons(100),
            Category(1, "French", isCollapsed: true),
            Category(2, "Travel", isCollapsed: true),
        ]);

        var pages = SmartMenuLayout.PageCount(menu);

        Assert.Equal(1, pages);
    }

    [Fact]
    public void Render_FirstOfThreePages_ShowsVocabulariesOneToHundredThenFirstPageLine()
    {
        var lines = SmartMenuLayout.Render(new SmartMenu([.. Lessons(250)]), 0, DefaultThresholds, NoPractice, []);

        Assert.Equal(111, lines.Count);
        Assert.Equal("1      lesson 1                                10     0%    0", lines[4].Text, StringComparer.Ordinal);
        Assert.Equal("100    lesson 100                              10     0%    0", lines[103].Text, StringComparer.Ordinal);
        Assert.Equal("1–100 of 250. Press → for the next page.", lines[104].Text, StringComparer.Ordinal);
        Assert.Equal("", lines[105].Text, StringComparer.Ordinal);
        Assert.Equal("Today practice time: 0 minutes", lines[106].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_MiddleOfThreePages_ShowsVocabulariesHundredOneToTwoHundredThenMiddlePageLine()
    {
        var lines = SmartMenuLayout.Render(new SmartMenu([.. Lessons(250)]), 1, DefaultThresholds, NoPractice, []);

        Assert.Equal(111, lines.Count);
        Assert.Equal("101    lesson 101                              10     0%    0", lines[4].Text, StringComparer.Ordinal);
        Assert.Equal("200    lesson 200                              10     0%    0", lines[103].Text, StringComparer.Ordinal);
        Assert.Equal(
            "101–200 of 250. Press ← for the previous page, → for the next page.",
            lines[104].Text,
            StringComparer.Ordinal);
    }

    [Fact]
    public void Render_LastOfThreePages_ShowsRemainingVocabulariesThenLastPageLine()
    {
        var lines = SmartMenuLayout.Render(new SmartMenu([.. Lessons(250)]), 2, DefaultThresholds, NoPractice, []);

        Assert.Equal(61, lines.Count);
        Assert.Equal("201    lesson 201                              10     0%    0", lines[4].Text, StringComparer.Ordinal);
        Assert.Equal("250    lesson 250                              10     0%    0", lines[53].Text, StringComparer.Ordinal);
        Assert.Equal("201–250 of 250. Press ← for the previous page.", lines[54].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_ExactlyHundredVocabularies_ShowsNoPageLine()
    {
        var lines = SmartMenuLayout.Render(new SmartMenu([.. Lessons(100)]), 0, DefaultThresholds, NoPractice, []);

        Assert.Equal(110, lines.Count);
        Assert.Equal("100    lesson 100                              10     0%    0", lines[103].Text, StringComparer.Ordinal);
        Assert.Equal("", lines[104].Text, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_CategoryContinuingOnNextPage_RepeatsNumberedSeparatorAtTopOfPage()
    {
        var menu = new SmartMenu(
        [
            .. Lessons(98),
            Category(1, "French"),
            .. Lessons(99, 102),
        ]);

        var lines = SmartMenuLayout.Render(menu, 1, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    Vocabulary                              Words  Rate  Reps  Last practiced",
                "________________________________________________________________________________",
                "================================== 1. FRENCH ===================================",
                "101    lesson 101                              10     0%    0",
                "102    lesson 102                              10     0%    0",
                "101–102 of 102. Press ← for the previous page.",
                "",
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
                "Total practice time: 0 minutes",
                "",
                "Commands: -s statistics, -t toggle category, -c new practice",
            ],
            lines);
    }

    [Fact]
    public void Render_CategoryStartingAtFirstVocabularyOfPage_ShowsSeparatorOnce()
    {
        var menu = new SmartMenu(
        [
            .. Lessons(100),
            Category(1, "French"),
            .. Lessons(101, 102),
        ]);

        var lines = SmartMenuLayout.Render(menu, 1, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "================================== 1. FRENCH ===================================",
                "101    lesson 101                              10     0%    0",
                "102    lesson 102                              10     0%    0",
                "101–102 of 102. Press ← for the previous page.",
            ],
            [.. lines.Skip(4).Take(4)]);
    }

    [Fact]
    public void Render_VocabulariesWithoutCategoryOnNextPage_ShowNoSeparator()
    {
        var lines = SmartMenuLayout.Render(new SmartMenu([.. Lessons(102)]), 1, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "101    lesson 101                              10     0%    0",
                "102    lesson 102                              10     0%    0",
                "101–102 of 102. Press ← for the previous page.",
            ],
            [.. lines.Skip(4).Take(3)]);
    }

    [Fact]
    public void Render_CollapsedCategoryAfterHundredthVocabulary_EndsFirstPageAfterRowHundred()
    {
        var lines = SmartMenuLayout.Render(CollapsedCategoryAtPageBreak(), 0, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "100    lesson 100                              10     0%    0",
                "================================== 1. FRENCH ===================================",
                "1–100 of 101. Press → for the next page.",
            ],
            [.. lines.Skip(103).Take(3)]);
    }

    [Fact]
    public void Render_CollapsedCategoryAfterHundredthVocabulary_IsNotShownOnSecondPage()
    {
        var lines = SmartMenuLayout.Render(CollapsedCategoryAtPageBreak(), 1, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "WELCOME TO VOCABDRILL!",
                "",
                "No.    Vocabulary                              Words  Rate  Reps  Last practiced",
                "________________________________________________________________________________",
                "================================== 2. TRAVEL ===================================",
                "101    lesson 101                              10     0%    0",
                "101–101 of 101. Press ← for the previous page.",
                "",
                "Today practice time: 0 minutes",
                "Week practice time: 0 minutes",
                "Total practice time: 0 minutes",
                "",
                "Commands: -s statistics, -t toggle category, -c new practice",
            ],
            lines);
    }

    [Fact]
    public void Render_CollapsedCategoryAfterHundredFiftiethVocabulary_ShowsSeparatorAfterRowHundredFiftyOnSecondPage()
    {
        var lines = SmartMenuLayout.Render(CollapsedCategoryOnSecondPage(), 1, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "150    lesson 150                              10     0%    0",
                "================================== 1. FRENCH ===================================",
                "================================== 2. TRAVEL ===================================",
                "151    lesson 151                              10     0%    0",
            ],
            [.. lines.Skip(53).Take(4)]);
    }

    [Fact]
    public void Render_CollapsedCategoryAfterHundredFiftiethVocabulary_IsNotShownOnFirstPage()
    {
        var lines = SmartMenuLayout.Render(CollapsedCategoryOnSecondPage(), 0, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "100    lesson 100                              10     0%    0",
                "1–100 of 160. Press → for the next page.",
            ],
            [.. lines.Skip(103).Take(2)]);
    }

    [Fact]
    public void Render_ExpandedCategoryStartingAtHundredFirstVocabulary_IsNotShownOnFirstPage()
    {
        var menu = new SmartMenu(
        [
            .. Lessons(100),
            Category(1, "French"),
            .. Lessons(101, 102),
        ]);

        var lines = SmartMenuLayout.Render(menu, 0, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "100    lesson 100                              10     0%    0",
                "1–100 of 102. Press → for the next page.",
            ],
            [.. lines.Skip(103).Take(2)]);
    }

    [Fact]
    public void Render_CollapsedCategoryFirstWithMoreThanHundredVocabulariesAfter_ShowsSeparatorFirstOnFirstPage()
    {
        var lines = SmartMenuLayout.Render(CollapsedCategoryFirst(), 0, DefaultThresholds, NoPractice, []);

        AssertTexts(
            [
                "================================== 1. FRENCH ===================================",
                "1      lesson 1                                10     0%    0",
            ],
            [.. lines.Skip(4).Take(2)]);
    }

    private static void AssertTexts(string[] expected, IReadOnlyList<MenuLine> lines) =>
        Assert.Equal(expected, lines.Select(line => line.Text), StringComparer.Ordinal);

    private static SmartMenu LayoutExampleMenu() =>
        new(
        [
            Vocabulary(1, "greetings", 24, 0.85, 4, "2026-12-20"),
            Vocabulary(2, "numbers", 40, 0.0, 0, null),
            Category(1, "French"),
            Vocabulary(3, "irregular verbs", 112, 0.41, 2, "2026-12-22"),
            new SmartMenuEntry.Category(2, 2, "Combined", IsCombined: true, IsCollapsed: true),
        ]);

    private static SmartMenu CollapsedCategoryAtPageBreak() =>
        new(
        [
            .. Lessons(100),
            Category(1, "French", isCollapsed: true),
            Category(2, "Travel"),
            .. Lessons(101, 101),
        ]);

    private static SmartMenu CollapsedCategoryOnSecondPage() =>
        new(
        [
            .. Lessons(150),
            Category(1, "French", isCollapsed: true),
            Category(2, "Travel"),
            .. Lessons(151, 160),
        ]);

    private static SmartMenu CollapsedCategoryFirst() =>
        new(
        [
            Category(1, "French", isCollapsed: true),
            .. Lessons(101),
        ]);

    private static IEnumerable<SmartMenuEntry> Lessons(int count) => Lessons(1, count);

    private static IEnumerable<SmartMenuEntry> Lessons(int first, int last) =>
        Enumerable.Range(first, last - first + 1).Select(number => (SmartMenuEntry)Vocabulary(number, $"lesson {number}", 10, 0.0, 0, null));

    private static SmartMenuEntry.Category Category(int number, string name, bool isCollapsed = false) =>
        new(number, number, name, IsCombined: false, isCollapsed);

    private static SmartMenuEntry.Vocabulary Vocabulary(int number, string name, int words, double rate, int repetitions, string? lastPracticed) =>
        new(
            number,
            number,
            name,
            IsCombined: false,
            new VocabularySummary(
                words,
                rate,
                repetitions,
                lastPracticed is null ? null : DateOnly.ParseExact(lastPracticed, "yyyy-MM-dd", CultureInfo.InvariantCulture)));
}
