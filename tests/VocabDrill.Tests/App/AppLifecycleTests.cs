using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class AppLifecycleTests : IDisposable
{
    private const string Prompt = "Enter a file name or number: ";

    private const string TranslationPrompt = "\u001b[38;2;154;154;154mEnter the translation:\u001b[38;2;255;255;255m ";

    private const string ConfigExit =
        "Fix configuration/config.json or restore the default to start vocabdrill. Press Enter to exit.";

    private const string ExitSequence = "\u001b[0m\u001b[2J\u001b[H";

    private const string QuitQuestion = "\nQuit vocabdrill? (y/n) ";

    private const string Voices =
        "Albert              en_US    # Hello! My name is Albert.\n" +
        "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n";

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private readonly ManualTimeProvider _clock = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Run_EscThenYesAtMenuPrompt_EndsWithAnswerThenResetThenClearScreen()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.QuitMenu();
        var app = CreateApp();

        app.Run();

        Assert.EndsWith(Prompt + QuitQuestion + "y\n\u001b[0m\u001b[2J\u001b[H", _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_EscThenUpperYAtMenuPrompt_EndsWithAnswerThenExitSequence()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Press(Keys.Escape, Keys.Char('Y'));
        var app = CreateApp();

        app.Run();

        Assert.EndsWith(Prompt + QuitQuestion + "Y\n" + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_EscThenNoThenEscThenYes_WritesExitSequenceOnlyAtEnd()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Press(Keys.Escape, Keys.Char('n')).QuitMenu();
        var app = CreateApp();

        app.Run();

        Assert.Equal(1, Occurrences(_terminal.Output, "\u001b[0m"));
        Assert.EndsWith(Prompt + QuitQuestion + "y\n" + ExitSequence, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ConfigInvalidAndYesThenEscYesAtMenuPrompt_EndsWithAnswerThenExitSequence()
    {
        _folder.CreateFolder("configuration");
        _folder.CreateFile("not json", "configuration/config.json");
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Press(Keys.Char('y')).QuitMenu();
        var app = CreateApp();

        app.Run();

        Assert.EndsWith(Prompt + QuitQuestion + "y\n" + ExitSequence, _terminal.Output, StringComparison.Ordinal);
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
    public void HandleSignal_DuringPractice_RecordsShownPracticeTimeWithoutCompletion()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(4)))
            .Do(app.HandleSignal)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(9)))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([("7f3a9c2e", 0, 10L)], StoredStatistics());
    }

    [Fact]
    public void HandleSignal_DuringPracticeAfterEveryExerciseShown_RecordsOneCompletion()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _random.WithPicks(0, 0);
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter).Type("2").Press(Keys.Enter)
            .Type("chat").Press(Keys.Enter)
            .Do(app.HandleSignal)
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        var record = Assert.Single(StoredStatistics());
        Assert.Equal(1, record.FileCompletions);
    }

    [Fact]
    public void HandleSignal_DuringPractice_SavesStatisticsBeforeWritingReset()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        List<(string FileId, int FileCompletions, long TotalPracticeSeconds)>? statisticsAtReset = null;
        _terminal
            .Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() =>
            {
                _terminal.AfterWriting("\u001b[0m", () => statisticsAtReset = File.Exists(StatisticsPath) ? StoredStatistics() : []);
                app.HandleSignal();
            })
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([("7f3a9c2e", 0, 6L)], statisticsAtReset);
    }

    [Fact]
    public void HandleSignal_DuringPractice_WritesExitSequenceAfterTypedText()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        var outputAfterSignal = string.Empty;
        _terminal
            .Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter)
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
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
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

        Assert.EndsWith(Prompt + ExitSequence, outputAfterSignal, StringComparison.Ordinal);
    }

    [Fact]
    public void HandleSignal_AtQuitQuestion_WritesExitSequenceAfterQuestion()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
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

        Assert.EndsWith(Prompt + QuitQuestion + ExitSequence, outputAfterSignal, StringComparison.Ordinal);
    }

    [Fact]
    public void HandleSignal_AtMenuPrompt_CreatesNoStatistics()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Do(app.HandleSignal).QuitMenu();

        app.RunMenu();

        Assert.False(File.Exists(StatisticsPath));
    }

    [Fact]
    public void HandleSignal_TerminalWriteThrowsDuringPractice_DoesNotThrow()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        Exception? thrown = new InvalidOperationException("HandleSignal was not called.");
        _terminal
            .Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter)
            .Press(Keys.Char('c'))
            .Do(() => thrown = SignalWithFailingWrites(app))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Null(thrown);
    }

    [Fact]
    public void HandleSignal_TerminalWriteThrowsDuringPractice_RecordsPractice()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        _random.WithPicks(0);
        var app = StartApp();
        _terminal
            .Type("1").Press(Keys.Enter).Type("1").Press(Keys.Enter)
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() => SignalWithFailingWrites(app))
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(9)))
            .Press(Keys.Escape, Keys.Char('y')).QuitMenu();

        app.RunMenu();

        Assert.Equal([("7f3a9c2e", 0, 6L)], StoredStatistics());
    }

    private Exception? SignalWithFailingWrites(App app)
    {
        _terminal.WritesFail = true;
        var thrown = Record.Exception(app.HandleSignal);
        _terminal.WritesFail = false;
        return thrown;
    }

    private App CreateApp() =>
        new(_folder.Path, _terminal, FakeProcessRunner.Succeeding(Voices), _clock, _random, "truecolor");

    private App StartApp()
    {
        var app = CreateApp();
        Assert.True(app.Start());
        return app;
    }

    private void WriteConfig()
    {
        _folder.CreateFolder("configuration");
        _folder.CreateFile(
            "{\n" +
            "  \"WordRepetitionsAmount\": 5,\n" +
            "  \"FileCompletionsForSuccess\": 3,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"Thomas\"\n" +
            "}\n",
            "configuration/config.json");
    }

    private string StatisticsPath => Path.Combine(_folder.Path, ".vocabdrill", "statistics.json");

    private List<(string FileId, int FileCompletions, long TotalPracticeSeconds)> StoredStatistics()
    {
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(StatisticsPath));
        return [.. document.RootElement.EnumerateArray().Select(record => (
            record.GetProperty("FileId").GetString()!,
            record.GetProperty("FileCompletions").GetInt32(),
            record.GetProperty("TotalPracticeSeconds").GetInt64()))];
    }

    private static int Occurrences(string text, string value) =>
        (text.Length - text.Replace(value, string.Empty, StringComparison.Ordinal).Length) / value.Length;

    private void AddFile(string relativePath, string id, params string[] exercises)
    {
        var path = Path.Combine(_folder.Path, "content", relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"# vocabdrill-id: {id}\n" + string.Concat(exercises.Select(line => line + "\n")));
    }
}
