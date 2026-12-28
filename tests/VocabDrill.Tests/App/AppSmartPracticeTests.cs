using VocabDrill.Tests.Support;
using static VocabDrill.Tests.Support.AppScreens;

namespace VocabDrill.Tests;

public sealed class AppSmartPracticeTests : IDisposable
{
    private const string Today = "2026-07-14";

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private readonly ManualTimeProvider _clock = new();
    private readonly FakeProcessRunner _processes = FakeProcessRunner.Succeeding(Voices);

    private readonly CurrentSound _sound = new();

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
        _folder.AddCombined(_clock, ("dog", 1), ("cat", 2));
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
            [new ExerciseDayRow(_folder.StoredExerciseId("cat"), Today, 1, 0), new ExerciseDayRow(_folder.StoredExerciseId("dog"), Today, 1, 1)],
            _folder.StoredExerciseDays());
    }

    [Fact]
    public void Run_ModeSmartPronunciationVocabulary_AddsCorrectAttemptForEveryWord()
    {
        WriteSmartConfig();
        _folder.AddContentFile(
            "animals.txt", "7f3a9c2e", "# vocabdrill-type: pronunciation", "un chat (a cat)\tun chat (a cat)", "un chien (a dog)\tun chien (a dog)");
        StartPractice("1").Press(Keys.Enter, Keys.Char(' ')).Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            [
                new ExerciseDayRow(_folder.StoredExerciseId("un chat (a cat)"), Today, 1, 0),
                new ExerciseDayRow(_folder.StoredExerciseId("un chien (a dog)"), Today, 1, 0),
            ],
            _folder.StoredExerciseDays());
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

        Assert.Equal([new SessionRow("2026-07-14T11:01:05", 65, "Translation", _folder.StoredVocabularyId("animals"))], _folder.StoredSessions());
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

        Assert.Equal([new SessionRow("2026-07-14T09:00:04", 4, "Translation", _folder.StoredVocabularyId("animals"))], _folder.StoredSessions());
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
            + SmartMenuOpening("1      animals" + Spaces(33) + "2      75%   1     " + Today)
            + "\n"
            + "Today practice time: 1 minute\n"
            + "Week practice time: 1 minute\n"
            + "Total practice time: 1 minute\n"
            + SmartCommands + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    public void Run_ModeSmartPracticeOfSourceOrCombinedVocabulary_RaisesRepetitionsOfBothRows(string practiced)
    {
        WriteSmartConfig();
        AddAnimals();
        _folder.AddCombined(_clock, ("cat", 1), ("dog", 2));
        _folder.AddDays(_clock, ("cat", "2026-07-10", 1, 0), ("dog", "2026-07-10", 1, 0));
        StartPractice(practiced).Answer("chat", "chien").Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ReturnToMenu
            + SmartMenuOpening(
                "1      animals" + Spaces(33) + "2      100%  2     " + Today,
                CategorySeparator(1, "COMBINED"),
                "2      animals Combined 1" + Spaces(22) + "2      100%  2     " + Today),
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

        Assert.Empty(_folder.StoredSessions());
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
        _folder.AddCombined(_clock, ("cat", 1), ("dog", 2));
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
    public void Run_ModeSmartVocabularyRecordingExistsAndDoubleP_PlaysRecordingUnderAppFolder()
    {
        WriteSmartConfig();
        AddCatWithRecording();
        StartPractice("1").Type("pp").Type("chat").Press(Keys.Enter, Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        AssertPlaysCatRecording();
    }

    [Fact]
    public void Run_ModeSmartNewPracticeRecordingExistsAndDoubleP_PlaysRecordingUnderAppFolder()
    {
        WriteSmartConfig();
        AddCatWithRecording();
        _terminal.Type("-c").Press(Keys.Enter).Type("5").Press(Keys.Enter, Keys.Enter).Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char('n'))
            .Type("pp").Type("chat").Press(Keys.Enter, Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        AssertPlaysCatRecording();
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

        Assert.Equal([new SessionRow("2026-07-14T09:00:10", 10, "Translation", _folder.StoredVocabularyId("animals"))], _folder.StoredSessions());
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
                _terminal.AfterWriting("\u001b[0m", () => sessionsAtReset = _folder.StoredSessions());
                app.HandleSignal();
            })
            .Press(Keys.Escape, Keys.Char('y'))
            .QuitMenu();

        app.Run();

        Assert.Equal([new SessionRow("2026-07-14T09:00:06", 6, "Translation", _folder.StoredVocabularyId("animals"))], sessionsAtReset);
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

        Assert.Equal([new ExerciseDayRow(_folder.StoredExerciseId("cat"), Today, 1, 0)], _folder.StoredExerciseDays());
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

        Assert.Empty(_folder.StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartRepetitionsTwo_AddsAttemptForEveryAnswer()
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Type("1").Press(Keys.Enter).Type("2").Press(Keys.Enter, Keys.Char('n'))
            .Answer("chat", "chat").Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal([new ExerciseDayRow(_folder.StoredExerciseId("cat"), Today, 2, 0)], _folder.StoredExerciseDays());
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

        Assert.Equal([new SessionRow("2026-07-14T09:00:07", 7, "Translation", _folder.StoredVocabularyId("animals"))], _folder.StoredSessions());
    }

    [Fact]
    public void HandleSignal_AtSmartMenuPrompt_AddsNoSession()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        _terminal.Do(app.HandleSignal).QuitMenu();

        app.Run();

        Assert.Empty(_folder.StoredSessions());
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

        Assert.Empty(_folder.StoredSessions());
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
        new(_folder.Path, _terminal, new SayEngine(_processes, _sound), new AfplayPlayer(_processes, _sound), _clock, _random, true);

    private void WriteSmartConfig() => _folder.WriteAppConfig("Smart", displayVocabularyOnStart: "false");

    private void AddAnimals() => _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");

    private void AddCatWithRecording()
    {
        _folder.AddContentFile("French/cat/cat.txt", "7f3a9c2e", "# vocabdrill-audio: cat.wav", "cat\tchat");
        _folder.CreateFile([0x52, 0x49, 0x46, 0x46], "content/French/cat/cat.wav");
    }

    private void AssertPlaysCatRecording()
    {
        var call = Assert.Single(_processes.StartCalls);
        Assert.Equal("/usr/bin/afplay", call.FileName);
        Assert.Equal([Path.Combine(_folder.Path, "content", "French", "cat", "cat.wav")], call.Arguments);
    }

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
}
