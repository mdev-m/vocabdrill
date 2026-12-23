using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class AppModeTests : IDisposable
{
    private const string Welcome = "WELCOME TO VOCABDRILL!";

    private const string MenuClear = "\u001b[2J\u001b[3J\u001b[H";

    private const string ExitSequence = "\u001b[0m\u001b[2J\u001b[H";

    private const string QuitQuestion = "\nQuit vocabdrill? (y/n) ";

    private const string QuitAnswered = QuitQuestion + "y\n";

    private const string ModePrompt = "Enter a mode number: ";

    private const string ModeScreenText = Welcome + "\n\n1. Simple\n2. Smart\n\n" + ModePrompt;

    private const string InvalidMode = "Invalid input. Enter 1 or 2.\n";

    private const string FilePrompt = "Enter a file name or number: ";

    private const string SmartPrompt = "Enter a vocabulary name or number: ";

    private const string SmartHeader = "No.    Vocabulary                                 Words  Success  Last practiced";

    private const string NarrowWindow = "Please widen the window to at least 80 columns.";

    private const string DatabaseNewer =
        "The database was created by a newer version of vocabdrill. Press Enter to exit.";

    private const string FirstPageLine = "1–100 of 101. Press → for the next page.";

    private const string LastPageLine = "101–101 of 101. Press ← for the previous page.";

    private const string NoPracticeTimes =
        "Today practice time: 0 minutes\n"
        + "Week practice time: 0 minutes\n"
        + "Total practice time: 0 minutes\n";

    private const string Voices =
        "Albert              en_US    # Hello! My name is Albert.\n" +
        "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n";

    private static readonly string FileHeader = "No.    File name" + Spaces(46) + "Words  Completions";

    private static readonly string Underline = new('_', 80);

    private static readonly string AnimalsRow = "1      animals" + Spaces(36) + "2      0%";

    private static readonly string SmartAnimalsMenu =
        MenuClear + Welcome + "\n\n"
        + SmartHeader + "\n"
        + Underline + "\n"
        + AnimalsRow + "\n"
        + "\n"
        + NoPracticeTimes
        + SmartPrompt;

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private readonly ManualTimeProvider _clock = new();

    public void Dispose() => _folder.Dispose();

    private string BackupsPath => Path.Combine(_folder.Path, ".vocabdrill", "backups");

    private string DatabasePath => Path.Combine(_folder.Path, ".vocabdrill", "vocabdrill.db");

    [Fact]
    public void Run_ModeSimple_ShowsFileMenu()
    {
        WriteConfig("Simple");
        AddAnimals();
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.StartsWith(MenuClear + Welcome + "\n\n" + FileHeader + "\n", FromFirstMenuClear(), StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSimple_CreatesNoDatabase()
    {
        WriteConfig("Simple");
        AddAnimals();
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.False(File.Exists(DatabasePath));
    }

    [Fact]
    public void Run_ModeBoth_ClearsScreenAndScrollbackThenShowsModeScreen()
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.Equal(MenuClear + ModeScreenText + QuitAnswered + ExitSequence, FromFirstMenuClear());
    }

    [Fact]
    public void Run_ModeBothEscThenYes_ExitsWithoutReadingFurtherKeys()
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Press(Keys.Escape, Keys.Char('y'), Keys.Char('x'));

        CreateApp().Run();

        Assert.Equal(1, _terminal.RemainingKeys);
        Assert.EndsWith(ModePrompt + QuitAnswered + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeBothEscThenNo_ShowsModeScreenAgain()
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Press(Keys.Escape, Keys.Char('n')).QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            MenuClear + ModeScreenText + QuitQuestion + "n\n"
            + MenuClear + ModeScreenText + QuitAnswered + ExitSequence,
            FromFirstMenuClear());
    }

    [Fact]
    public void Run_ModeBothWindowNarrowerThan80_ShowsNarrowWindowAboveWelcomeOfModeScreen()
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Width = 79;
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.StartsWith(MenuClear + NarrowWindow + "\n" + ModeScreenText, FromFirstMenuClear(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("3")]
    [InlineData("")]
    [InlineData("01")]
    [InlineData("Smart")]
    public void Run_ModeBothOtherInput_PrintsInvalidModeAndPromptsAgain(string input)
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Type(input).Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            MenuClear + ModeScreenText + input + "\n" + InvalidMode + ModePrompt + QuitAnswered + ExitSequence,
            FromFirstMenuClear());
    }

    [Theory]
    [InlineData("1")]
    [InlineData(" 1 ")]
    public void Run_ModeBothOne_ShowsFileMenu(string input)
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Type(input).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ModePrompt + input + "\n" + MenuClear + Welcome + "\n\n" + FileHeader + "\n",
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeBothOne_CreatesNoDatabase()
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.False(File.Exists(DatabasePath));
    }

    [Fact]
    public void Run_ModeBothEscAtFilePrompt_ShowsModeScreenWithoutQuestion()
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            FilePrompt + MenuClear + ModeScreenText + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2")]
    [InlineData(" 2 ")]
    public void Run_ModeBothTwo_ShowsSmartMenu(string input)
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Type(input).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(ModePrompt + input + "\n" + SmartAnimalsMenu, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeBothEscAtSmartPrompt_ShowsModeScreenWithoutQuestion()
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Type("2").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt + MenuClear + ModeScreenText + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmart_CreatesDatabaseFile()
    {
        WriteConfig("Smart");
        AddAnimals();
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.True(File.Exists(DatabasePath));
    }

    [Fact]
    public void Run_ModeSmart_ShowsSmartMenuWithSyncedVocabularies()
    {
        WriteConfig("Smart");
        AddAnimals();
        AddFile("French/food.txt", "c1d2e3f4", "bread\tpain");
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            MenuClear + Welcome + "\n\n"
            + SmartHeader + "\n"
            + Underline + "\n"
            + AnimalsRow + "\n"
            + new string('=', 34) + " 1. FRENCH " + new string('=', 35) + "\n"
            + "2      food" + Spaces(39) + "1      0%\n"
            + "\n"
            + NoPracticeTimes
            + SmartPrompt + QuitAnswered + ExitSequence,
            FromFirstMenuClear());
    }

    [Fact]
    public void Run_ModeSmartEscThenYes_ExitsWithoutReadingFurtherKeys()
    {
        WriteConfig("Smart");
        AddAnimals();
        _terminal.Press(Keys.Escape, Keys.Char('y'), Keys.Char('x'));

        CreateApp().Run();

        Assert.Equal(1, _terminal.RemainingKeys);
        Assert.EndsWith(SmartPrompt + QuitAnswered + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartEscThenNo_ShowsSmartMenuAgain()
    {
        WriteConfig("Smart");
        AddAnimals();
        _terminal.Press(Keys.Escape, Keys.Char('n')).QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            SmartAnimalsMenu + QuitQuestion + "n\n" + SmartAnimalsMenu + QuitAnswered + ExitSequence,
            FromFirstMenuClear());
    }

    [Fact]
    public void Run_ModeSmartFileWithInvalidLine_ShowsSyncErrorAboveWelcome()
    {
        WriteConfig("Smart");
        AddFile("French/food.txt", "c1d2e3f4", "cat\tchat", "broken");
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.StartsWith(
            MenuClear
            + "French/food.txt: Invalid file structure on line 3. Each line must be: original<Tab>translation.\n"
            + Welcome + "\n",
            FromFirstMenuClear(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartSessionAndStatisticsToday_ShowsTheirSumAsTodayPracticeTime()
    {
        WriteConfig("Smart");
        AddAnimals();
        AddSession("2026-07-14T08:00:00", 720);
        WriteStatistics("[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 0, \"TotalPracticeSeconds\": 300, \"Days\": {\"2026-07-14\": 300}}]");
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.Contains("\nToday practice time: 17 minutes\n", FromFirstMenuClear(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Keys.RefreshKeys), MemberType = typeof(Keys))]
    public void Run_ModeSmartRefreshKey_ShowsFileAddedSinceLastDraw(ConsoleKeyInfo refresh)
    {
        WriteConfig("Smart");
        AddAnimals();
        _terminal
            .Do(() => AddFile("birds.txt", "0b4d1e85", "owl\thibou"))
            .Press(refresh)
            .QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            SmartPrompt + MenuClear + Welcome + "\n\n"
            + SmartHeader + "\n"
            + Underline + "\n"
            + AnimalsRow + "\n"
            + "2      birds" + Spaces(38) + "1      0%\n",
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartDatabaseOfNewerSchema_PrintsDatabaseNewerAndExitsOnEnter()
    {
        WriteConfig("Smart");
        AddAnimals();
        CreateDatabaseOfNewerSchema();
        _terminal.Press(Keys.Char('x'), Keys.Escape, Keys.Enter, Keys.Char('y'));

        CreateApp().Run();

        Assert.Equal(1, _terminal.RemainingKeys);
        Assert.EndsWith(DatabaseNewer + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartDatabaseOfNewerSchema_LeavesDatabaseUnchanged()
    {
        WriteConfig("Smart");
        AddAnimals();
        CreateDatabaseOfNewerSchema();
        var before = File.ReadAllBytes(DatabasePath);
        _terminal.Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.Equal(before, File.ReadAllBytes(DatabasePath));
    }

    [Fact]
    public void Run_ModeBothTwoDatabaseOfNewerSchema_PrintsDatabaseNewerAndExitsOnEnter()
    {
        WriteConfig("Both");
        AddAnimals();
        CreateDatabaseOfNewerSchema();
        _terminal.Type("2").Press(Keys.Enter, Keys.Char('x'), Keys.Enter, Keys.Char('y'));

        CreateApp().Run();

        Assert.Equal(1, _terminal.RemainingKeys);
        Assert.EndsWith(ModePrompt + "2\n" + DatabaseNewer + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartWindowNarrowerThan80AndFileWithInvalidLine_ShowsNarrowWindowThenSyncErrorAboveWelcome()
    {
        WriteConfig("Smart");
        AddFile("French/food.txt", "c1d2e3f4", "cat\tchat", "broken");
        _terminal.Width = 79;
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.StartsWith(
            MenuClear
            + NarrowWindow + "\n"
            + "French/food.txt: Invalid file structure on line 3. Each line must be: original<Tab>translation.\n"
            + Welcome + "\n",
            FromFirstMenuClear(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartWindowNarrowerThan80_ShowsNarrowWindowAboveWelcomeOfSmartMenu()
    {
        WriteConfig("Smart");
        AddAnimals();
        _terminal.Width = 79;
        _terminal.QuitMenu();

        CreateApp().Run();

        Assert.StartsWith(MenuClear + NarrowWindow + "\n" + Welcome + "\n\n" + SmartHeader + "\n", FromFirstMenuClear(), StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeBothOneWindowNarrowerThan80_ShowsFileMenuWithoutNarrowWindow()
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Width = 79;
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ModePrompt + "1\n" + MenuClear + Welcome + "\n\n" + FileHeader + "\n",
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeBothTwoWindowNarrowerThan80_ShowsSmartMenuWithoutNarrowWindow()
    {
        WriteConfig("Both");
        AddAnimals();
        _terminal.Width = 79;
        _terminal.Type("2").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(ModePrompt + "2\n" + SmartAnimalsMenu, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartRightArrowOnFirstPage_ClearsScreenAndShowsSecondPageThenPrompt()
    {
        WriteConfig("Smart");
        AddPagedFiles();
        _terminal.Press(Keys.RightArrow).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt
            + MenuClear + Welcome + "\n\n"
            + SmartHeader + "\n"
            + Underline + "\n"
            + "101    file101" + Spaces(36) + "1      0%\n"
            + LastPageLine + "\n"
            + "\n"
            + NoPracticeTimes
            + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartLeftArrowOnSecondPage_ClearsScreenAndShowsFirstPageThenPrompt()
    {
        WriteConfig("Smart");
        AddPagedFiles();
        _terminal.Press(Keys.RightArrow, Keys.LeftArrow).QuitMenu();

        CreateApp().Run();

        var lastScreen = LastMenuScreen();
        Assert.StartsWith(Welcome + "\n", lastScreen, StringComparison.Ordinal);
        Assert.Contains("\n1      file001" + Spaces(36) + "1      0%\n", lastScreen, StringComparison.Ordinal);
        Assert.EndsWith(
            FirstPageLine + "\n\n" + NoPracticeTimes + SmartPrompt + QuitAnswered + ExitSequence,
            lastScreen,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartLeftArrowOnFirstPage_IsIgnoredAndInputContinues()
    {
        WriteConfig("Smart");
        AddPagedFiles();
        _terminal.Press(Keys.LeftArrow).Type("drinks").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.Equal(1, Occurrences(_terminal.Output, Welcome));
        Assert.EndsWith(
            FirstPageLine + "\n\n" + NoPracticeTimes
            + SmartPrompt + "drinks\nVocabulary not found.\n" + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartRightArrowOnLastPage_IsIgnoredAndInputContinues()
    {
        WriteConfig("Smart");
        AddPagedFiles();
        _terminal.Press(Keys.RightArrow, Keys.RightArrow).Type("drinks").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.Equal(2, Occurrences(_terminal.Output, Welcome));
        Assert.EndsWith(
            LastPageLine + "\n\n" + NoPracticeTimes
            + SmartPrompt + "drinks\nVocabulary not found.\n" + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartUnknownVocabulary_PrintsVocabularyNotFoundAndPromptsAgain()
    {
        WriteConfig("Smart");
        AddAnimals();
        _terminal.Type("xyz").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt + "xyz\nVocabulary not found.\n" + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeBothTwoTwice_OpensDatabaseOnlyOnce()
    {
        WriteConfig("Both");
        AddAnimals();
        CreateDatabase();
        _terminal
            .Type("2").Press(Keys.Enter, Keys.Escape)
            .Do(() => Directory.Delete(BackupsPath, true))
            .Type("2").Press(Keys.Enter, Keys.Escape)
            .QuitMenu();

        CreateApp().Run();

        Assert.False(Directory.Exists(BackupsPath));
    }

    private App CreateApp() =>
        new(_folder.Path, _terminal, new SayEngine(FakeProcessRunner.Succeeding(Voices)), new FakeAudioPlayer(), _clock, _random, true);

    private string LastMenuScreen()
    {
        var output = _terminal.Output;
        return output[(output.LastIndexOf(MenuClear, StringComparison.Ordinal) + MenuClear.Length)..];
    }

    private static int Occurrences(string text, string value) =>
        (text.Length - text.Replace(value, string.Empty, StringComparison.Ordinal).Length) / value.Length;

    private string FromFirstMenuClear()
    {
        var output = _terminal.Output;
        var start = output.IndexOf(MenuClear, StringComparison.Ordinal);
        Assert.True(start >= 0, "The screen and scrollback were never cleared.");
        return output[start..];
    }

    private void WriteConfig(string mode)
    {
        _folder.CreateFolder("configuration");
        _folder.CreateFile(
            "{\n" +
            "  \"WordRepetitionsAmount\": 5,\n" +
            "  \"FileCompletionsForSuccess\": 3,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"Thomas\",\n" +
            $"  \"Mode\": \"{mode}\"\n" +
            "}\n",
            "configuration/config.json");
    }

    private void WriteStatistics(string json)
    {
        _folder.CreateFolder(".vocabdrill");
        _folder.CreateFile(json, ".vocabdrill/statistics.json");
    }

    private void AddSession(string savedAt, long practiceSeconds)
    {
        using var database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, _clock)).Database;
        SmartRows.InsertSession(database.Connection, savedAt, practiceSeconds);
    }

    private void CreateDatabase() =>
        Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, _clock)).Database.Dispose();

    private void AddPagedFiles()
    {
        for (var number = 1; number <= 101; number++)
        {
            AddFile($"file{number:D3}.txt", $"{number:x8}", "cat\tchat");
        }
    }

    private void CreateDatabaseOfNewerSchema()
    {
        _folder.CreateFolder(".vocabdrill");
        WordTable.CreateFile(DatabasePath, "summer", "été", DatabaseSchema.Migrations.Count + 1);
    }

    private void AddAnimals() => AddFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");

    private void AddFile(string relativePath, string id, params string[] exercises)
    {
        var path = Path.Combine(_folder.Path, "content", relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"# vocabdrill-id: {id}\n" + string.Concat(exercises.Select(line => line + "\n")));
    }

    private static string Spaces(int count) => new(' ', count);
}
