using VocabDrill.Tests.Support;
using static VocabDrill.Tests.Support.AppScreens;

namespace VocabDrill.Tests;

public sealed class AppSmartMenuTests : IDisposable
{
    private const string ClearScreen = "\u001b[2J\u001b[H";

    private const string ArchiveOnlyCombined =
        "Only a combined vocabulary can be archived here. Move a file to content/Archive to archive it.\n";

    private const string StatisticsSeparator = "================================== STATISTICS ==================================";

    private const string StatisticsHeader = "Date        Day        Practice time";

    private const string StatisticsReturn = "Press Esc or Enter to return to the menu.\n";

    private const string SessionsAndStatisticsScreen =
        StatisticsSeparator + "\n"
        + StatisticsHeader + "\n"
        + "________________________________________________________________________________\n"
        + "2026-07-14  Tuesday    17 minutes\n"
        + "2026-07-12  Sunday     2 minutes\n"
        + "2026-07-10  Friday     1 minute\n"
        + "Earlier                44 minutes\n"
        + "\n"
        + "Total practice time: 1 hour, 4 minutes\n"
        + StatisticsReturn;

    private const string SessionsAndStatisticsTimes =
        "Today practice time: 17 minutes\n"
        + "Week practice time: 17 minutes\n"
        + "Total practice time: 1 hour, 4 minutes\n";

    private static readonly string AnimalsRow = "1      animals" + Spaces(36) + "2      0%";

    private static readonly string FrenchSeparator = new string('=', 34) + " 1. FRENCH " + new string('=', 35);

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private readonly ManualTimeProvider _clock = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Run_ModeSmartToggleCategoryNumber_ClearsScreenAndShowsMenuWithCategoryCollapsed()
    {
        _folder.WriteAppConfig("Smart");
        AddCategoryFiles();
        _terminal.Type("-t 1").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt + "-t 1\n"
            + SmartMenuOpening(
                AnimalsRow,
                FrenchSeparator,
                new string('=', 34) + " 2. NATURE " + new string('=', 35),
                "2      birds" + Spaces(38) + "1      0%")
            + "\n"
            + NoPracticeTimes
            + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartToggleCategoryNumber_StoresCategoryCollapsed()
    {
        _folder.WriteAppConfig("Smart");
        AddCategoryFiles();
        _terminal.Type("-t 1").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            [("French", true), ("Nature", false)],
            StoredCategories()
                .Select(category => (category.Name, category.IsCollapsed))
                .OrderBy(category => category.Name, StringComparer.Ordinal));
    }

    [Fact]
    public void Run_ModeSmartToggleCollapsedCategoryByName_ClearsScreenAndShowsMenuWithCategoryExpanded()
    {
        _folder.WriteAppConfig("Smart");
        AddCategoryFiles();
        _terminal.Type("-t 1").Press(Keys.Enter).Type("-t french").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt + "-t french\n"
            + SmartMenuOpening(
                AnimalsRow,
                FrenchSeparator,
                "2      drinks" + Spaces(37) + "1      0%",
                "3      food" + Spaces(39) + "1      0%",
                new string('=', 34) + " 2. NATURE " + new string('=', 35),
                "4      birds" + Spaces(38) + "1      0%")
            + "\n"
            + NoPracticeTimes
            + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartToggleCategoryOnSecondPage_ShowsMenuAtFirstPage()
    {
        _folder.WriteAppConfig("Smart");
        AddPagedFiles();
        _folder.AddContentFile("French/food.txt", "c1d2e3f4", "bread\tpain");
        _terminal.Press(Keys.RightArrow).Type("-t 1").Press(Keys.Enter).QuitMenu();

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
    public void Run_ModeSmartArchiveCombinedNumber_ClearsScreenAndShowsMenuWithoutIt()
    {
        _folder.WriteAppConfig("Smart");
        AddCombinedSetup();
        _terminal.Type("-a 3").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt + "-a 3\n"
            + SmartMenuOpening(AnimalsRow, FrenchSeparator, "2      food" + Spaces(39) + "1      0%")
            + "\n"
            + NoPracticeTimes
            + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartArchiveCombinedNumber_StoresItArchived()
    {
        _folder.WriteAppConfig("Smart");
        AddCombinedSetup();
        _terminal.Type("-a 3").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            ["animals Combined 1"],
            StoredVocabularies().Where(vocabulary => vocabulary.IsArchived).Select(vocabulary => vocabulary.Name));
    }

    [Fact]
    public void Run_ModeSmartArchiveSyncedNumber_PrintsArchiveOnlyCombinedAndPromptsAgain()
    {
        _folder.WriteAppConfig("Smart");
        AddCombinedSetup();
        _terminal.Type("-a 1").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.Equal(1, Occurrences(_terminal.Output, Welcome));
        Assert.EndsWith(
            SmartPrompt + "-a 1\n" + ArchiveOnlyCombined + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("-s")]
    [InlineData(" -Statistics ")]
    public void Run_ModeSmartStatisticsCommand_ClearsScreenAndShowsSessionsAndStatisticsJsonByDate(string command)
    {
        _folder.WriteAppConfig("Smart");
        AddAnimals();
        AddSessionsAndStatistics();
        var outputOnScreen = string.Empty;
        _terminal.Type(command).Press(Keys.Enter).Do(() => outputOnScreen = _terminal.Output).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(SmartPrompt + command + "\n" + ClearScreen + SessionsAndStatisticsScreen, outputOnScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartStatisticsCommandWithoutPractice_ShowsNoPracticeYet()
    {
        _folder.WriteAppConfig("Smart");
        AddAnimals();
        var outputOnScreen = string.Empty;
        _terminal.Type("-s").Press(Keys.Enter).Do(() => outputOnScreen = _terminal.Output).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt + "-s\n"
            + ClearScreen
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

    [Theory]
    [MemberData(nameof(ReturnKeys))]
    public void Run_ModeSmartStatisticsScreenReturnKey_ClearsScreenAndShowsSmartMenu(ConsoleKeyInfo key)
    {
        _folder.WriteAppConfig("Smart");
        AddAnimals();
        AddSessionsAndStatistics();
        _terminal.Type("-s").Press(Keys.Enter, key).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SessionsAndStatisticsScreen
            + SmartMenuOpening(AnimalsRow)
            + "\n"
            + SessionsAndStatisticsTimes
            + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartStatisticsScreenOtherKeys_AreIgnoredUntilReturnKey()
    {
        _folder.WriteAppConfig("Smart");
        AddAnimals();
        AddSessionsAndStatistics();
        _terminal.Type("-s").Press(Keys.Enter).Type("x").Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SessionsAndStatisticsScreen
            + SmartMenuOpening(AnimalsRow)
            + "\n"
            + SessionsAndStatisticsTimes
            + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartStatisticsFromSecondPage_ReturnsToMenuAtFirstPage()
    {
        _folder.WriteAppConfig("Smart");
        AddPagedFiles();
        _terminal.Press(Keys.RightArrow).Type("-s").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        var lastScreen = LastMenuScreen();
        Assert.StartsWith(Welcome + "\n", lastScreen, StringComparison.Ordinal);
        Assert.Contains("\n1      file001" + Spaces(36) + "1      0%\n", lastScreen, StringComparison.Ordinal);
        Assert.EndsWith(
            FirstPageLine + "\n\n" + NoPracticeTimes + SmartPrompt + QuitAnswered + ExitSequence,
            lastScreen,
            StringComparison.Ordinal);
    }

    public static TheoryData<ConsoleKeyInfo> ReturnKeys() => new() { Keys.Escape, Keys.Enter };

    private App CreateApp() =>
        new(_folder.Path, _terminal, new SayEngine(FakeProcessRunner.Succeeding(Voices)), new FakeAudioPlayer(), _clock, _random, true);

    private string LastMenuScreen()
    {
        var output = _terminal.Output;
        return output[(output.LastIndexOf(MenuClear, StringComparison.Ordinal) + MenuClear.Length)..];
    }

    private void AddAnimals() => _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");

    private void AddCategoryFiles()
    {
        AddAnimals();
        _folder.AddContentFile("French/drinks.txt", "a1b2c3d4", "water\teau");
        _folder.AddContentFile("French/food.txt", "c1d2e3f4", "bread\tpain");
        _folder.AddContentFile("Nature/birds.txt", "0b4d1e85", "owl\thibou");
    }

    private void AddCombinedSetup()
    {
        AddAnimals();
        _folder.AddContentFile("French/food.txt", "c1d2e3f4", "bread\tpain");
        using var database = OpenDatabase();
        ContentSync.Run(database, _folder.Path, new ScriptedIds().Next);
        var cat = SmartRows.Exercises(database.Connection).Single(exercise => exercise.Original == "cat").Id;
        var category = SmartRows.InsertCombinedCategory(database.Connection, isCollapsed: false);
        var combined = SmartRows.InsertCombinedVocabulary(database.Connection, "animals Combined 1", category);
        SmartRows.InsertCombinedExercise(database.Connection, combined, cat, 1);
    }

    private void AddSessionsAndStatistics()
    {
        using (var database = OpenDatabase())
        {
            SmartRows.InsertSession(database.Connection, "2026-07-14T08:00:00", 720);
            SmartRows.InsertSession(database.Connection, "2026-07-12T10:00:00", 120);
        }

        _folder.CreateFolder(".vocabdrill");
        _folder.CreateFile(
            "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 0, \"TotalPracticeSeconds\": 3000,"
            + " \"Days\": {\"2026-07-14\": 300, \"2026-07-10\": 60}}]",
            ".vocabdrill/statistics.json");
    }

    private void AddPagedFiles()
    {
        for (var number = 1; number <= 101; number++)
        {
            _folder.AddContentFile($"file{number:D3}.txt", $"{number:x8}", "cat\tchat");
        }
    }

    private SmartDatabase OpenDatabase() =>
        Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, _clock)).Database;

    private IReadOnlyList<CategoryRow> StoredCategories()
    {
        using var database = OpenDatabase();
        return SmartRows.Categories(database.Connection);
    }

    private IReadOnlyList<VocabularyRow> StoredVocabularies()
    {
        using var database = OpenDatabase();
        return SmartRows.Vocabularies(database.Connection);
    }
}
