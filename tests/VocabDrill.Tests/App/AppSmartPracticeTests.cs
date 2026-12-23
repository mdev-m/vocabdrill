using Microsoft.Data.Sqlite;
using VocabDrill.Tests.Support;
using static VocabDrill.Tests.Support.AppScreens;

namespace VocabDrill.Tests;

public sealed class AppSmartPracticeTests : IDisposable
{
    private const string SuccessColor = "\u001b[38;2;78;201;78m";

    private const string TextColor = "\u001b[38;2;255;255;255m";

    private const string NotesColor = "\u001b[38;2;255;215;0m";

    private const string MutedColor = "\u001b[38;2;154;154;154m";

    private const string TranslationPrompt = MutedColor + "Enter the translation:" + TextColor + " ";

    private const string RepetitionsPrompt = "Enter repetitions per word (5): ";

    private const string ShufflePrompt = "Shuffle the words? (Y/n) ";

    private const string ReturnToMenu = "Press any key to return to the menu.\n";

    private const string Today = "2026-07-14";

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private readonly ManualTimeProvider _clock = new();
    private readonly FakeProcessRunner _processes = FakeProcessRunner.Succeeding(Voices);

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Run_ModeSmartVocabularyNumber_AsksRepetitionsAndShuffleThenShowsFirstExercise()
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type("1").Press(Keys.Enter, Keys.Enter, Keys.Char('n')).Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            SmartPrompt + "1\n" + RepetitionsPrompt + "\n" + ShufflePrompt + "n\n" + ClearScreen + "cat\n" + TranslationPrompt,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartVocabularyName_AsksRepetitionsAndShuffleThenShowsFirstExercise()
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type("animals").Press(Keys.Enter).Type("2").Press(Keys.Enter, Keys.Char('n')).Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            SmartPrompt + "animals\n" + RepetitionsPrompt + "2\n" + ShufflePrompt + "n\n" + ClearScreen + "cat\n" + TranslationPrompt,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartSyncedVocabularyShuffleOff_ShowsExercisesInFileOrder()
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "sun\tsoleil", "cat\tchat", "dog\tchien");
        StartPractice("1").Answer("soleil", "chat", "chien").Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen
            + Correct("sun", "soleil") + Correct("cat", "chat") + Correct("dog", "chien")
            + SuccessColor + "CONGRATULATIONS!!!" + TextColor + "\n",
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartCombinedVocabularyShuffleOff_ShowsExercisesInItsOwnOrder()
    {
        WriteSmartConfig();
        AddAnimals();
        AddCombined(("dog", 1), ("cat", 2));
        StartPractice("2").Answer("chien", "chat").Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen
            + Correct("dog", "chien") + Correct("cat", "chat")
            + SuccessColor + "CONGRATULATIONS!!!" + TextColor + "\n",
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartVocabularyWithNotes_PrintsNotesBeforeFirstExercise()
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "----", NotesText.SummerTheory, "----", "cat\tchat", "dog\tchien");
        StartPractice("1").Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + NotesColor + NotesText.SummerTheory + TextColor + "\n\n" + "cat\n" + TranslationPrompt,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartPracticeAnswers_AddsCorrectAndWrongAttemptsForToday()
    {
        WriteSmartConfig();
        AddAnimals();
        StartPractice("1").Answer("chat", "x", "chien").Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            [new ExerciseDayRow(ExerciseId("cat"), Today, 1, 0), new ExerciseDayRow(ExerciseId("dog"), Today, 1, 1)],
            StoredExerciseDays());
    }

    [Fact]
    public void Run_ModeSmartPracticeFinish_AddsSessionWithLocalTimePracticeTimeTypeAndVocabulary()
    {
        WriteSmartConfig();
        AddAnimals();
        _clock.Zone = TimeZoneInfo.CreateCustomTimeZone("UTC+02", TimeSpan.FromHours(2), "UTC+02", "UTC+02");
        StartPractice("1");
        AnswerCatDogDogIn65Seconds().Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal([new SessionRow("2026-07-14T11:01:05", 65, "Translation", VocabularyId("animals"))], StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartPracticeEscThenYes_AddsSession()
    {
        WriteSmartConfig();
        AddAnimals();
        StartPractice("1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(4)))
            .Press(Keys.Char('c'))
            .Press(Keys.Escape, Keys.Char('y'))
            .QuitMenu();

        CreateApp().Run();

        Assert.Equal([new SessionRow("2026-07-14T09:00:04", 4, "Translation", VocabularyId("animals"))], StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartPracticeFinish_DoesNotWriteStatisticsJson()
    {
        WriteSmartConfig();
        AddAnimals();
        StartPractice("1").Answer("chat", "chien").Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.False(File.Exists(SavedStatistics.PathIn(_folder.Path)));
    }

    [Fact]
    public void Run_ModeSmartPracticeFinish_ShowsSmartMenuWithNewSuccessRateLastPracticedAndPracticeTimes()
    {
        WriteSmartConfig();
        AddAnimals();
        StartPractice("1");
        AnswerCatDogDogIn65Seconds().Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            ReturnToMenu
            + SmartMenuOpening("1      animals" + Spaces(36) + "2      75%" + Spaces(6) + Today)
            + "\n"
            + "Today practice time: 1 minute\n"
            + "Week practice time: 1 minute\n"
            + "Total practice time: 1 minute\n"
            + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartEscAtRepetitionsPrompt_PrintsSmartPromptOnNewLine()
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt + "1\n" + RepetitionsPrompt + "\n" + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartEscAtRepetitionsPrompt_AddsNoSession()
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Empty(StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartEscAtShufflePrompt_PrintsSmartPromptOnNewLine()
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt + "1\n" + RepetitionsPrompt + "1\n" + ShufflePrompt + "\n" + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartCombinedFromFilesWithDifferentSpokenSides_SpeaksEachExerciseSide()
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "# vocabdrill-speak: original", "cat\tchat");
        _folder.AddContentFile("pets.txt", "c1d2e3f4", "dog\tchien");
        AddCombined(("cat", 1), ("dog", 2));
        _terminal
            .Type("3").Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char('n'))
            .Type("pp").Type("chat").Press(Keys.Enter)
            .Type("pp").Type("chien").Press(Keys.Enter)
            .Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            ["-v Thomas cat", "-v Thomas chien"],
            _processes.StartCalls.Select(call => string.Join(' ', call.Arguments)));
    }

    [Fact]
    public void HandleSignal_DuringSmartPractice_AddsSessionOnceWithPracticeTimeAtSignal()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        StartPractice("1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(4)))
            .Do(app.HandleSignal)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(9)))
            .Press(Keys.Escape, Keys.Char('y'))
            .QuitMenu();

        app.Run();

        Assert.Equal([new SessionRow("2026-07-14T09:00:10", 10, "Translation", VocabularyId("animals"))], StoredSessions());
    }

    [Fact]
    public void HandleSignal_DuringSmartPractice_AddsSessionBeforeWritingReset()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        IReadOnlyList<SessionRow>? sessionsAtReset = null;
        StartPractice("1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() =>
            {
                _terminal.AfterWriting("\u001b[0m", () => sessionsAtReset = StoredSessions());
                app.HandleSignal();
            })
            .Press(Keys.Escape, Keys.Char('y'))
            .QuitMenu();

        app.Run();

        Assert.Equal([new SessionRow("2026-07-14T09:00:06", 6, "Translation", VocabularyId("animals"))], sessionsAtReset);
    }

    [Fact]
    public void HandleSignal_AfterAnswerInSmartPractice_KeepsRecordedAttempt()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        StartPractice("1")
            .Type("chat").Press(Keys.Enter)
            .Do(app.HandleSignal)
            .Press(Keys.Escape, Keys.Char('y'))
            .QuitMenu();

        app.Run();

        Assert.Equal([new ExerciseDayRow(ExerciseId("cat"), Today, 1, 0)], StoredExerciseDays());
    }

    [Theory]
    [InlineData("")]
    [InlineData("cat")]
    public void Run_ModeSmartVocabularyWithoutLiveExercises_PrintsNoWordsToPracticeAndPromptsAgain(string line)
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", line);
        _terminal.Type("1").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            SmartPrompt + "1\nNo words to practice.\n" + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("cat")]
    public void Run_ModeSmartVocabularyWithoutLiveExercises_AddsNoSession(string line)
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", line);
        _terminal.Type("1").Press(Keys.Enter).QuitMenu();

        CreateApp().Run();

        Assert.Empty(StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartRepetitionsTwo_AddsAttemptForEveryAnswer()
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Type("1").Press(Keys.Enter).Type("2").Press(Keys.Enter, Keys.Char('n'))
            .Answer("chat", "chat").Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal([new ExerciseDayRow(ExerciseId("cat"), Today, 2, 0)], StoredExerciseDays());
    }

    [Fact]
    public void HandleSignal_AtReturnToMenuAfterSmartFinish_KeepsOneSession()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        StartPractice("1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(7)))
            .Answer("chat", "chien")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(5)))
            .Do(app.HandleSignal)
            .Press(Keys.Char('x'))
            .QuitMenu();

        app.Run();

        Assert.Equal([new SessionRow("2026-07-14T09:00:07", 7, "Translation", VocabularyId("animals"))], StoredSessions());
    }

    [Fact]
    public void HandleSignal_AtSmartMenuPrompt_AddsNoSession()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        _terminal.Do(app.HandleSignal).QuitMenu();

        app.Run();

        Assert.Empty(StoredSessions());
    }

    [Fact]
    public void HandleSignal_AtSmartMenuPrompt_WritesExitSequence()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        var outputAtSignal = string.Empty;
        _terminal.Do(() =>
        {
            app.HandleSignal();
            outputAtSignal = _terminal.Output;
        }).QuitMenu();

        app.Run();

        Assert.EndsWith(SmartPrompt + ExitSequence, outputAtSignal, StringComparison.Ordinal);
    }

    [Fact]
    public void HandleSignal_AtSmartRepetitionsPrompt_AddsNoSession()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        _terminal.Type("1").Press(Keys.Enter).Do(app.HandleSignal).Press(Keys.Escape).QuitMenu();

        app.Run();

        Assert.Empty(StoredSessions());
    }

    [Fact]
    public void HandleSignal_AtSmartRepetitionsPrompt_WritesExitSequence()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        var outputAtSignal = string.Empty;
        _terminal.Type("1").Press(Keys.Enter).Do(() =>
        {
            app.HandleSignal();
            outputAtSignal = _terminal.Output;
        }).Press(Keys.Escape).QuitMenu();

        app.Run();

        Assert.EndsWith(RepetitionsPrompt + ExitSequence, outputAtSignal, StringComparison.Ordinal);
    }

    private static string Correct(string original, string translation) =>
        original + "\n" + TranslationPrompt + translation + "\n" + SuccessColor + "Great!" + TextColor + "\n\n";

    private App CreateApp() =>
        new(_folder.Path, _terminal, new SayEngine(_processes), new AfplayPlayer(_processes), _clock, _random, true);

    private void WriteSmartConfig() => _folder.WriteAppConfig("Smart", displayVocabularyOnStart: "false");

    private void AddAnimals() => _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");

    private ScriptedTerminal StartPractice(string vocabulary) =>
        _terminal.Type(vocabulary).Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char('n'));

    private ScriptedTerminal AnswerCatDogDogIn65Seconds() =>
        _terminal
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(30)))
            .Type("chat").Press(Keys.Enter)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(30)))
            .Type("x").Press(Keys.Enter)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(5)))
            .Type("chien").Press(Keys.Enter);

    private void AddCombined(params (string Original, long Position)[] members)
    {
        using var database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, _clock)).Database;
        ContentSync.Run(database, _folder.Path, new ScriptedIds().Next);
        var exercises = SmartRows.Exercises(database.Connection);
        var category = SmartRows.InsertCombinedCategory(database.Connection, isCollapsed: false);
        var combined = SmartRows.InsertCombinedVocabulary(database.Connection, "animals Combined 1", category);
        foreach (var (original, position) in members)
        {
            SmartRows.InsertCombinedExercise(database.Connection, combined, exercises.Single(exercise => exercise.Original == original).Id, position);
        }
    }

    private SqliteConnection OpenStoredDatabase() =>
        SqliteFile.Open(Path.Combine(_folder.Path, AppPaths.DataFolder, DatabaseFileNames.Database));

    private IReadOnlyList<SessionRow> StoredSessions()
    {
        using var connection = OpenStoredDatabase();
        return SmartRows.Sessions(connection);
    }

    private IReadOnlyList<ExerciseDayRow> StoredExerciseDays()
    {
        using var connection = OpenStoredDatabase();
        return SmartRows.ExerciseDays(connection);
    }

    private long ExerciseId(string original)
    {
        using var connection = OpenStoredDatabase();
        return SmartRows.Exercises(connection).Single(exercise => exercise.Original == original).Id;
    }

    private long VocabularyId(string name)
    {
        using var connection = OpenStoredDatabase();
        return SmartRows.Vocabularies(connection).Single(vocabulary => vocabulary.Name == name).Id;
    }
}
