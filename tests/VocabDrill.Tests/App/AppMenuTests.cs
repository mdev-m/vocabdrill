using System.Runtime.Versioning;
using VocabDrill.Tests.Support;
using static VocabDrill.Tests.Support.AppScreens;

namespace VocabDrill.Tests;

public sealed class AppMenuTests : IDisposable
{
    private const string SuccessColor = "\u001b[38;2;78;201;78m";

    private const string TextColor = "\u001b[38;2;255;255;255m";

    private const string ErrorColor = "\u001b[38;2;241;76;76m";

    private const string NotesColor = "\u001b[38;2;255;215;0m";

    private const string MutedColor = "\u001b[38;2;154;154;154m";

    private const string TranslationPrompt = MutedColor + "Enter the translation:" + TextColor + " ";

    private const string LightTextColor = "\u001b[38;2;30;30;30m";

    private const string LightSuccessColor = "\u001b[38;2;16;124;16m";

    private const string LightMutedColor = "\u001b[38;2;131;131;131m";

    private const string ClearScreen = "\u001b[2J\u001b[H";

    private const string ReturnToMenu = "Press any key to return to the menu.\n";

    private const string ShufflePrompt = "Shuffle the words? (Y/n) ";

    private const string ShuffleKept = ShufflePrompt + "\n";

    private const string StatisticsSeparator = "================================== STATISTICS ==================================";

    private const string StatisticsHeader = "Date        Day        Practice time";

    private const string StatisticsReturn = "Press Esc or Enter to return to the menu.\n";

    private const string ExampleStatistics =
        "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 1, \"TotalPracticeSeconds\": 900," +
        " \"Days\": {\"2026-12-02\": 30, \"2026-12-04\": 600}}," +
        " {\"FileId\": \"0b1c2d3e\", \"FileCompletions\": 2, \"TotalPracticeSeconds\": 7200," +
        " \"Days\": {\"2026-11-29\": 0, \"2026-12-04\": 1200}}]";

    private const string OldFieldsStatistics =
        "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 1, \"TotalPracticeSeconds\": 3720," +
        " \"LastPracticeDate\": \"2026-07-14\", \"DayPracticeSeconds\": 600, \"WeekPracticeSeconds\": 1200}]";

    private const string ExampleStatisticsScreen =
        StatisticsSeparator + "\n"
        + StatisticsHeader + "\n"
        + "________________________________________________________________________________\n"
        + "2026-12-04  Friday     30 minutes\n"
        + "2026-12-02  Wednesday  0 minutes\n"
        + "Earlier                1 hour, 44 minutes\n"
        + "\n"
        + "Total practice time: 2 hours, 15 minutes\n"
        + StatisticsReturn;

    private const string FirstStatisticsPageTail =
        "2026-11-06  Friday     1 minute\n"
        + "1–30 of 35. Press → for the next page.\n"
        + "\n"
        + "Total practice time: 35 minutes\n"
        + StatisticsReturn;

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private readonly ManualTimeProvider _clock = new();
    private readonly FakeProcessRunner _processes = FakeProcessRunner.Succeeding(Voices);
    private int _startLength;

    public void Dispose() => _folder.Dispose();

    private string MenuOutput => _terminal.Output[_startLength..];

    [Fact]
    public void RunMenu_EscAtFilePrompt_PrintsQuitQuestionOnNewLine()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        var outputAtQuestion = string.Empty;
        _terminal.Press(Keys.Escape).Do(() => outputAtQuestion = MenuOutput).Press(Keys.Char('y'));

        app.RunMenu();

        Assert.EndsWith(FilePrompt + QuitQuestion, outputAtQuestion, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscThenYesAtFilePrompt_EchoesAnswerAndReturnsWithoutReadingFurtherKeys()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Press(Keys.Escape, Keys.Char('y'), Keys.Char('x'));

        app.RunMenu();

        Assert.Equal(1, _terminal.RemainingKeys);
        Assert.EndsWith(FilePrompt + QuitQuestion + "y\n", MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscThenUpperYAtFilePrompt_EchoesAnswerAndReturnsWithoutReadingFurtherKeys()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Press(Keys.Escape, Keys.Char('Y'), Keys.Char('x'));

        app.RunMenu();

        Assert.Equal(1, _terminal.RemainingKeys);
        Assert.EndsWith(FilePrompt + QuitQuestion + "Y\n", MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_OtherKeysAtQuitQuestion_AreIgnoredUntilYes()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Press(Keys.Escape, Keys.Char('x'), Keys.Enter, Keys.Escape, Keys.RightArrow, Keys.Char('y'), Keys.Char('x'));

        app.RunMenu();

        Assert.Equal(1, _terminal.RemainingKeys);
        Assert.EndsWith(FilePrompt + QuitQuestion + "y\n", MenuOutput, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData('n')]
    [InlineData('N')]
    public void RunMenu_EscThenNoAtFilePrompt_ClearsScreenAndShowsMenuThenPrompt(char answer)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Press(Keys.Escape, Keys.Char(answer)).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            FilePrompt + QuitQuestion + answer + "\n"
            + MenuClear
            + Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + "1      animals" + Spaces(48) + "1      0\n"
            + "\n"
            + NoPracticeTimes
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscThenNoOnSecondPage_ShowsFirstPage()
    {
        WriteConfig();
        AddPagedFiles();
        var app = StartApp();
        _terminal.Press(Keys.RightArrow, Keys.Escape, Keys.Char('n')).QuitMenu();

        app.RunMenu();

        var lastScreen = LastMenuScreen();
        Assert.StartsWith(Welcome + "\n", lastScreen, StringComparison.Ordinal);
        Assert.Contains("\n1      file001" + Spaces(48) + "1      0\n", lastScreen, StringComparison.Ordinal);
        Assert.EndsWith(FirstPageLine + "\n\n" + NoPracticeTimes + FilePrompt + QuitAnswered, lastScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_ThemeInvalidAndVoiceUnavailableThenEscNo_RedrawShowsMessagesAgain()
    {
        WriteTheme("Ocean", "{}");
        WriteConfig(theme: "Ocean", voice: "Amélie");
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Press(Keys.Escape, Keys.Char('n')).QuitMenu();

        app.RunMenu();

        Assert.StartsWith(
            "Theme file Ocean.json is invalid. Using Dark.\n"
            + "Voice is unavailable: no voice found for Amélie.\n"
            + Welcome + "\n",
            LastMenuScreen(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_TypedTextThenEsc_PrintsQuitQuestionAfterText()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("foo").Press(Keys.Escape, Keys.Char('n')).QuitMenu();

        app.RunMenu();

        Assert.Contains(FilePrompt + "foo" + QuitQuestion + "n\n" + MenuClear, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_TypedTextThenEscNo_DiscardsTextAndNumberSelectsFile()
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Type("foo").Press(Keys.Escape, Keys.Char('n'))
            .Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Contains(FilePrompt + "1\nEnter repetitions per word (5): ", LastMenuScreen(), StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_FilesWithStatistics_PrintsMenuLinesThenPrompt()
    {
        WriteConfig(completionsForSuccess: 2);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _folder.AddContentFile("French/verbs.txt", "0b1c2d3e", "to be\têtre");
        WriteStatistics(
            "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 2, \"TotalPracticeSeconds\": 3720}," +
            " {\"FileId\": \"0b1c2d3e\", \"FileCompletions\": 1, \"TotalPracticeSeconds\": 300}]");
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.Equal(
            MenuClear
            + Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + SuccessColor + "1      animals" + Spaces(48) + "2      2" + TextColor + "\n"
            + new string('=', 36) + " FRENCH " + new string('=', 36) + "\n"
            + "2      verbs" + Spaces(50) + "1      1\n"
            + "\n"
            + "Today practice time: 0 minutes\n"
            + "Week practice time: 0 minutes\n"
            + "Total practice time: 1 hour, 7 minutes\n"
            + FilePrompt + QuitAnswered,
            MenuOutput);
    }

    [Fact]
    public void RunMenu_StatisticsWithDays_ShowsTodayWeekAndTotalPracticeTimes()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(
            "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 2, \"TotalPracticeSeconds\": 3720," +
            " \"Days\": {\"2026-07-12\": 300, \"2026-07-13\": 600, \"2026-07-14\": 1500}}," +
            " {\"FileId\": \"0b1c2d3e\", \"FileCompletions\": 1, \"TotalPracticeSeconds\": 6000," +
            " \"Days\": {\"2026-07-13\": 5100, \"2026-07-14\": 600}}," +
            " {\"FileId\": \"c1d2e3f4\", \"FileCompletions\": 1, \"TotalPracticeSeconds\": 900," +
            " \"Days\": {\"2026-07-12\": 900}}]");
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            "\n\n"
            + "Today practice time: 35 minutes\n"
            + "Week practice time: 2 hours, 10 minutes\n"
            + "Total practice time: 2 hours, 57 minutes\n"
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_StatisticsWithOnlyOldPracticeFields_ShowsZeroTodayAndWeek()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(OldFieldsStatistics);
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            "\n\n"
            + "Today practice time: 0 minutes\n"
            + "Week practice time: 0 minutes\n"
            + "Total practice time: 1 hour, 2 minutes\n"
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_PracticeFinishedAfterEarlierPracticeToday_AddsSecondsToTodayWeekAndTotal()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(
            "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 0, \"TotalPracticeSeconds\": 3000," +
            " \"Days\": {\"2026-07-13\": 600, \"2026-07-14\": 600}}]");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(50)))
            .Type("ch")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(50)))
            .Type("a")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(25)))
            .Type("t").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            "\n\n"
            + "Today practice time: 12 minutes\n"
            + "Week practice time: 22 minutes\n"
            + "Total practice time: 52 minutes\n"
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1, "2 minutes")]
    [InlineData(5, "2 minutes")]
    [InlineData(6, "0 minutes")]
    public void RunMenu_MenuRedrawnDaysAfterPractice_ShowsTodayZeroAndWeekUntilMonday(int days, string week)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(50)))
            .Type("ch")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(50)))
            .Type("a")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(25)))
            .Type("t").Press(Keys.Enter, Keys.Char('x'))
            .Do(() => _clock.JumpWallClock(TimeSpan.FromDays(days)))
            .Press(Keys.Escape, Keys.Char('n')).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            "\n\n"
            + "Today practice time: 0 minutes\n"
            + "Week practice time: " + week + "\n"
            + "Total practice time: 2 minutes\n"
            + FilePrompt + QuitAnswered,
            LastMenuScreen(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_LocalDateAheadOfUtcDate_ShowsTodayAndWeekForLocalDate()
    {
        SetLocalClock(new DateTimeOffset(2026, 12, 3, 23, 30, 0, TimeSpan.Zero));
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(
            "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 0, \"TotalPracticeSeconds\": 3000," +
            " \"Days\": {\"2026-11-30\": 600, \"2026-12-04\": 2100}}]");
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            "\n\n"
            + "Today practice time: 35 minutes\n"
            + "Week practice time: 45 minutes\n"
            + "Total practice time: 50 minutes\n"
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_PracticeFinishedWhenLocalDateIsAheadOfUtcDate_SavesLocalDate()
    {
        SetLocalClock(new DateTimeOffset(2026, 12, 3, 23, 30, 0, TimeSpan.Zero));
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(7)))
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Equal([("2026-12-04", 7L)], SavedStatistics.ReadDays(_folder.Path, "7f3a9c2e"));
    }

    [Fact]
    public void RunMenu_PracticeStartedSundayAndSavedAfterMidnight_AddsPracticeToMondayInDays()
    {
        SetLocalClock(new DateTimeOffset(2026, 12, 6, 22, 59, 50, TimeSpan.Zero));
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(
            "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 0, \"TotalPracticeSeconds\": 3000," +
            " \"Days\": {\"2026-12-06\": 600}}]");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(15)))
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Equal([("2026-12-06", 600L), ("2026-12-07", 15L)], SavedStatistics.ReadDays(_folder.Path, "7f3a9c2e"));
    }

    [Fact]
    public void RunMenu_FileWithoutId_WritesIdFromRandom()
    {
        WriteConfig();
        AddRawFile("animals.txt", "cat\tchat\n");
        _random.WithId("a1b2c3d4");
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.Equal("# vocabdrill-id: a1b2c3d4\ncat\tchat\n", File.ReadAllText(ContentPath("animals.txt")));
    }

    [Fact]
    public void RunMenu_WindowNarrowerThan80_ShowsNarrowWindowAboveWelcome()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Width = 79;
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.StartsWith(MenuClear + "Please widen the window to at least 80 columns.\n" + Welcome + "\n", MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_Startup_ClearsScreenAndScrollbackOnceBeforeMenu()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.Equal(1, Occurrences(MenuOutput, MenuClear));
        Assert.StartsWith(MenuClear + Welcome + "\n", MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_PageSwitchesThenRefresh_ClearsScreenAndScrollbackBeforeEachMenu()
    {
        WriteConfig();
        AddPagedFiles();
        var app = StartApp();
        _terminal.Press(Keys.RightArrow, Keys.LeftArrow, Keys.F5).QuitMenu();

        app.RunMenu();

        Assert.Equal(4, Occurrences(MenuOutput, MenuClear + Welcome + "\n"));
        Assert.Equal(0, Occurrences(MenuOutput, ClearScreen));
    }

    [Fact]
    public void RunMenu_PracticeScreen_ClearsScreenWithoutScrollback()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        var outputInPractice = string.Empty;
        _terminal.StartPractice("1", "1").Do(() => outputInPractice = MenuOutput)
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var practiceStart = outputInPractice.LastIndexOf(ShuffleKept, StringComparison.Ordinal) + ShuffleKept.Length;
        Assert.StartsWith(ClearScreen + "cat\n", outputInPractice[practiceStart..], StringComparison.Ordinal);
        Assert.Equal(1, Occurrences(outputInPractice, MenuClear));
    }

    [Fact]
    public void RunMenu_StatisticsScreen_ClearsScreenWithoutScrollback()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal.Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Contains(FilePrompt + "-s\n" + ClearScreen + StatisticsSeparator + "\n", outputOnScreen, StringComparison.Ordinal);
        Assert.Equal(1, Occurrences(outputOnScreen, MenuClear));
    }

    [Fact]
    public void RunMenu_Window80Wide_ShowsWelcomeFirst()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Width = 80;
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.StartsWith(MenuClear + Welcome + "\n", MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_ThemeInvalidNarrowWindowAndVoiceUnavailable_ShowsMessagesInStartupOrder()
    {
        WriteTheme("Ocean", "{}");
        WriteConfig(theme: "Ocean", voice: "Amélie");
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Width = 79;
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.StartsWith(
            MenuClear
            + "Theme file Ocean.json is invalid. Using Dark.\n"
            + "Please widen the window to at least 80 columns.\n"
            + "Voice is unavailable: no voice found for Amélie.\n"
            + Welcome + "\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("drinks")]
    [InlineData("0")]
    [InlineData("02")]
    [InlineData("+2")]
    [InlineData("5")]
    public void RunMenu_NoMatchingFile_PrintsFileNotFoundThenPromptAgain(string input)
    {
        WriteConfig();
        AddSelectionExampleFiles();
        var app = StartApp();
        _terminal.Type(input).Press(Keys.Enter).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + input + "\nFile not found.\n" + FilePrompt + QuitAnswered, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_NoMatchingFile_DoesNotRedrawMenu()
    {
        WriteConfig();
        AddSelectionExampleFiles();
        var app = StartApp();
        _terminal.Type("drinks").Press(Keys.Enter).QuitMenu();

        app.RunMenu();

        Assert.Equal(1, Occurrences(MenuOutput, Welcome));
    }

    [Fact]
    public void RunMenu_SeveralFilesWithName_PrintsDuplicateNamesThenPromptAgain()
    {
        WriteConfig();
        AddSelectionExampleFiles();
        var app = StartApp();
        _terminal.Type("irregular").Press(Keys.Enter).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            FilePrompt + "irregular\nSeveral files are named \"irregular\": 3, 4. Enter the file number.\n" + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("12")]
    [InlineData("1")]
    [InlineData("FOOD")]
    public void RunMenu_ReadableFileSelected_PrintsRepetitionsPromptWithConfigDefault(string input)
    {
        WriteConfig(repetitions: 7);
        AddSelectionExampleFiles();
        var app = StartApp();
        _terminal.Type(input).Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Contains(FilePrompt + input + "\nEnter repetitions per word (7): ", MenuOutput, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(UnusableFiles))]
    public void RunMenu_UnusableFileSelected_PrintsReadingMessageThenPromptAgain(byte[] content, string message)
    {
        WriteConfig();
        AddRawFile("animals.txt", content);
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + "1\n" + message + "\n" + FilePrompt + QuitAnswered, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RunMenu_UnreadableFileSelected_PrintsPermissionDeniedThenPromptAgain()
    {
        WriteConfig();
        _folder.CreateFolder("content");
        _folder.CreateUnreadableFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "content/animals.txt");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            FilePrompt + "1\nCannot read the file: permission denied.\n" + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_FileDeletedAfterMenuShown_PrintsFileNotFoundThenPromptAgain()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Do(() => File.Delete(ContentPath("animals.txt")))
            .Type("1").Press(Keys.Enter).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + "1\nFile not found.\n" + FilePrompt + QuitAnswered, MenuOutput, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("abc")]
    [InlineData("100")]
    [InlineData("2.5")]
    [InlineData("+3")]
    [InlineData("03")]
    public void RunMenu_InvalidRepetitions_PrintsInvalidInputThenRepetitionsPromptAgain(string repetitions)
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter).Type(repetitions).Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (5): " + repetitions + "\n"
            + "Invalid input. Enter a number from 1 to 99.\n"
            + "Enter repetitions per word (5): \n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscAtRepetitionsPrompt_PrintsFilePromptOnNewLine()
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + "1\nEnter repetitions per word (5): \n" + FilePrompt + QuitAnswered, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscAtRepetitionsPrompt_DoesNotRedrawMenu()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Equal(1, Occurrences(MenuOutput, Welcome));
    }

    [Fact]
    public void RunMenu_AcceptedRepetitions_PrintsShufflePromptOnNextLine()
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter).Type("2").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Contains("Enter repetitions per word (5): 2\n" + ShufflePrompt, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscAtShufflePrompt_PrintsFilePromptOnNewLine()
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            FilePrompt + "1\nEnter repetitions per word (5): 1\n" + ShufflePrompt + "\n" + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscAtShufflePrompt_DoesNotRedrawMenu()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Equal(1, Occurrences(MenuOutput, Welcome));
    }

    [Fact]
    public void RunMenu_EnterAtShufflePrompt_PracticeShowsRandomPick()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien", "sun\tsoleil");
        _random.WithPicks(2);
        var app = StartApp();
        _terminal.StartPractice("1", "1").Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (5): 1\n" + ShufflePrompt + "\n" + ClearScreen + "sun\n" + TranslationPrompt,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData('y')]
    [InlineData('Y')]
    public void RunMenu_YesAtShufflePrompt_EchoesAnswerAndPracticeShowsRandomPick(char answer)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien", "sun\tsoleil");
        _random.WithPicks(2);
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char(answer))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            ShufflePrompt + answer + "\n" + ClearScreen + "sun\n" + TranslationPrompt,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData('n')]
    [InlineData('N')]
    public void RunMenu_NoAtShufflePrompt_EchoesAnswerAndPracticeFollowsFileOrder(char answer)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien", "sun\tsoleil");
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char(answer))
            .Type("chat").Press(Keys.Enter).Type("chien").Press(Keys.Enter).Type("soleil").Press(Keys.Enter, Keys.Char('x'))
            .QuitMenu();

        app.RunMenu();

        Assert.Contains(
            ShufflePrompt + answer + "\n" + ClearScreen
            + "cat\n" + TranslationPrompt + "chat\n" + SuccessColor + "Great!" + TextColor + "\n\n"
            + "dog\n" + TranslationPrompt + "chien\n" + SuccessColor + "Great!" + TextColor + "\n\n"
            + "sun\n" + TranslationPrompt + "soleil\n" + SuccessColor + "Great!" + TextColor + "\n\n"
            + SuccessColor + "CONGRATULATIONS!!!",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_OtherKeyThenNoAtShufflePrompt_IgnoresKeyAndPracticeFollowsFileOrder()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char('x'), Keys.Char('n'))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(ShufflePrompt + "n\n" + ClearScreen + "cat\n" + TranslationPrompt, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_SecondPracticeAfterNoAtShufflePrompt_AsksAgainAndEnterKeepsRandomOrder()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(1);
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char('n'))
            .Type("chat").Press(Keys.Enter).Type("chien").Press(Keys.Enter, Keys.Char('x'))
            .StartPractice("1", "1").Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (5): 1\n" + ShufflePrompt + "\n" + ClearScreen + "dog\n" + TranslationPrompt,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EmptyRepetitions_PracticeStartsWithClearedScreenAndFirstOriginal()
    {
        WriteConfig(repetitions: 1);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal.StartPractice("1", "").Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (1): \n" + ShuffleKept + ClearScreen + "cat\n" + TranslationPrompt + "chat\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_PracticeWithLightTheme_PrintsGreatInLightSuccessColor()
    {
        WriteConfig(repetitions: 1, theme: "Light");
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal.StartPractice("1", "").Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            LightMutedColor + "Enter the translation:" + LightTextColor + " chat\n" + LightSuccessColor + "Great!" + LightTextColor + "\n\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", 2)]
    [InlineData("2", 5)]
    public void RunMenu_AcceptedRepetitions_PracticeNeedsThatManyCorrectAnswers(string repetitions, int configRepetitions)
    {
        WriteConfig(repetitions: configRepetitions);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0, 0);
        var app = StartApp();
        _terminal
            .StartPractice("1", repetitions)
            .Type("chat").Press(Keys.Enter).Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Equal(2, Occurrences(MenuOutput, "Great!"));
        Assert.Contains("Great!" + TextColor + "\n\n" + SuccessColor + "CONGRATULATIONS!!!", MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_PracticeFinished_ClearsScreenAndShowsMenuWithReloadedStatisticsThenPrompt()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(50)))
            .Type("ch")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(50)))
            .Type("a")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(25)))
            .Type("t").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            ReturnToMenu
            + MenuClear
            + Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + "1      animals" + Spaces(48) + "1      1\n"
            + "\n"
            + "Today practice time: 2 minutes\n"
            + "Week practice time: 2 minutes\n"
            + "Total practice time: 2 minutes\n"
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_PracticeEndedWithEscYes_ClearsScreenAndShowsMenuThenPrompt()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal.StartPractice("1", "1").Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            "End this session? (y/n) y\n"
            + MenuClear
            + Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + "1      animals" + Spaces(48) + "2      0\n"
            + "\n"
            + NoPracticeTimes
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_PracticeFinished_RecordsCompletionAndPracticeSecondsUnderFileId()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(7)))
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 1, 7)], StoredStatistics());
    }

    [Fact]
    public void RunMenu_IdTextInsideNotes_WritesNewIdOnFirstLineAndKeepsNote()
    {
        WriteConfig();
        AddRawFile("animals.txt", "cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----\n");
        _random.WithId("a1b2c3d4");
        var app = StartApp();
        _terminal.QuitMenu();

        app.RunMenu();

        Assert.Equal(
            "# vocabdrill-id: a1b2c3d4\ncat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----\n",
            File.ReadAllText(ContentPath("animals.txt")));
    }

    [Fact]
    public void RunMenu_IdTextInsideNotesAndPracticeFinished_RecordsPracticeUnderNewFirstLineId()
    {
        WriteConfig();
        AddRawFile("animals.txt", "cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----\n");
        _random.WithId("a1b2c3d4").WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(7)))
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("a1b2c3d4", 1, 7)], StoredStatistics());
    }

    [Fact]
    public void RunMenu_EscYesBeforeAllExercisesShown_RecordsPracticeSecondsWithoutCompletion()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(4)))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 0, 4)], StoredStatistics());
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RunMenu_FileWithoutIdInReadOnlyContentFolder_PracticeRunsWithoutStatistics()
    {
        WriteConfig();
        AddRawFile("animals.txt", "cat\tchat\n");
        _folder.MakeFolderReadOnly(ContentPath(string.Empty));
        _random.WithId("a1b2c3d4").WithPicks(0).WithId("a1b2c3d4");
        var app = StartApp();
        _terminal.StartPractice("1", "1").Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Contains("cat\n" + TranslationPrompt + "chat\n" + SuccessColor + "Great!", MenuOutput, StringComparison.Ordinal);
        Assert.False(File.Exists(StatisticsPath));
    }

    [Fact]
    public void RunMenu_VoiceAvailableAndDoublePDuringPractice_SpeaksTranslationWithVoice()
    {
        WriteConfig(voice: "Thomas");
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("pp").Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var call = Assert.Single(_processes.StartCalls);
        Assert.Equal("/usr/bin/say", call.FileName);
        Assert.Equal(["-v", "Thomas", "chat"], call.Arguments);
    }

    [Fact]
    public void RunMenu_SpokenSideOriginalAndDoublePDuringPractice_SpeaksOriginalWithoutParentheses()
    {
        WriteConfig(voice: "Thomas");
        _folder.AddContentFile("verbs.txt", "7f3a9c2e", "# vocabdrill-speak: original", "Vous avez (you have)\tz");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("pp").Type("z").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var call = Assert.Single(_processes.StartCalls);
        Assert.Equal("/usr/bin/say", call.FileName);
        Assert.Equal(["-v", "Thomas", "Vous avez"], call.Arguments);
    }

    [Fact]
    public void RunMenu_SpokenSideOriginalAndDoublePDuringPractice_ShowsOriginalWithParentheses()
    {
        WriteConfig(voice: "Thomas");
        _folder.AddContentFile("verbs.txt", "7f3a9c2e", "# vocabdrill-speak: original", "Vous avez (you have)\tz");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("pp").Type("z").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Contains("Vous avez (you have)\n" + TranslationPrompt, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_NoSpokenSideAndDoublePDuringPractice_SpeaksTranslationWithoutParentheses()
    {
        WriteConfig(voice: "Thomas");
        _folder.AddContentFile("metals.txt", "7f3a9c2e", "the lead (metal)\tle plomb (Pb)");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("pp").Type("le plomb (Pb)").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var call = Assert.Single(_processes.StartCalls);
        Assert.Equal(["-v", "Thomas", "le plomb"], call.Arguments);
    }

    [Fact]
    public void RunMenu_AutoPlayTrueAndVoiceAvailable_SpeaksTranslationWithoutDoubleP()
    {
        WriteConfig(voice: "Thomas", autoPlay: "true");
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var call = Assert.Single(_processes.StartCalls);
        Assert.Equal("/usr/bin/say", call.FileName);
        Assert.Equal(["-v", "Thomas", "chat"], call.Arguments);
    }

    [Fact]
    public void RunMenu_AutoPlayTrueAndPlayAtStartFalse_SpeaksTranslationOnlyAfterAnswer()
    {
        WriteConfig(voice: "Thomas", autoPlay: "true", playAtStart: "false");
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        int? callsBeforeAnswer = null;
        _terminal
            .StartPractice("1", "1")
            .Do(() => callsBeforeAnswer = _processes.StartCalls.Count)
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Equal(0, callsBeforeAnswer);
        var call = Assert.Single(_processes.StartCalls);
        Assert.Equal(["-v", "Thomas", "chat"], call.Arguments);
    }

    [Theory]
    [InlineData("false")]
    [InlineData(null)]
    public void RunMenu_AutoPlayFalseOrMissingAndVoiceAvailable_SpeaksNothingWithoutDoubleP(string? autoPlay)
    {
        WriteConfig(voice: "Thomas", autoPlay: autoPlay);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Empty(_processes.StartCalls);
    }

    [Fact]
    public void RunMenu_RecordingExistsAndDoublePDuringPractice_PlaysRecordingWithAfplay()
    {
        WriteConfig(voice: "Thomas");
        AddCatListWithRecording();
        AddRecording("French/cat/cat.wav");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("pp").Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var call = Assert.Single(_processes.StartCalls);
        AssertPlaysCatRecording(call);
    }

    [Fact]
    public void RunMenu_RecordingExistsAndVoiceUnavailableAndDoubleP_PlaysRecordingWithAfplay()
    {
        WriteConfig(voice: "Amélie");
        AddCatListWithRecording();
        AddRecording("French/cat/cat.wav");
        _random.WithPicks(0);
        var app = StartApp();
        List<ProcessCall> callsAfterDoubleP = [];
        _terminal
            .StartPractice("1", "1")
            .Type("pp").Do(() => callsAfterDoubleP = [.. _processes.StartCalls])
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        var call = Assert.Single(callsAfterDoubleP);
        AssertPlaysCatRecording(call);
    }

    [Fact]
    public void RunMenu_RecordingMissingAndVoiceAvailableAndDoubleP_SpeaksTranslationWithVoice()
    {
        WriteConfig(voice: "Thomas");
        AddCatListWithRecording();
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("pp").Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var call = Assert.Single(_processes.StartCalls);
        Assert.Equal("/usr/bin/say", call.FileName);
        Assert.Equal(["-v", "Thomas", "chat"], call.Arguments);
    }

    [Fact]
    public void RunMenu_RecordingMissingAndVoiceUnavailableAndDoubleP_AnswersPpAsWrong()
    {
        WriteConfig(voice: "Amélie");
        AddCatListWithRecording();
        _random.WithPicks(0, 0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("pp").Press(Keys.Enter).Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            TranslationPrompt + "pp\n" + ErrorColor + "Wrong." + TextColor + " The correct answer is: chat\n\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_AutoPlayTrueAndRecordingExists_PlaysRecordingWhenExercisePrinted()
    {
        WriteConfig(voice: "Thomas", autoPlay: "true");
        AddCatListWithRecording();
        AddRecording("French/cat/cat.wav");
        _random.WithPicks(0);
        var app = StartApp();
        List<ProcessCall> callsBeforeAnswer = [];
        _terminal
            .StartPractice("1", "1")
            .Do(() => callsBeforeAnswer = [.. _processes.StartCalls])
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var call = Assert.Single(callsBeforeAnswer);
        AssertPlaysCatRecording(call);
    }

    [Fact]
    public void RunMenu_RecordingCreatedBeforeEscapeAndNo_PlaysRecordingWithAfplayOnDoubleP()
    {
        WriteConfig(voice: "Thomas");
        AddCatListWithRecording();
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => AddRecording("French/cat/cat.wav"))
            .Press(Keys.Escape, Keys.Char('n'))
            .Type("pp").Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var call = Assert.Single(_processes.StartCalls);
        AssertPlaysCatRecording(call);
    }

    [Fact]
    public void RunMenu_AutoPlayTruePlayAtStartFalseAndRecordingExists_PlaysRecordingAfterAnswerOnly()
    {
        WriteConfig(voice: "Thomas", autoPlay: "true", playAtStart: "false");
        AddCatListWithRecording();
        AddRecording("French/cat/cat.wav");
        _random.WithPicks(0);
        var app = StartApp();
        int? callsBeforeAnswer = null;
        _terminal
            .StartPractice("1", "1")
            .Do(() => callsBeforeAnswer = _processes.StartCalls.Count)
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Equal(0, callsBeforeAnswer);
        var call = Assert.Single(_processes.StartCalls);
        AssertPlaysCatRecording(call);
    }

    [Fact]
    public void RunMenu_DisplayVocabularyOnStartMissing_PrintsVocabularyBeforeFirstExercise()
    {
        WriteConfig(displayVocabularyOnStart: null);
        _folder.AddContentFile("furniture.txt", "7f3a9c2e", "a sofa\tun canapé", "a chair\tune chaise");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal.StartPractice("1", "1").Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (5): 1\n" + ShuffleKept + ClearScreen
            + "================================== VOCABULARY ==================================\n"
            + "a sofa   un canapé\n"
            + "a chair  une chaise\n"
            + "\n"
            + "a sofa\n" + TranslationPrompt,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_NotesOnScreenExampleAutoTipsTrue_PrintsFileNotesInNotesColorAndTipInMutedItalic()
    {
        WriteConfig(displayVocabularyOnStart: "true", autoTips: "true");
        AddRawFile(
            "house.txt",
            "# vocabdrill-id: 7f3a9c2e\n----\nSome theory about the practice\n----\na cat\tun chat\na window\tune fenêtre\n----\nWindow in a house\n----\n");
        _random.WithPicks(0, 0);
        var app = StartApp();
        _terminal.StartPractice("1", "1")
            .Type("un chat").Press(Keys.Enter, Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (5): 1\n" + ShuffleKept + ClearScreen
            + NotesColor + "Some theory about the practice" + TextColor + "\n"
            + "\n"
            + "================================== VOCABULARY ==================================\n"
            + "a cat     un chat\n"
            + "a window  une fenêtre\n"
            + "\n"
            + "a cat\n" + TranslationPrompt + "un chat\n" + SuccessColor + "Great!" + TextColor + "\n\n"
            + "a window\n" + MutedColor + "\u001b[3m  Window in a house\u001b[23m" + TextColor + "\n" + TranslationPrompt,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("false")]
    [InlineData(null)]
    public void RunMenu_AutoTipsFalseOrMissing_PrintsExerciseWithoutTip(string? autoTips)
    {
        WriteConfig(displayVocabularyOnStart: "false", autoTips: autoTips);
        AddRawFile(
            "house.txt",
            "# vocabdrill-id: 7f3a9c2e\na window\tune fenêtre\n----\nWindow in a house\n----\n");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal.StartPractice("1", "1").Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (5): 1\n" + ShuffleKept + ClearScreen + "a window\n" + TranslationPrompt + "\nEnd this session? (y/n) y\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_NotesOnScreenExampleAutoTipsFalseWithTt_PrintsTipInMutedItalicInPlaceOfPrompt()
    {
        WriteConfig(displayVocabularyOnStart: "true", autoTips: "false");
        AddRawFile(
            "house.txt",
            "# vocabdrill-id: 7f3a9c2e\n----\nSome theory about the practice\n----\na cat\tun chat\na window\tune fenêtre\n----\nWindow in a house\n----\n");
        _random.WithPicks(0, 0, 0);
        var app = StartApp();
        _terminal.StartPractice("1", "1")
            .Type("un chat").Press(Keys.Enter)
            .Type("tt").Type("une fenetre").Press(Keys.Enter, Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "a cat\n" + TranslationPrompt + "un chat\n" + SuccessColor + "Great!" + TextColor + "\n\n"
            + "a window\n" + TranslationPrompt + "t\b \b\r\u001b[2K"
            + MutedColor + "\u001b[3m  Window in a house\u001b[23m" + TextColor + "\n" + TranslationPrompt + "une fenetre\n"
            + ErrorColor + "Wrong." + TextColor + " The correct answer is: une fenêtre\n\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_NotesOnScreenExampleAutoTipsFalseWithoutTt_InsertsTipInMutedItalicAbovePromptAfterAnswer()
    {
        WriteConfig(displayVocabularyOnStart: "true", autoTips: "false");
        AddRawFile(
            "house.txt",
            "# vocabdrill-id: 7f3a9c2e\n----\nSome theory about the practice\n----\na cat\tun chat\na window\tune fenêtre\n----\nWindow in a house\n----\n");
        _random.WithPicks(0, 0, 0);
        var app = StartApp();
        _terminal.StartPractice("1", "1")
            .Type("un chat").Press(Keys.Enter)
            .Type("une fenetre").Press(Keys.Enter, Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "a cat\n" + TranslationPrompt + "un chat\n" + SuccessColor + "Great!" + TextColor + "\n\n"
            + "a window\n" + TranslationPrompt + "une fenetre\n"
            + TerminalText.MoveUpAndClear(1)
            + MutedColor + "\u001b[3m  Window in a house\u001b[23m" + TextColor + "\n" + TranslationPrompt + "une fenetre\n"
            + ErrorColor + "Wrong." + TextColor + " The correct answer is: une fenêtre\n\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_DisplayVocabularyOnStartFalse_PrintsFirstExerciseRightAfterClear()
    {
        WriteConfig(displayVocabularyOnStart: "false");
        _folder.AddContentFile("furniture.txt", "7f3a9c2e", "a sofa\tun canapé", "a chair\tune chaise");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal.StartPractice("1", "1").Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (5): 1\n" + ShuffleKept + ClearScreen + "a sofa\n" + TranslationPrompt,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_VoiceUnavailableAndDoublePDuringPractice_AnswersPpAsWrong()
    {
        WriteConfig(voice: "Amélie");
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0, 0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Type("pp").Press(Keys.Enter).Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            TranslationPrompt + "pp\n" + ErrorColor + "Wrong." + TextColor + " The correct answer is: chat\n\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_RightArrowOnFirstPage_ClearsScreenAndShowsSecondPageThenPrompt()
    {
        WriteConfig();
        AddPagedFiles();
        var app = StartApp();
        _terminal.Press(Keys.RightArrow).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            FilePrompt
            + MenuClear
            + Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + "101    file101" + Spaces(48) + "1      0\n"
            + LastPageLine + "\n"
            + "\n"
            + NoPracticeTimes
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_LeftArrowOnSecondPage_ClearsScreenAndShowsFirstPageThenPrompt()
    {
        WriteConfig();
        AddPagedFiles();
        var app = StartApp();
        _terminal.Press(Keys.RightArrow, Keys.LeftArrow).QuitMenu();

        app.RunMenu();

        var lastScreen = LastMenuScreen();
        Assert.StartsWith(Welcome + "\n", lastScreen, StringComparison.Ordinal);
        Assert.Contains("\n1      file001" + Spaces(48) + "1      0\n", lastScreen, StringComparison.Ordinal);
        Assert.EndsWith(FirstPageLine + "\n\n" + NoPracticeTimes + FilePrompt + QuitAnswered, lastScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_LeftArrowOnFirstPage_IsIgnoredAndInputContinues()
    {
        WriteConfig();
        AddPagedFiles();
        var app = StartApp();
        _terminal.Press(Keys.LeftArrow).Type("drinks").Press(Keys.Enter).QuitMenu();

        app.RunMenu();

        Assert.Equal(1, Occurrences(MenuOutput, Welcome));
        Assert.EndsWith(
            FirstPageLine + "\n\n" + NoPracticeTimes + FilePrompt + "drinks\nFile not found.\n" + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_RightArrowOnLastPage_IsIgnoredAndInputContinues()
    {
        WriteConfig();
        AddPagedFiles();
        var app = StartApp();
        _terminal.Press(Keys.RightArrow, Keys.RightArrow).Type("drinks").Press(Keys.Enter).QuitMenu();

        app.RunMenu();

        Assert.Equal(2, Occurrences(MenuOutput, Welcome));
        Assert.EndsWith(
            LastPageLine + "\n\n" + NoPracticeTimes + FilePrompt + "drinks\nFile not found.\n" + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_PracticeStartedFromSecondPage_ReturnsToFirstPage()
    {
        WriteConfig();
        AddPagedFiles();
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .Press(Keys.RightArrow).StartPractice("101", "1")
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        var lastScreen = LastMenuScreen();
        Assert.StartsWith(Welcome + "\n", lastScreen, StringComparison.Ordinal);
        Assert.EndsWith(FirstPageLine + "\n\n" + NoPracticeTimes + FilePrompt + QuitAnswered, lastScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_WindowWidenedTo80BeforePageSwitch_RedrawHasNoNarrowWindow()
    {
        WriteConfig();
        AddPagedFiles();
        _terminal.Width = 79;
        var app = StartApp();
        _terminal.Do(() => _terminal.Width = 80).Press(Keys.RightArrow).QuitMenu();

        app.RunMenu();

        Assert.StartsWith(MenuClear + "Please widen the window to at least 80 columns.\n" + Welcome + "\n", MenuOutput, StringComparison.Ordinal);
        Assert.StartsWith(Welcome + "\n", LastMenuScreen(), StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_WindowNarrowedTo79BeforePageSwitch_RedrawShowsNarrowWindow()
    {
        WriteConfig();
        AddPagedFiles();
        _terminal.Width = 80;
        var app = StartApp();
        _terminal.Do(() => _terminal.Width = 79).Press(Keys.RightArrow).QuitMenu();

        app.RunMenu();

        Assert.StartsWith(MenuClear + Welcome + "\n", MenuOutput, StringComparison.Ordinal);
        Assert.StartsWith("Please widen the window to at least 80 columns.\n" + Welcome + "\n", LastMenuScreen(), StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_ThemeInvalidAndVoiceUnavailableThenPageSwitch_RedrawShowsMessagesAgain()
    {
        WriteTheme("Ocean", "{}");
        WriteConfig(theme: "Ocean", voice: "Amélie");
        AddPagedFiles();
        var app = StartApp();
        _terminal.Press(Keys.RightArrow).QuitMenu();

        app.RunMenu();

        Assert.StartsWith(
            "Theme file Ocean.json is invalid. Using Dark.\n"
            + "Voice is unavailable: no voice found for Amélie.\n"
            + Welcome + "\n",
            LastMenuScreen(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_ThemeInvalidAndVoiceUnavailableThenPracticeFinished_RedrawShowsMessagesAgain()
    {
        WriteTheme("Ocean", "{}");
        WriteConfig(theme: "Ocean", voice: "Amélie");
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal.StartPractice("1", "1").Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.StartsWith(
            "Theme file Ocean.json is invalid. Using Dark.\n"
            + "Voice is unavailable: no voice found for Amélie.\n"
            + Welcome + "\n",
            LastMenuScreen(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_FileIdChangedBeforeRepetitionsEntered_RecordsPracticeUnderNewId()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter).Type("1")
            .Do(() => _folder.AddContentFile("animals.txt", "0b1c2d3e", "cat\tchat"))
            .Press(Keys.Enter).KeepShuffle().Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("0b1c2d3e", 1, 0)], StoredStatistics());
    }

    [Fact]
    public void RunMenu_FileAddedDuringPractice_RedrawnMenuListsIt()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _folder.AddContentFile("birds.txt", "0b1c2d3e", "owl\thibou"))
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Contains("\n2      birds" + Spaces(50) + "1      0\n", LastMenuScreen(), StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_InvalidRepetitionsThenEsc_PrintsFilePromptOnNewLine()
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter).Type("abc").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            "Enter repetitions per word (5): abc\n"
            + "Invalid input. Enter a number from 1 to 99.\n"
            + "Enter repetitions per word (5): \n"
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EmptyContentAndNumberEntered_PrintsFileNotFoundThenPromptAgain()
    {
        WriteConfig();
        _folder.CreateFolder("content");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + "1\nFile not found.\n" + FilePrompt + QuitAnswered, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void Interrupt_DuringPractice_RecordsOnceEvenAfterEscYes()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0, 0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "2")
            .Type("chat").Press(Keys.Enter)
            .Do(() => app.Interrupt())
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 1, 0)], StoredStatistics());
    }

    [Fact]
    public void Interrupt_DuringPractice_RecordsPracticeSecondsAtInterrupt()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() => app.Interrupt())
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(9)))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 0, 6)], StoredStatistics());
    }

    [Fact]
    public void Interrupt_InMenu_RecordsNothing()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Do(() => app.Interrupt()).QuitMenu();

        app.RunMenu();

        Assert.False(File.Exists(StatisticsPath));
    }

    [Fact]
    public void RunMenu_ArrowsAtEmptyRepetitionsPrompt_AreIgnoredAndPracticeStarts()
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter)
            .Press(Keys.LeftArrow, Keys.RightArrow)
            .Type("1").Press(Keys.Enter).KeepShuffle()
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (5): 1\n" + ShuffleKept + ClearScreen + "cat\n" + TranslationPrompt + "chat\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_IdRemovedAfterMenuScanAndPracticeFinished_WritesNoStatistics()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0).WithId("a1b2c3d4");
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter).Type("1")
            .Do(() => AddRawFile("animals.txt", "cat\tchat\n"))
            .Press(Keys.Enter).KeepShuffle().Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Empty(DataFolderEntries());
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void RunMenu_FileAddedThenRefreshKeyAtFilePrompt_ClearsScreenAndShowsMenuWithFileThenPrompt(ConsoleKeyInfo refreshKey)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Do(() => _folder.AddContentFile("birds.txt", "0b1c2d3e", "owl\thibou"))
            .Press(refreshKey).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            FilePrompt
            + MenuClear
            + Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + "1      animals" + Spaces(48) + "1      0\n"
            + "2      birds" + Spaces(50) + "1      0\n"
            + "\n"
            + NoPracticeTimes
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void RunMenu_FileAddedThenRefreshKeyThenNewFileNumber_OpensNewFile(ConsoleKeyInfo refreshKey)
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Do(() => _folder.AddContentFile("birds.txt", "0b1c2d3e", "owl\thibou"))
            .Press(refreshKey)
            .Type("2").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Contains(FilePrompt + "2\nEnter repetitions per word (5): ", LastMenuScreen(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void RunMenu_FileNotFoundThenRefreshKey_ClearsScreenAndShowsMenuThenPrompt(ConsoleKeyInfo refreshKey)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("drinks").Press(Keys.Enter, refreshKey).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            FilePrompt + "drinks\nFile not found.\n"
            + FilePrompt
            + MenuClear
            + Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + "1      animals" + Spaces(48) + "1      0\n"
            + "\n"
            + NoPracticeTimes
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_StatisticsChangedThenF5AtFilePrompt_ShowsReloadedStatistics()
    {
        WriteConfig(completionsForSuccess: 3);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Do(() => WriteStatistics("[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 1, \"TotalPracticeSeconds\": 300}]"))
            .Press(Keys.F5).QuitMenu();

        app.RunMenu();

        Assert.Equal(
            Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + "1      animals" + Spaces(48) + "1      1\n"
            + "\n"
            + "Today practice time: 0 minutes\n"
            + "Week practice time: 0 minutes\n"
            + "Total practice time: 5 minutes\n"
            + FilePrompt + QuitAnswered,
            LastMenuScreen());
    }

    [Fact]
    public void RunMenu_TypedTextThenF5_ClearsScreenAfterTextWithoutEcho()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("foo").Press(Keys.F5).QuitMenu();

        app.RunMenu();

        Assert.Contains(FilePrompt + "foo" + MenuClear + Welcome + "\n", MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_TypedTextThenCtrlR_DiscardsTextAndNumberSelectsFile()
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Type("foo").Press(Keys.CtrlR)
            .Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Contains(FilePrompt + "1\nEnter repetitions per word (5): ", LastMenuScreen(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void RunMenu_RefreshKeyOnSecondPage_ShowsFirstPage(ConsoleKeyInfo refreshKey)
    {
        WriteConfig();
        AddPagedFiles();
        var app = StartApp();
        _terminal.Press(Keys.RightArrow, refreshKey).QuitMenu();

        app.RunMenu();

        var lastScreen = LastMenuScreen();
        Assert.StartsWith(Welcome + "\n", lastScreen, StringComparison.Ordinal);
        Assert.Contains("\n1      file001" + Spaces(48) + "1      0\n", lastScreen, StringComparison.Ordinal);
        Assert.EndsWith(FirstPageLine + "\n\n" + NoPracticeTimes + FilePrompt + QuitAnswered, lastScreen, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void RunMenu_RefreshKeyAtRepetitionsPrompt_IsIgnoredAndPracticeStarts(ConsoleKeyInfo refreshKey)
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter)
            .Press(refreshKey)
            .Type("1").Press(Keys.Enter).KeepShuffle()
            .Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        app.RunMenu();

        Assert.Contains(
            "Enter repetitions per word (5): 1\n" + ShuffleKept + ClearScreen + "cat\n" + TranslationPrompt + "chat\n",
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_StatisticsCommand_ClearsScreenAndShowsStatisticsScreen()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ExampleStatistics);
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal.Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + "-s\n" + ClearScreen + ExampleStatisticsScreen, outputOnScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_StatisticsCommandInNarrowWindow_ShowsStatisticsScreenWithoutMenuMessages()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ExampleStatistics);
        _terminal.Width = 79;
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal.Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + "-s\n" + ClearScreen + ExampleStatisticsScreen, outputOnScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_LongStatisticsCommandWithCapitalAndSpaces_ShowsStatisticsScreen()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ExampleStatistics);
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal.Type(" -Statistics ").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + " -Statistics \n" + ClearScreen + ExampleStatisticsScreen, outputOnScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_StatisticsCommandWithoutStatistics_ShowsNoPracticeYet()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal.Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            ClearScreen
            + StatisticsSeparator + "\n"
            + StatisticsHeader + "\n"
            + new string('_', 80) + "\n"
            + "No practice yet.\n"
            + "\n"
            + "Total practice time: 0 minutes\n"
            + StatisticsReturn,
            outputOnScreen,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_StatisticsWrittenAfterMenuShown_StatisticsScreenShowsThem()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal
            .Do(() => WriteStatistics(ExampleStatistics))
            .Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(ClearScreen + ExampleStatisticsScreen, outputOnScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_StatisticsCorruptedAfterMenuShownThenStatisticsCommand_RenamesFileToBackup()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        var entriesOnScreen = new List<string>();
        _terminal
            .Do(() => WriteStatistics("[{\"FileId\": \"7f3a9c2e\""))
            .Type("-s").Press(Keys.Enter).Do(() => entriesOnScreen = [.. DataFolderEntries()]).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Equal([Path.Combine(_folder.Path, ".vocabdrill", "statistics.corrupted-2026-07-14-090000.json")], entriesOnScreen);
    }

    [Fact]
    public void RunMenu_StatisticsCorruptedAfterMenuShownThenStatisticsCommand_ShowsNoPracticeYet()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal
            .Do(() => WriteStatistics("[{\"FileId\": \"7f3a9c2e\""))
            .Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            new string('_', 80) + "\n"
            + "No practice yet.\n"
            + "\n"
            + "Total practice time: 0 minutes\n"
            + StatisticsReturn,
            outputOnScreen,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_StatisticsCommandWithMoreThan30Days_ShowsNewest30DaysAndFirstPageLine()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ThirtyFiveDaysStatistics());
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal.Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        var screen = outputOnScreen[(outputOnScreen.LastIndexOf(ClearScreen, StringComparison.Ordinal) + ClearScreen.Length)..];
        Assert.StartsWith(
            StatisticsSeparator + "\n" + StatisticsHeader + "\n" + new string('_', 80) + "\n" + "2026-12-05  Saturday   1 minute\n",
            screen,
            StringComparison.Ordinal);
        Assert.EndsWith(FirstStatisticsPageTail, screen, StringComparison.Ordinal);
        Assert.Equal(30, Occurrences(screen, "  1 minute\n"));
    }

    [Fact]
    public void RunMenu_RightArrowOnStatisticsScreen_ClearsScreenAndShowsSecondPage()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ThirtyFiveDaysStatistics());
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal
            .Type("-s").Press(Keys.Enter, Keys.RightArrow)
            .Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            StatisticsReturn
            + ClearScreen
            + StatisticsSeparator + "\n"
            + StatisticsHeader + "\n"
            + new string('_', 80) + "\n"
            + "2026-11-05  Thursday   1 minute\n"
            + "2026-11-04  Wednesday  1 minute\n"
            + "2026-11-03  Tuesday    1 minute\n"
            + "2026-11-02  Monday     1 minute\n"
            + "2026-11-01  Sunday     1 minute\n"
            + "31–35 of 35. Press ← for the previous page.\n"
            + "\n"
            + "Total practice time: 35 minutes\n"
            + StatisticsReturn,
            outputOnScreen,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_RightThenLeftArrowOnStatisticsScreen_ClearsScreenAndShowsFirstPageAgain()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ThirtyFiveDaysStatistics());
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal
            .Type("-s").Press(Keys.Enter, Keys.RightArrow, Keys.LeftArrow)
            .Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        var screen = outputOnScreen[(outputOnScreen.LastIndexOf(ClearScreen, StringComparison.Ordinal) + ClearScreen.Length)..];
        Assert.Equal(3, Occurrences(outputOnScreen, ClearScreen + StatisticsSeparator));
        Assert.StartsWith(StatisticsSeparator + "\n" + StatisticsHeader + "\n" + new string('_', 80) + "\n" + "2026-12-05  Saturday   1 minute\n", screen, StringComparison.Ordinal);
        Assert.EndsWith(FirstStatisticsPageTail, screen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_LeftArrowOnFirstStatisticsPage_IsIgnored()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ThirtyFiveDaysStatistics());
        var app = StartApp();
        var outputBefore = string.Empty;
        var outputAfter = string.Empty;
        _terminal
            .Type("-s").Press(Keys.Enter).Do(() => outputBefore = MenuOutput)
            .Press(Keys.LeftArrow).Do(() => outputAfter = MenuOutput)
            .Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FirstStatisticsPageTail, outputBefore, StringComparison.Ordinal);
        Assert.Equal(outputBefore, outputAfter);
    }

    [Fact]
    public void RunMenu_RightArrowOnLastStatisticsPage_IsIgnored()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ThirtyFiveDaysStatistics());
        var app = StartApp();
        var outputBefore = string.Empty;
        var outputAfter = string.Empty;
        _terminal
            .Type("-s").Press(Keys.Enter, Keys.RightArrow).Do(() => outputBefore = MenuOutput)
            .Press(Keys.RightArrow).Do(() => outputAfter = MenuOutput)
            .Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith("31–35 of 35. Press ← for the previous page.\n\nTotal practice time: 35 minutes\n" + StatisticsReturn, outputBefore, StringComparison.Ordinal);
        Assert.Equal(outputBefore, outputAfter);
    }

    [Fact]
    public void RunMenu_StatisticsCommandWithOnlyOldPracticeFields_ShowsOnlyEarlierRow()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(OldFieldsStatistics);
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal.Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            ClearScreen
            + StatisticsSeparator + "\n"
            + StatisticsHeader + "\n"
            + new string('_', 80) + "\n"
            + "Earlier                1 hour, 2 minutes\n"
            + "\n"
            + "Total practice time: 1 hour, 2 minutes\n"
            + StatisticsReturn,
            outputOnScreen,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_RightArrowOnStatisticsScreenWithThirtyDaysAndEarlier_ShowsSecondPageWithOnlyEarlier()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ThirtyDaysWithEarlierStatistics());
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal
            .Type("-s").Press(Keys.Enter, Keys.RightArrow)
            .Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            "1–30 of 31. Press → for the next page.\n"
            + "\n"
            + "Total practice time: 1 hour, 0 minutes\n"
            + StatisticsReturn
            + ClearScreen
            + StatisticsSeparator + "\n"
            + StatisticsHeader + "\n"
            + new string('_', 80) + "\n"
            + "Earlier                30 minutes\n"
            + "31–31 of 31. Press ← for the previous page.\n"
            + "\n"
            + "Total practice time: 1 hour, 0 minutes\n"
            + StatisticsReturn,
            outputOnScreen,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData('\0', ConsoleKey.LeftArrow)]
    [InlineData('\0', ConsoleKey.RightArrow)]
    public void RunMenu_ArrowOnStatisticsScreenWithOnePage_IsIgnored(char keyChar, ConsoleKey key)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ExampleStatistics);
        var app = StartApp();
        var outputBefore = string.Empty;
        var outputAfter = string.Empty;
        _terminal
            .Type("-s").Press(Keys.Enter).Do(() => outputBefore = MenuOutput)
            .Press(Keys.Special(keyChar, key)).Do(() => outputAfter = MenuOutput)
            .Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(ExampleStatisticsScreen, outputBefore, StringComparison.Ordinal);
        Assert.Equal(outputBefore, outputAfter);
    }

    [Theory]
    [InlineData('a', ConsoleKey.A)]
    [InlineData('y', ConsoleKey.Y)]
    [InlineData('n', ConsoleKey.N)]
    [InlineData('é', default(ConsoleKey))]
    [InlineData('\b', ConsoleKey.Backspace)]
    [InlineData('\t', ConsoleKey.Tab)]
    [InlineData(' ', ConsoleKey.Spacebar)]
    [InlineData('\0', ConsoleKey.UpArrow)]
    public void RunMenu_OtherKeyOnStatisticsScreen_IsIgnoredAndEchoesNothing(char keyChar, ConsoleKey key)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ExampleStatistics);
        var app = StartApp();
        var outputBefore = string.Empty;
        var outputAfter = string.Empty;
        _terminal
            .Type("-s").Press(Keys.Enter).Do(() => outputBefore = MenuOutput)
            .Press(Keys.Special(keyChar, key)).Do(() => outputAfter = MenuOutput)
            .Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(ExampleStatisticsScreen, outputBefore, StringComparison.Ordinal);
        Assert.Equal(outputBefore, outputAfter);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void RunMenu_RefreshKeyOnStatisticsScreen_IsIgnoredAndEchoesNothing(ConsoleKeyInfo refreshKey)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ExampleStatistics);
        var app = StartApp();
        var outputBefore = string.Empty;
        var outputAfter = string.Empty;
        _terminal
            .Type("-s").Press(Keys.Enter).Do(() => outputBefore = MenuOutput)
            .Press(refreshKey).Do(() => outputAfter = MenuOutput)
            .Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(ExampleStatisticsScreen, outputBefore, StringComparison.Ordinal);
        Assert.Equal(outputBefore, outputAfter);
    }

    [Theory]
    [InlineData('\u001b', ConsoleKey.Escape)]
    [InlineData('\r', ConsoleKey.Enter)]
    public void RunMenu_EscOrEnterOnStatisticsScreen_ClearsScreenAndShowsMenuThenPrompt(char keyChar, ConsoleKey key)
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("-s").Press(Keys.Enter, Keys.Special(keyChar, key)).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(
            StatisticsReturn
            + MenuClear
            + Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + "1      animals" + Spaces(48) + "1      0\n"
            + "\n"
            + NoPracticeTimes
            + FilePrompt + QuitAnswered,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscOnStatisticsScreenOpenedFromSecondMenuPage_ShowsFirstMenuPage()
    {
        WriteConfig();
        AddPagedFiles();
        var app = StartApp();
        _terminal.Press(Keys.RightArrow).Type("-s").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        var lastScreen = LastMenuScreen();
        Assert.StartsWith(Welcome + "\n", lastScreen, StringComparison.Ordinal);
        Assert.Contains("\n1      file001" + Spaces(48) + "1      0\n", lastScreen, StringComparison.Ordinal);
        Assert.EndsWith(FirstPageLine + "\n\n" + NoPracticeTimes + FilePrompt + QuitAnswered, lastScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_FileAddedOnStatisticsScreenThenEsc_MenuShowsNewFile()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Type("-s").Press(Keys.Enter)
            .Do(() => _folder.AddContentFile("colors.txt", "0b1c2d3e", "red\trouge", "blue\tbleu"))
            .Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Contains("\n2      colors" + Spaces(49) + "2      0\n", LastMenuScreen(), StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_StatisticsWrittenOnStatisticsScreenThenEsc_MenuShowsThem()
    {
        WriteConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Type("-s").Press(Keys.Enter)
            .Do(() => WriteStatistics(ExampleStatistics))
            .Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        var lastScreen = LastMenuScreen();
        Assert.Contains("\n1      animals" + Spaces(48) + "1      1\n", lastScreen, StringComparison.Ordinal);
        Assert.Contains("\nTotal practice time: 2 hours, 15 minutes\n" + FilePrompt, lastScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscOnStatisticsScreenThenFileNumber_OpensFile()
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Type("-s").Press(Keys.Enter, Keys.Escape)
            .Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.Contains(FilePrompt + "1\nEnter repetitions per word (5): ", LastMenuScreen(), StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_FileNamedLikeStatisticsCommandTypedByName_ShowsStatisticsScreen()
    {
        WriteConfig();
        _folder.AddContentFile("-s.txt", "7f3a9c2e", "cat\tchat");
        WriteStatistics(ExampleStatistics);
        var app = StartApp();
        var outputOnScreen = string.Empty;
        _terminal.Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = MenuOutput).Press(Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + "-s\n" + ClearScreen + ExampleStatisticsScreen, outputOnScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_FileNamedLikeStatisticsCommandSelectedByNumber_OpensFile()
    {
        WriteConfig(repetitions: 5);
        _folder.AddContentFile("-s.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + "1\nEnter repetitions per word (5): \n" + FilePrompt + QuitAnswered, MenuOutput, StringComparison.Ordinal);
    }

    public static TheoryData<byte[], string> UnusableFiles() =>
        new()
        {
            { "# vocabdrill-id: 7f3a9c2e\n# only a comment\n"u8.ToArray(), "The file is empty." },
            {
                "# vocabdrill-id: 7f3a9c2e\ncat\tchat\ndog chien\n"u8.ToArray(),
                "Invalid file structure on line 3. Each line must be: original<Tab>translation."
            },
            { [0x63, 0x61, 0x74, 0x09, 0xFF, 0x0A], "The file must be UTF-8 encoded." },
            {
                "# vocabdrill-id: 7f3a9c2e\na cat\tun chat\n----\nWindow in a house\n"u8.ToArray(),
                "Notes are not closed: \"----\" on line 3 has no closing \"----\"."
            },
        };

    private App StartApp()
    {
        var app = new App(
            _folder.Path,
            _terminal,
            new SayEngine(_processes),
            new AfplayPlayer(_processes),
            _clock,
            _random,
            true);
        Assert.True(app.Start());
        _startLength = _terminal.Output.Length;
        return app;
    }

    private void WriteConfig(int repetitions = 5, int completionsForSuccess = 3, string theme = "Dark", string voice = "Thomas", string? autoPlay = null, string? playAtStart = null, string? displayVocabularyOnStart = "false", string? autoTips = null) =>
        _folder.WriteAppConfig(
            repetitions: repetitions,
            completionsForSuccess: completionsForSuccess,
            theme: theme,
            voice: voice,
            autoPlay: autoPlay,
            playAtStart: playAtStart,
            displayVocabularyOnStart: displayVocabularyOnStart,
            autoTips: autoTips);

    private void WriteTheme(string name, string content)
    {
        _folder.CreateFolder("configuration/themes");
        _folder.CreateFile(content, $"configuration/themes/{name}.json");
    }

    private void WriteStatistics(string json)
    {
        _folder.CreateFolder(".vocabdrill");
        _folder.CreateFile(json, ".vocabdrill/statistics.json");
    }

    private string StatisticsPath => SavedStatistics.PathIn(_folder.Path);

    private IEnumerable<string> DataFolderEntries()
    {
        var dataFolder = Path.Combine(_folder.Path, ".vocabdrill");
        return Directory.Exists(dataFolder) ? Directory.EnumerateFileSystemEntries(dataFolder) : [];
    }

    private IReadOnlyList<StatisticsRecord> StoredStatistics() => SavedStatistics.Read(_folder.Path);

    private void SetLocalClock(DateTimeOffset utcNow)
    {
        _clock.Zone = TimeZoneInfo.CreateCustomTimeZone("UTC+01", TimeSpan.FromHours(1), "UTC+01", "UTC+01");
        _clock.SetWallClock(utcNow);
    }

    private string LastMenuScreen()
    {
        var output = MenuOutput;
        var start = output.LastIndexOf(MenuClear, StringComparison.Ordinal);
        Assert.True(start >= 0, "The screen was never cleared before the menu.");
        return output[(start + MenuClear.Length)..];
    }

    private static string ThirtyFiveDaysStatistics() => ConsecutiveDaysStatistics(35, 2100);

    private static string ThirtyDaysWithEarlierStatistics() => ConsecutiveDaysStatistics(30, 3600);

    private static string ConsecutiveDaysStatistics(int dayCount, long totalSeconds)
    {
        var days = Enumerable.Range(0, dayCount)
            .Select(offset => $"\"{new DateOnly(2026, 11, 1).AddDays(offset).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)}\": 60");
        return "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 0, \"TotalPracticeSeconds\": " + totalSeconds + ", \"Days\": {" + string.Join(", ", days) + "}}]";
    }

    private void AddPagedFiles()
    {
        for (var number = 1; number <= 101; number++)
        {
            _folder.AddContentFile($"file{number:D3}.txt", $"{number:x8}", "cat\tchat");
        }
    }

    private void AddSelectionExampleFiles()
    {
        _folder.AddContentFile("12.txt", "10000001", "twelve\tdouze");
        _folder.AddContentFile("food.txt", "10000002", "bread\tpain");
        _folder.AddContentFile("French/irregular.txt", "10000003", "to be\têtre");
        _folder.AddContentFile("Spanish/irregular.txt", "10000004", "to have\tavoir");
    }

    private void AddCatListWithRecording() =>
        _folder.AddContentFile("French/cat/cat.txt", "7f3a9c2e", "# vocabdrill-audio: cat.wav", "cat\tchat");

    private void AssertPlaysCatRecording(ProcessCall call)
    {
        Assert.Equal("/usr/bin/afplay", call.FileName);
        Assert.Equal([ContentPath("French/cat/cat.wav")], call.Arguments);
    }

    private void AddRecording(string relativePath) => AddRawFile(relativePath, [0x52, 0x49, 0x46, 0x46]);

    private void AddRawFile(string relativePath, string content) =>
        AddRawFile(relativePath, System.Text.Encoding.UTF8.GetBytes(content));

    private void AddRawFile(string relativePath, byte[] content)
    {
        var path = ContentPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
    }

    private string ContentPath(string relativePath) => Path.Combine(_folder.Path, "content", relativePath);
}
