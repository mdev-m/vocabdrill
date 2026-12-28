using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;
using static VocabDrill.Tests.Support.AppScreens;

namespace VocabDrill.Tests;

public sealed class AppStartupTests : IDisposable
{
    private const string ConfigPath = "configuration/config.json";

    private const string ConfigQuestion = "The config file is invalid. Would you like to restore the default? (y/n) ";

    private const string ConfigExit =
        "Fix configuration/config.json or restore the default to start vocabdrill. Press Enter to exit.";

    private const string DarkTrueColor = "\u001b[48;2;30;30;30m\u001b[38;2;255;255;255m";

    private const string NordTrueColor = "\u001b[48;2;46;52;64m\u001b[38;2;236;239;244m";

    private const string DefaultContent =
        "{\n" +
        "  \"WordRepetitionsAmount\": 5,\n" +
        "  \"FileCompletionsForSuccess\": 3,\n" +
        "  \"Theme\": \"Dark\",\n" +
        "  \"TargetLanguage\": \"en_US\",\n" +
        "  \"Voice\": \"\",\n" +
        "  \"AutoPlay\": false,\n" +
        "  \"PlayAtStart\": true,\n" +
        "  \"DisplayVocabularyOnStart\": true,\n" +
        "  \"AutoTips\": false,\n" +
        "  \"Mode\": \"Smart\",\n" +
        "  \"SessionWordsAmount\": 20,\n" +
        "  \"SuccessRateForSuccess\": 80,\n" +
        "  \"RepetitionsForSuccess\": 3\n" +
        "}\n";

    private const string NordContent =
        "{\n" +
        "  \"Background\": \"#2E3440\",\n" +
        "  \"Text\": \"#ECEFF4\",\n" +
        "  \"Success\": \"#A3BE8C\",\n" +
        "  \"Error\": \"#BF616A\",\n" +
        "  \"Notes\": \"#EBCB8B\"\n" +
        "}\n";

    private const string Voices =
        "Albert              en_US    # Hello! My name is Albert.\n" +
        "Thomas              fr_FR    # Bonjour, je m’appelle Thomas.\n" +
        "Jacques             fr_FR    # Bonjour, je m’appelle Jacques.\n";

    private const string EnglishVoices =
        "Albert              en_US    # Hello! My name is Albert.\n" +
        "Bad News            en_US    # Hello! My name is Bad News.\n";

    private static readonly Config NordFrenchThomasConfig = ExpectedConfig.Default with
    {
        WordRepetitionsAmount = 7,
        FileCompletionsForSuccess = 2,
        Theme = "Nord",
        TargetLanguage = "fr_FR",
        Voice = "Thomas",
    };

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Start_ValidConfig_ReturnsTrue()
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var app = CreateApp(new ScriptedTerminal());

        var started = app.Start();

        Assert.True(started);
    }

    [Fact]
    public void Start_ValidConfig_ExposesLoadedConfig()
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.Equal(NordFrenchThomasConfig, app.Config);
    }

    [Fact]
    public void Start_BuiltInTheme_ExposesBuiltInColors()
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.Equal(new ThemeLoad(new Theme("#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B"), false), app.Theme);
    }

    [Theory]
    [InlineData("Light.json")]
    [InlineData("Blue.json")]
    [InlineData("SolarizedDark.json")]
    [InlineData("Nord.json")]
    [InlineData("Gruvbox.json")]
    [InlineData("Dracula.json")]
    [InlineData("Monokai.json")]
    [InlineData("Latte.json")]
    [InlineData("Paper.json")]
    public void Start_DarkThemeWithThemesFolderMissing_CreatesOtherBuiltInThemeFile(string fileName)
    {
        WriteConfig("Dark", "fr_FR", "Thomas");
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.True(File.Exists(PathOf("configuration/themes/" + fileName)));
    }

    [Fact]
    public void Start_DarkThemeWithInvalidNordFile_RewritesNordFileWithBuiltInColors()
    {
        WriteConfig("Dark", "fr_FR", "Thomas");
        WriteTheme("Nord", "not json");
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.Equal(Encoding.UTF8.GetBytes(NordContent), File.ReadAllBytes(PathOf("configuration/themes/Nord.json")));
    }

    [Fact]
    public void Start_CustomThemeValid_CreatesMissingBuiltInThemeFile()
    {
        WriteConfig("Ocean", "fr_FR", "Thomas");
        WriteTheme("Ocean", "{\"Background\": \"#0A1B2C\", \"Text\": \"#E0F0FF\", \"Success\": \"#00FF00\", \"Error\": \"#FF0000\"}");
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.True(File.Exists(PathOf("configuration/themes/Paper.json")));
    }

    [Fact]
    public void Start_VoiceListedInDifferentCase_ExposesListedVoiceName()
    {
        WriteConfig("Nord", "fr_FR", "thomas");
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.Equal(new VoiceResolution.Available("Thomas"), app.Voice);
    }

    [Fact]
    public void Start_EmptyVoice_ExposesFirstVoiceOfTargetLanguage()
    {
        WriteConfig("Nord", "fr_FR", "");
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.Equal(new VoiceResolution.Available("Thomas"), app.Voice);
    }

    [Fact]
    public void Start_Always_ListsVoicesWithSay()
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var processes = FakeProcessRunner.Succeeding(Voices);
        var app = CreateApp(new ScriptedTerminal(), processes);

        app.Start();

        var call = Assert.Single(processes.RunCalls);
        Assert.Equal("/usr/bin/say", call.FileName);
        Assert.Equal(["-v", "?"], call.Arguments);
    }

    [Fact]
    public void Start_TrueColorTerminal_FillsScreenWithThemeColors()
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var terminal = new ScriptedTerminal();
        var app = CreateApp(terminal, trueColor: true);

        app.Start();

        Assert.Equal(NordTrueColor + ClearScreen, terminal.Output);
    }

    [Fact]
    public void Start_NoTrueColor_FillsScreenWith256Colors()
    {
        WriteConfig("Dark", "en_US", "");
        var terminal = new ScriptedTerminal();
        var app = CreateApp(terminal, trueColor: false);

        app.Start();

        Assert.Equal("\u001b[48;5;234m\u001b[38;5;231m" + ClearScreen, terminal.Output);
    }

    [Fact]
    public void Start_ConfigMissingAndYes_AsksPlainQuestionBeforeFillingScreen()
    {
        var terminal = new ScriptedTerminal(Keys.Char('y'));
        var app = CreateApp(terminal);

        app.Start();

        Assert.Equal(ConfigQuestion + "y\n" + DarkTrueColor + ClearScreen, terminal.Output);
    }

    [Theory]
    [MemberData(nameof(InvalidConfigs))]
    public void Start_ConfigInvalidAndYes_ReturnsTrue(string? content)
    {
        WriteRawConfig(content);
        var app = CreateApp(new ScriptedTerminal(Keys.Char('y')));

        var started = app.Start();

        Assert.True(started);
    }

    [Theory]
    [MemberData(nameof(InvalidConfigs))]
    public void Start_ConfigInvalidAndYes_ExposesDefaultConfig(string? content)
    {
        WriteRawConfig(content);
        var app = CreateApp(new ScriptedTerminal(Keys.Char('y')));

        app.Start();

        Assert.Equal(ExpectedConfig.Default, app.Config);
    }

    [Theory]
    [MemberData(nameof(InvalidConfigs))]
    public void Start_ConfigInvalidAndYes_WritesDefaultConfigBytes(string? content)
    {
        WriteRawConfig(content);
        var app = CreateApp(new ScriptedTerminal(Keys.Char('y')));

        app.Start();

        Assert.Equal(Encoding.UTF8.GetBytes(DefaultContent), File.ReadAllBytes(PathOf(ConfigPath)));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Start_ConfigInvalidInReadOnlyFolderAndYes_ReturnsTrue()
    {
        WriteReadOnlyRawConfig("not json");
        var app = CreateApp(new ScriptedTerminal(Keys.Char('y')));

        var started = app.Start();

        Assert.True(started);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Start_ConfigInvalidInReadOnlyFolderAndYes_ExposesDefaultConfig()
    {
        WriteReadOnlyRawConfig("not json");
        var app = CreateApp(new ScriptedTerminal(Keys.Char('y')));

        app.Start();

        Assert.Equal(ExpectedConfig.Default, app.Config);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Start_ConfigInvalidInReadOnlyFolderAndYes_LeavesFileUnchanged()
    {
        WriteReadOnlyRawConfig("not json");
        var app = CreateApp(new ScriptedTerminal(Keys.Char('y')));

        app.Start();

        Assert.Equal(Encoding.UTF8.GetBytes("not json"), File.ReadAllBytes(PathOf(ConfigPath)));
    }

    [Fact]
    public void Start_ConfigInvalidOtherKeysThenUpperY_RestoresDefault()
    {
        WriteRawConfig("not json");
        var terminal = new ScriptedTerminal(Keys.Char('x'), Keys.Enter, Keys.Escape, Keys.Char('Y'));
        var app = CreateApp(terminal);

        var started = app.Start();

        Assert.True(started);
        Assert.Equal(Encoding.UTF8.GetBytes(DefaultContent), File.ReadAllBytes(PathOf(ConfigPath)));
    }

    [Fact]
    public void Start_ConfigInvalidAndNo_ReturnsFalse()
    {
        WriteRawConfig("not json");
        var app = CreateApp(new ScriptedTerminal(Keys.Char('n'), Keys.Enter));

        var started = app.Start();

        Assert.False(started);
    }

    [Fact]
    public void Start_ConfigInvalidAndNo_PrintsExitMessageAfterAnswer()
    {
        WriteRawConfig("not json");
        var terminal = new ScriptedTerminal(Keys.Char('n'), Keys.Enter);
        var app = CreateApp(terminal);

        app.Start();

        Assert.Equal(ConfigQuestion + "n\n" + ConfigExit, terminal.Output);
    }

    [Fact]
    public void Start_ConfigInvalidAndNo_WritesNoColors()
    {
        WriteRawConfig("not json");
        var terminal = new ScriptedTerminal(Keys.Char('N'), Keys.Enter);
        var app = CreateApp(terminal);

        app.Start();

        Assert.DoesNotContain("\u001b", terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Start_ConfigInvalidAndNo_IgnoresKeysUntilEnter()
    {
        WriteRawConfig("not json");
        var terminal = new ScriptedTerminal(Keys.Char('n'), Keys.Char('y'), Keys.Char(' '), Keys.Escape, Keys.Enter);
        var app = CreateApp(terminal);

        var started = app.Start();

        Assert.False(started);
        Assert.Equal(0, terminal.RemainingKeys);
    }

    [Fact]
    public void Start_ConfigInvalidAndNo_LeavesConfigUnchanged()
    {
        WriteRawConfig("not json");
        var app = CreateApp(new ScriptedTerminal(Keys.Char('n'), Keys.Enter));

        app.Start();

        Assert.Equal(Encoding.UTF8.GetBytes("not json"), File.ReadAllBytes(PathOf(ConfigPath)));
    }

    [Fact]
    public void Start_ConfigMissingAndNo_CreatesNoConfig()
    {
        var app = CreateApp(new ScriptedTerminal(Keys.Char('n'), Keys.Enter));

        app.Start();

        Assert.False(File.Exists(PathOf(ConfigPath)));
    }

    [Fact]
    public void Start_ConfigInvalidAndNo_DoesNotListVoices()
    {
        WriteRawConfig("not json");
        var processes = FakeProcessRunner.Succeeding(Voices);
        var app = CreateApp(new ScriptedTerminal(Keys.Char('n'), Keys.Enter), processes);

        app.Start();

        Assert.Empty(processes.RunCalls);
    }

    [Fact]
    public void Start_CustomThemeValid_FillsScreenWithItsColors()
    {
        WriteTheme("Ocean", "{\"Background\": \"#0A1B2C\", \"Text\": \"#e0f0ff\", \"Success\": \"#00FF00\", \"Error\": \"#FF0000\"}");
        WriteConfig("Ocean", "fr_FR", "Thomas");
        var terminal = new ScriptedTerminal();
        var app = CreateApp(terminal);

        app.Start();

        Assert.Equal("\u001b[48;2;10;27;44m\u001b[38;2;224;240;255m" + ClearScreen, terminal.Output);
    }

    [Fact]
    public void Start_CustomThemeInvalid_ExposesHardCodedDark()
    {
        WriteTheme("Ocean", "{}");
        WriteConfig("Ocean", "fr_FR", "Thomas");
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.Equal(new ThemeLoad(new Theme("#1E1E1E", "#FFFFFF", "#4EC94E", "#F14C4C", "#FFD700"), true), app.Theme);
    }

    [Fact]
    public void Start_CustomThemeInvalid_FillsScreenWithDarkColors()
    {
        WriteTheme("Ocean", "{}");
        WriteConfig("Ocean", "fr_FR", "Thomas");
        var terminal = new ScriptedTerminal();
        var app = CreateApp(terminal);

        app.Start();

        Assert.Equal(DarkTrueColor + ClearScreen, terminal.Output);
    }

    [Fact]
    public void RunMenu_CustomThemeInvalid_ShowsThemeInvalidAboveWelcome()
    {
        WriteTheme("Ocean", "{}");
        WriteConfig("Ocean", "fr_FR", "Thomas");
        var terminal = new ScriptedTerminal();
        var app = CreateApp(terminal);

        var output = MenuOutputAfterStart(app, terminal);

        Assert.StartsWith(MenuClear + "Theme file Ocean.json is invalid. Using Dark.\n" + Welcome + "\n", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(79, 24, "\u001b[8;24;80t")]
    [InlineData(40, 50, "\u001b[8;50;80t")]
    public void Start_WindowNarrowerThan80_RequestsResizeAfterFillingScreen(int width, int height, string resize)
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var terminal = new ScriptedTerminal { Width = width, Height = height };
        var app = CreateApp(terminal);

        app.Start();

        Assert.Equal(NordTrueColor + ClearScreen + resize, terminal.Output);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(120)]
    public void Start_WindowAtLeast80_RequestsNoResize(int width)
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var terminal = new ScriptedTerminal { Width = width, Height = 30 };
        var app = CreateApp(terminal);

        app.Start();

        Assert.Equal(NordTrueColor + ClearScreen, terminal.Output);
    }

    [Fact]
    public void Start_VoiceNotListed_ExposesUnavailableVoice()
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var app = CreateApp(new ScriptedTerminal(), FakeProcessRunner.Succeeding(EnglishVoices));

        app.Start();

        Assert.Equal(new VoiceResolution.Unavailable("Thomas"), app.Voice);
    }

    [Fact]
    public void RunMenu_VoiceNotListed_ShowsVoiceUnavailableForVoiceAboveWelcome()
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var terminal = new ScriptedTerminal();
        var app = CreateApp(terminal, FakeProcessRunner.Succeeding(EnglishVoices));

        var output = MenuOutputAfterStart(app, terminal);

        Assert.StartsWith(MenuClear + "Voice is unavailable: no voice found for Thomas.\n" + Welcome + "\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_EmptyVoiceAndNoVoiceForLanguage_ShowsVoiceUnavailableForTargetLanguageAboveWelcome()
    {
        WriteConfig("Nord", "fr_FR", "");
        var terminal = new ScriptedTerminal();
        var app = CreateApp(terminal, FakeProcessRunner.Succeeding(EnglishVoices));

        var output = MenuOutputAfterStart(app, terminal);

        Assert.StartsWith(MenuClear + "Voice is unavailable: no voice found for fr_FR.\n" + Welcome + "\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void RunMenu_SayFails_ShowsVoiceUnavailableAboveWelcome()
    {
        WriteConfig("Nord", "fr_FR", "Thomas");
        var terminal = new ScriptedTerminal();
        var app = CreateApp(terminal, FakeProcessRunner.Failing(Voices));

        var output = MenuOutputAfterStart(app, terminal);

        Assert.StartsWith(MenuClear + "Voice is unavailable: no voice found for Thomas.\n" + Welcome + "\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Start_ConfigWithoutOptionalFields_AppendsOptionalFieldsToFile()
    {
        WriteConfig("Nord", "fr_FR", "Amélie (French (Canada))");
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"Theme\": \"Nord\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"Amélie (French (Canada))\",\n" +
                "  \"AutoPlay\": false,\n" +
                "  \"PlayAtStart\": true,\n" +
                "  \"DisplayVocabularyOnStart\": true,\n" +
                "  \"AutoTips\": false,\n" +
                "  \"Mode\": \"Smart\",\n" +
                "  \"SessionWordsAmount\": 20,\n" +
                "  \"SuccessRateForSuccess\": 80,\n" +
                "  \"RepetitionsForSuccess\": 3\n" +
                "}\n"),
            File.ReadAllBytes(PathOf(ConfigPath)));
    }

    [Fact]
    public void Start_CompleteConfigInOwnFormatting_LeavesBytesUnchanged()
    {
        const string content =
            "{\"Voice\":\"Thomas\",\"WordRepetitionsAmount\":7,\"FileCompletionsForSuccess\":2,\r\n" +
            "\"Theme\":\"Nord\",\"TargetLanguage\":\"fr_FR\",\"Note\":\"chat 😺 été\",\"AutoPlay\":true,\"PlayAtStart\":false,\"DisplayVocabularyOnStart\":false,\"AutoTips\":true,\"Mode\":\"Both\",\"SessionWordsAmount\":35,\"SuccessRateForSuccess\":65,\"RepetitionsForSuccess\":7}";
        WriteRawConfig(content);
        var app = CreateApp(new ScriptedTerminal());

        app.Start();

        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(PathOf(ConfigPath)));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Start_ConfigWithoutOptionalFieldsInReadOnlyFolder_ExposesUserValues()
    {
        WriteReadOnlyRawConfig(ConfigText("Nord", "fr_FR", "Thomas"));
        var app = CreateApp(new ScriptedTerminal());

        var started = app.Start();

        Assert.True(started);
        Assert.Equal(NordFrenchThomasConfig, app.Config);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Start_ConfigWithoutOptionalFieldsInReadOnlyFolder_PrintsOnlyScreenFill()
    {
        WriteReadOnlyRawConfig(ConfigText("Nord", "fr_FR", "Thomas"));
        var terminal = new ScriptedTerminal();
        var app = CreateApp(terminal);

        app.Start();

        Assert.Equal(NordTrueColor + ClearScreen, terminal.Output);
    }

    public static TheoryData<string?> InvalidConfigs() =>
        new(null, "not json", "{\"WordRepetitionsAmount\": 0, \"FileCompletionsForSuccess\": 3, \"Theme\": \"Dark\", \"TargetLanguage\": \"en_US\", \"Voice\": \"\"}");

    private App CreateApp(ScriptedTerminal terminal, FakeProcessRunner? processes = null, bool trueColor = true) =>
        new(
            _folder.Path,
            terminal,
            new SayEngine(processes ?? FakeProcessRunner.Succeeding(Voices), new CurrentSound()),
            new FakeAudioPlayer(),
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 28, 9, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc),
            new ScriptedRandom(1),
            trueColor);

    private static string MenuOutputAfterStart(App app, ScriptedTerminal terminal)
    {
        Assert.True(app.Start());
        var startLength = terminal.Output.Length;
        terminal.QuitMenu();
        app.RunMenu();
        return terminal.Output[startLength..];
    }

    private void WriteConfig(string theme, string targetLanguage, string voice) =>
        WriteRawConfig(ConfigText(theme, targetLanguage, voice));

    private static string ConfigText(string theme, string targetLanguage, string voice) =>
        "{\n" +
        "  \"WordRepetitionsAmount\": 7,\n" +
        "  \"FileCompletionsForSuccess\": 2,\n" +
        $"  \"Theme\": \"{theme}\",\n" +
        $"  \"TargetLanguage\": \"{targetLanguage}\",\n" +
        $"  \"Voice\": \"{voice}\"\n" +
        "}\n";

    private void WriteRawConfig(string? content)
    {
        if (content is null)
        {
            return;
        }

        _folder.CreateFolder("configuration");
        _folder.CreateFile(content, ConfigPath);
    }

    [UnsupportedOSPlatform("windows")]
    private void WriteReadOnlyRawConfig(string content)
    {
        WriteRawConfig(content);
        _folder.MakeFileReadOnly(ConfigPath);
        _folder.MakeFolderReadOnly(PathOf("configuration"));
    }

    private void WriteTheme(string name, string content)
    {
        _folder.CreateFolder("configuration/themes");
        _folder.CreateFile(content, $"configuration/themes/{name}.json");
    }

    private string PathOf(string relativePath) => Path.Combine(_folder.Path, relativePath);
}
