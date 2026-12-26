using VocabDrill.Tests.Support;
using static VocabDrill.Tests.Support.AppScreens;

namespace VocabDrill.Tests;

public sealed class AppLifecycleTests : IDisposable
{
    private const string ConfigExit =
        "Fix configuration/config.json or restore the default to start vocabdrill. Press Enter to exit.";

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private readonly ManualTimeProvider _clock = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Run_EscThenYesAtMenuPrompt_EndsWithAnswerThenResetThenClearScreen()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.QuitMenu();
        var app = CreateApp();

        app.Run();

        Assert.EndsWith(FilePrompt + QuitQuestion + "y\n" + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_EscThenUpperYAtMenuPrompt_EndsWithAnswerThenExitSequence()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Press(Keys.Escape, Keys.Char('Y'));
        var app = CreateApp();

        app.Run();

        Assert.EndsWith(FilePrompt + QuitQuestion + "Y\n" + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_EscThenNoThenEscThenYes_WritesExitSequenceOnlyAtEnd()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Press(Keys.Escape, Keys.Char('n')).QuitMenu();
        var app = CreateApp();

        app.Run();

        Assert.Equal(1, Occurrences(_terminal.Output, "\u001b[0m"));
        Assert.EndsWith(FilePrompt + QuitQuestion + "y\n" + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ConfigInvalidAndYesThenEscYesAtSmartMenuPrompt_EndsWithAnswerThenExitSequence()
    {
        _folder.CreateFolder("configuration");
        _folder.CreateFile("not json", "configuration/config.json");
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Press(Keys.Char('y')).QuitMenu();
        var app = CreateApp();

        app.Run();

        Assert.EndsWith(SmartPrompt + QuitQuestion + "y\n" + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ConfigInvalidAndNo_EndsWithExitMessageThenExitSequence()
    {
        _folder.CreateFolder("configuration");
        _folder.CreateFile("not json", "configuration/config.json");
        _terminal.Press(Keys.Char('n'), Keys.Enter);
        var app = CreateApp();

        app.Run();

        Assert.EndsWith(ConfigExit + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_PronunciationFilePracticed_RecordsPracticeTimeAndCompletion()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile(
            "animals.txt", "7f3a9c2e", "# vocabdrill-type: pronunciation", "un chat (a cat)\tun chat (a cat)", "un chien (a dog)\tun chien (a dog)");
        _random.WithPicks(0, 0);
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Enter)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(4)))
            .Press(Keys.Char(' '))
            .Press(Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 1, 10)], StoredStatistics());
    }

    [Fact]
    public void HandleSignal_DuringPractice_RecordsShownPracticeTimeWithoutCompletion()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(4)))
            .Do(app.HandleSignal)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(9)))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 0, 10)], StoredStatistics());
    }

    [Fact]
    public void HandleSignal_AtPronunciationPrompt_RecordsPracticeTimeOnce()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile(
            "animals.txt", "7f3a9c2e", "# vocabdrill-type: pronunciation", "un chat (a cat)\tun chat (a cat)", "un chien (a dog)\tun chien (a dog)");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Do(app.HandleSignal)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(9)))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 0, 6)], StoredStatistics());
    }

    [Fact]
    public void HandleSignal_DuringPracticeAfterEveryExerciseShown_RecordsOneCompletion()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0, 0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "2")
            .Type("chat").Press(Keys.Enter)
            .Do(app.HandleSignal)
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 1, 0)], StoredStatistics());
    }

    [Fact]
    public void HandleSignal_DuringPractice_SavesStatisticsBeforeWritingReset()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        IReadOnlyList<StatisticsRecord>? statisticsAtReset = null;
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() =>
            {
                _terminal.AfterWriting("\u001b[0m", () => statisticsAtReset = File.Exists(StatisticsPath) ? StoredStatistics() : []);
                app.HandleSignal();
            })
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 0, 6)], statisticsAtReset);
    }

    [Fact]
    public void HandleSignal_DuringPractice_WritesExitSequenceAfterTypedText()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        var outputAfterSignal = string.Empty;
        _terminal
            .StartPractice("1", "1")
            .Press(Keys.Char('c'))
            .Do(() =>
            {
                app.HandleSignal();
                outputAfterSignal = _terminal.Output;
            })
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.EndsWith("cat\n" + TranslationPrompt + "c" + ExitSequence, outputAfterSignal, StringComparison.Ordinal);
    }

    [Fact]
    public void HandleSignal_AtMenuPrompt_WritesOnlyExitSequence()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        var outputAfterSignal = string.Empty;
        _terminal
            .Do(() =>
            {
                app.HandleSignal();
                outputAfterSignal = _terminal.Output;
            })
            .QuitMenu();

        app.RunMenu();

        Assert.EndsWith(FilePrompt + ExitSequence, outputAfterSignal, StringComparison.Ordinal);
    }

    [Fact]
    public void HandleSignal_AtQuitQuestion_WritesExitSequenceAfterQuestion()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        var outputAfterSignal = string.Empty;
        _terminal
            .Press(Keys.Escape)
            .Do(() =>
            {
                app.HandleSignal();
                outputAfterSignal = _terminal.Output;
            })
            .Press(Keys.Char('y'));

        app.RunMenu();

        Assert.EndsWith(FilePrompt + QuitQuestion + ExitSequence, outputAfterSignal, StringComparison.Ordinal);
    }

    [Fact]
    public void HandleSignal_AtMenuPrompt_CreatesNoStatistics()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Do(app.HandleSignal).QuitMenu();

        app.RunMenu();

        Assert.False(File.Exists(StatisticsPath));
    }

    [Fact]
    public void HandleSignal_TerminalWriteThrowsDuringPractice_DoesNotThrow()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        Exception? thrown = new InvalidOperationException("HandleSignal was not called.");
        _terminal
            .StartPractice("1", "1")
            .Press(Keys.Char('c'))
            .Do(() => thrown = SignalWithFailingWrites(app))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Null(thrown);
    }

    [Fact]
    public void HandleSignal_TerminalWriteThrowsDuringPractice_RecordsPractice()
    {
        _folder.WriteAppConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .StartPractice("1", "1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() => SignalWithFailingWrites(app))
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(9)))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 0, 6)], StoredStatistics());
    }

    private Exception? SignalWithFailingWrites(App app)
    {
        _terminal.WritesFail = true;
        var thrown = Record.Exception(app.HandleSignal);
        _terminal.WritesFail = false;
        return thrown;
    }

    private App CreateApp() => TestApps.Create(_folder, _terminal, _clock, _random);

    private App StartApp()
    {
        var app = CreateApp();
        Assert.True(app.Start());
        return app;
    }

    private string StatisticsPath => SavedStatistics.PathIn(_folder.Path);

    private IReadOnlyList<StatisticsRecord> StoredStatistics() => SavedStatistics.Read(_folder.Path);
}
