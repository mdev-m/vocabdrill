using System.Runtime.Versioning;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class AppMenuTests : IDisposable
{
    private const string Prompt = "Enter a file name or number: ";

    private const string Welcome = "WELCOME TO VOCABDRILL!";

    private const string SuccessColor = "\u001b[38;2;78;201;78m";

    private const string TextColor = "\u001b[38;2;255;255;255m";

    private const string Voices =
        "Albert              en_US    # Hello! My name is Albert.\n" +
        "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n";

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private int _startLength;

    public void Dispose() => _folder.Dispose();

    private string MenuOutput => _terminal.Output[_startLength..];

    [Fact]
    public void RunMenu_EscAtFilePrompt_ReturnsWithoutReadingFurtherKeys()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Press(Keys.Escape, Keys.Char('x'));

        app.RunMenu();

        Assert.Equal(1, _terminal.RemainingKeys);
    }

    [Fact]
    public void RunMenu_FilesWithStatistics_PrintsMenuLinesThenPrompt()
    {
        WriteConfig(completionsForSuccess: 2);
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");
        AddFile("French/verbs.txt", "0b1c2d3e", "to be\têtre");
        WriteStatistics(
            "[{\"FileId\": \"7f3a9c2e\", \"FileCompletions\": 2, \"TotalPracticeSeconds\": 3720}," +
            " {\"FileId\": \"0b1c2d3e\", \"FileCompletions\": 1, \"TotalPracticeSeconds\": 300}]");
        var app = StartApp();
        _terminal.Press(Keys.Escape);

        app.RunMenu();

        Assert.Equal(
            Welcome + "\n"
            + "\n"
            + "No.    File name" + Spaces(46) + "Words  Completions\n"
            + new string('_', 80) + "\n"
            + SuccessColor + "1      animals" + Spaces(48) + "2      2" + TextColor + "\n"
            + new string('=', 36) + " FRENCH " + new string('=', 36) + "\n"
            + "2      verbs" + Spaces(50) + "1      1\n"
            + "\n"
            + "Total practice time: 1 hour, 7 minutes\n"
            + Prompt,
            MenuOutput);
    }

    [Fact]
    public void RunMenu_FileWithoutId_WritesIdFromRandom()
    {
        WriteConfig();
        AddRawFile("animals.txt", "cat\tchat\n");
        _random.WithId("a1b2c3d4");
        var app = StartApp();
        _terminal.Press(Keys.Escape);

        app.RunMenu();

        Assert.Equal("# vocabdrill-id: a1b2c3d4\ncat\tchat\n", File.ReadAllText(ContentPath("animals.txt")));
    }

    [Fact]
    public void RunMenu_WindowNarrowerThan80_ShowsNarrowWindowAboveWelcome()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Width = 79;
        var app = StartApp();
        _terminal.Press(Keys.Escape);

        app.RunMenu();

        Assert.StartsWith("Please widen the window to at least 80 columns.\n" + Welcome + "\n", MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_Window80Wide_ShowsWelcomeFirst()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Width = 80;
        var app = StartApp();
        _terminal.Press(Keys.Escape);

        app.RunMenu();

        Assert.StartsWith(Welcome + "\n", MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_ThemeInvalidNarrowWindowAndVoiceUnavailable_ShowsMessagesInStartupOrder()
    {
        WriteTheme("Ocean", "{}");
        WriteConfig(theme: "Ocean", voice: "Amélie");
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Width = 79;
        var app = StartApp();
        _terminal.Press(Keys.Escape);

        app.RunMenu();

        Assert.StartsWith(
            "Theme file Ocean.json is invalid. Using Dark.\n"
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
        _terminal.Type(input).Press(Keys.Enter, Keys.Escape);

        app.RunMenu();

        Assert.EndsWith(Prompt + input + "\nFile not found.\n" + Prompt, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_NoMatchingFile_DoesNotRedrawMenu()
    {
        WriteConfig();
        AddSelectionExampleFiles();
        var app = StartApp();
        _terminal.Type("drinks").Press(Keys.Enter, Keys.Escape);

        app.RunMenu();

        Assert.Equal(1, Occurrences(MenuOutput, Welcome));
    }

    [Fact]
    public void RunMenu_SeveralFilesWithName_PrintsDuplicateNamesThenPromptAgain()
    {
        WriteConfig();
        AddSelectionExampleFiles();
        var app = StartApp();
        _terminal.Type("irregular").Press(Keys.Enter, Keys.Escape);

        app.RunMenu();

        Assert.EndsWith(
            Prompt + "irregular\nSeveral files are named \"irregular\": 3, 4. Enter the file number.\n" + Prompt,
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
        _terminal.Type(input).Press(Keys.Enter, Keys.Escape, Keys.Escape);

        app.RunMenu();

        Assert.Contains(Prompt + input + "\nEnter repetitions per word (7): ", MenuOutput, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(UnusableFiles))]
    public void RunMenu_UnusableFileSelected_PrintsReadingMessageThenPromptAgain(byte[] content, string message)
    {
        WriteConfig();
        AddRawFile("animals.txt", content);
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape);

        app.RunMenu();

        Assert.EndsWith(Prompt + "1\n" + message + "\n" + Prompt, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RunMenu_UnreadableFileSelected_PrintsPermissionDeniedThenPromptAgain()
    {
        WriteConfig();
        _folder.CreateFolder("content");
        _folder.CreateUnreadableFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "content/animals.txt");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape);

        app.RunMenu();

        Assert.EndsWith(
            Prompt + "1\nCannot read the file: permission denied.\n" + Prompt,
            MenuOutput,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_FileDeletedAfterMenuShown_PrintsFileNotFoundThenPromptAgain()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal
            .Do(() => File.Delete(ContentPath("animals.txt")))
            .Type("1").Press(Keys.Enter, Keys.Escape);

        app.RunMenu();

        Assert.EndsWith(Prompt + "1\nFile not found.\n" + Prompt, MenuOutput, StringComparison.Ordinal);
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
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter).Type(repetitions).Press(Keys.Enter, Keys.Escape, Keys.Escape);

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
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape, Keys.Escape);

        app.RunMenu();

        Assert.EndsWith(Prompt + "1\nEnter repetitions per word (5): \n" + Prompt, MenuOutput, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EscAtRepetitionsPrompt_DoesNotRedrawMenu()
    {
        WriteConfig();
        AddFile("animals.txt", "7f3a9c2e", "cat\tchat");
        var app = StartApp();
        _terminal.Type("1").Press(Keys.Enter, Keys.Escape, Keys.Escape);

        app.RunMenu();

        Assert.Equal(1, Occurrences(MenuOutput, Welcome));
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
        };

    private App StartApp()
    {
        var app = new App(
            _folder.Path,
            _terminal,
            FakeProcessRunner.Succeeding(Voices),
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 28, 9, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc),
            _random,
            "truecolor");
        Assert.True(app.Start());
        _startLength = _terminal.Output.Length;
        return app;
    }

    private void WriteConfig(int repetitions = 5, int completionsForSuccess = 3, string theme = "Dark", string voice = "Thomas")
    {
        _folder.CreateFolder("configuration");
        _folder.CreateFile(
            "{\n" +
            $"  \"WordRepetitionsAmount\": {repetitions},\n" +
            $"  \"FileCompletionsForSuccess\": {completionsForSuccess},\n" +
            $"  \"Theme\": \"{theme}\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            $"  \"Voice\": \"{voice}\"\n" +
            "}\n",
            "configuration/config.json");
    }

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

    private void AddSelectionExampleFiles()
    {
        AddFile("12.txt", "10000001", "twelve\tdouze");
        AddFile("food.txt", "10000002", "bread\tpain");
        AddFile("French/irregular.txt", "10000003", "to be\têtre");
        AddFile("Spanish/irregular.txt", "10000004", "to have\tavoir");
    }

    private void AddFile(string relativePath, string id, params string[] exercises) =>
        AddRawFile(relativePath, $"# vocabdrill-id: {id}\n" + string.Concat(exercises.Select(line => line + "\n")));

    private void AddRawFile(string relativePath, string content) =>
        AddRawFile(relativePath, System.Text.Encoding.UTF8.GetBytes(content));

    private void AddRawFile(string relativePath, byte[] content)
    {
        var path = ContentPath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
    }

    private string ContentPath(string relativePath) => Path.Combine(_folder.Path, "content", relativePath);

    private static string Spaces(int count) => new(' ', count);

    private static int Occurrences(string text, string value) =>
        (text.Length - text.Replace(value, string.Empty, StringComparison.Ordinal).Length) / value.Length;
}
