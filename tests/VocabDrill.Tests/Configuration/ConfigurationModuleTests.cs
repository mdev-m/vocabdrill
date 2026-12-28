using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class ConfigurationModuleTests : IDisposable
{
    private const string ConfigFolderName = "configuration";

    private const string ConfigFileName = "configuration/config.json";

    private const string ThemesFolderName = "configuration/themes";

    private const string TemporaryFileName = "configuration/.config.json.vocabdrill-tmp";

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

    private const string OneZeroZeroContent =
        "{\n" +
        "  \"WordRepetitionsAmount\": 5,\n" +
        "  \"FileCompletionsForSuccess\": 3,\n" +
        "  \"Theme\": \"Dark\",\n" +
        "  \"TargetLanguage\": \"fr_FR\",\n" +
        "  \"Voice\": \"Amélie (French (Canada))\"\n" +
        "}\n";

    private const string CompletedContent =
        "{\n" +
        "  \"WordRepetitionsAmount\": 5,\n" +
        "  \"FileCompletionsForSuccess\": 3,\n" +
        "  \"Theme\": \"Dark\",\n" +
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
        "}\n";

    private const string NestedUnknownFieldsContent =
        "{\n" +
        "  \"WordRepetitionsAmount\": 5,\n" +
        "  \"Notes\": { \"cat\": \"chat\", \"seasons\": [\"été\", \"hiver\"] },\n" +
        "  \"FileCompletionsForSuccess\": 3,\n" +
        "  \"Theme\": \"Dark\",\n" +
        "  \"TargetLanguage\": \"fr_FR\",\n" +
        "  \"Tags\": [\"chat\", 1, { \"summer\": \"été\" }, []],\n" +
        "  \"Voice\": \"\"\n" +
        "}\n";

    private static readonly byte[] DefaultBytes = Encoding.UTF8.GetBytes(DefaultContent);

    private static readonly (string Name, string Value)[] ValidFields =
    [
        ("WordRepetitionsAmount", "5"),
        ("FileCompletionsForSuccess", "3"),
        ("Theme", "\"Dark\""),
        ("TargetLanguage", "\"en_US\""),
        ("Voice", "\"\""),
        ("AutoPlay", "false"),
        ("PlayAtStart", "false"),
        ("DisplayVocabularyOnStart", "false"),
        ("AutoTips", "false"),
        ("Mode", "\"Both\""),
        ("SessionWordsAmount", "35"),
        ("SuccessRateForSuccess", "65"),
        ("RepetitionsForSuccess", "7"),
    ];

    private static readonly Config ValidFieldsConfig = ExpectedConfig.Default with
    {
        PlayAtStart = false,
        DisplayVocabularyOnStart = false,
        Mode = AppMode.Both,
        SessionWordsAmount = 35,
        SuccessRateForSuccess = 65,
        RepetitionsForSuccess = 7,
    };

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Load_DefaultContent_ReturnsDefaultConfig()
    {
        WriteConfig(DefaultContent);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Fact]
    public void Load_DefaultContentWithBom_ReturnsDefaultConfig()
    {
        _folder.CreateFolder(ConfigFolderName);
        _folder.CreateFileWithBom(DefaultContent, ConfigFileName);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Fact]
    public void Load_DefaultContentWithCrlf_ReturnsDefaultConfig()
    {
        WriteConfig(DefaultContent.Replace("\n", "\r\n", StringComparison.Ordinal));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Load_WordRepetitionsAmountAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("WordRepetitionsAmount", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { WordRepetitionsAmount = value }, result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Load_FileCompletionsForSuccessAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("FileCompletionsForSuccess", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { FileCompletionsForSuccess = value }, result);
    }

    [Theory]
    [InlineData("WordRepetitionsAmount", "0")]
    [InlineData("WordRepetitionsAmount", "100")]
    [InlineData("WordRepetitionsAmount", "-1")]
    [InlineData("WordRepetitionsAmount", "10000000000")]
    [InlineData("FileCompletionsForSuccess", "0")]
    [InlineData("FileCompletionsForSuccess", "100")]
    [InlineData("FileCompletionsForSuccess", "-1")]
    [InlineData("FileCompletionsForSuccess", "10000000000")]
    [InlineData("SessionWordsAmount", "0")]
    [InlineData("SessionWordsAmount", "1000")]
    [InlineData("SessionWordsAmount", "-1")]
    [InlineData("SessionWordsAmount", "10000000000")]
    [InlineData("SuccessRateForSuccess", "-1")]
    [InlineData("SuccessRateForSuccess", "101")]
    [InlineData("SuccessRateForSuccess", "10000000000")]
    [InlineData("RepetitionsForSuccess", "-1")]
    [InlineData("RepetitionsForSuccess", "100")]
    [InlineData("RepetitionsForSuccess", "10000000000")]
    public void Load_IntegerOutOfRange_ReturnsNull(string field, string value)
    {
        WriteConfig(ConfigJsonWith(field, value));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("WordRepetitionsAmount", "5.0")]
    [InlineData("WordRepetitionsAmount", "\"5\"")]
    [InlineData("WordRepetitionsAmount", "null")]
    [InlineData("WordRepetitionsAmount", "5e0")]
    [InlineData("WordRepetitionsAmount", "1E1")]
    [InlineData("FileCompletionsForSuccess", "3.0")]
    [InlineData("FileCompletionsForSuccess", "\"3\"")]
    [InlineData("FileCompletionsForSuccess", "null")]
    [InlineData("FileCompletionsForSuccess", "5e0")]
    [InlineData("FileCompletionsForSuccess", "1E1")]
    [InlineData("Theme", "1")]
    [InlineData("Theme", "null")]
    [InlineData("TargetLanguage", "1")]
    [InlineData("TargetLanguage", "null")]
    [InlineData("Voice", "1")]
    [InlineData("Voice", "null")]
    [InlineData("Voice", "[]")]
    [InlineData("SessionWordsAmount", "20.0")]
    [InlineData("SessionWordsAmount", "\"20\"")]
    [InlineData("SessionWordsAmount", "null")]
    [InlineData("SessionWordsAmount", "2e1")]
    [InlineData("SessionWordsAmount", "true")]
    [InlineData("SuccessRateForSuccess", "80.0")]
    [InlineData("SuccessRateForSuccess", "\"80\"")]
    [InlineData("SuccessRateForSuccess", "null")]
    [InlineData("SuccessRateForSuccess", "8e1")]
    [InlineData("SuccessRateForSuccess", "true")]
    [InlineData("RepetitionsForSuccess", "3.0")]
    [InlineData("RepetitionsForSuccess", "\"3\"")]
    [InlineData("RepetitionsForSuccess", "null")]
    [InlineData("RepetitionsForSuccess", "3e0")]
    [InlineData("RepetitionsForSuccess", "true")]
    public void Load_FieldOfWrongType_ReturnsNull(string field, string value)
    {
        WriteConfig(ConfigJsonWith(field, value));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("WordRepetitionsAmount")]
    [InlineData("FileCompletionsForSuccess")]
    [InlineData("Theme")]
    [InlineData("TargetLanguage")]
    [InlineData("Voice")]
    public void Load_MissingField_ReturnsNull(string field)
    {
        WriteConfig(ConfigJsonWith(field, null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_ExtraField_ReturnsDefaultConfig()
    {
        WriteConfig(
            "{ \"WordRepetitionsAmount\": 5, \"FileCompletionsForSuccess\": 3, \"Theme\": \"Dark\", " +
            "\"TargetLanguage\": \"en_US\", \"Voice\": \"\", \"Foo\": 1 }");

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    [InlineData("Blue")]
    [InlineData("SolarizedDark")]
    [InlineData("Nord")]
    [InlineData("Gruvbox")]
    [InlineData("Dracula")]
    [InlineData("Monokai")]
    [InlineData("Latte")]
    [InlineData("Paper")]
    public void Load_BuiltInThemeWithoutThemeFile_ReturnsConfigWithTheme(string theme)
    {
        WriteConfig(ConfigJsonWith("Theme", $"\"{theme}\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { Theme = theme }, result);
    }

    [Fact]
    public void Load_CustomThemeWithoutThemeFile_ReturnsNull()
    {
        _folder.CreateFolder(ThemesFolderName);
        WriteConfig(ConfigJsonWith("Theme", "\"Custom\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_CustomThemeWithoutThemesFolder_ReturnsNull()
    {
        WriteConfig(ConfigJsonWith("Theme", "\"Custom\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_CustomThemeWithThemeFile_ReturnsConfigWithTheme()
    {
        _folder.CreateFolder(ThemesFolderName);
        _folder.CreateFile("not json", ThemesFolderName + "/Custom.json");
        WriteConfig(ConfigJsonWith("Theme", "\"Custom\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { Theme = "Custom" }, result);
    }

    [Fact]
    public void Load_CustomThemeFileIsFolder_ReturnsNull()
    {
        _folder.CreateFolder(ThemesFolderName + "/Custom.json");
        WriteConfig(ConfigJsonWith("Theme", "\"Custom\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_CustomThemeInUnreadableThemesFolder_ReturnsNull()
    {
        var themesFolder = _folder.CreateFolder(ThemesFolderName);
        _folder.CreateFile("not json", ThemesFolderName + "/Custom.json");
        WriteConfig(ConfigJsonWith("Theme", "\"Custom\""));
        _folder.MakeFolderUnreadable(themesFolder);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_CustomThemeInWrongCase_ReturnsNull()
    {
        _folder.CreateFolder(ThemesFolderName);
        _folder.CreateFile("not json", ThemesFolderName + "/Custom.json");
        WriteConfig(ConfigJsonWith("Theme", "\"custom\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_BuiltInThemeInWrongCase_ReturnsNull()
    {
        _folder.CreateFolder(ThemesFolderName);
        _folder.CreateFile("not json", ThemesFolderName + "/Dark.json");
        WriteConfig(ConfigJsonWith("Theme", "\"dark\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_ThemeNameWithSlash_ReturnsNull()
    {
        _folder.CreateFolder(ThemesFolderName + "/a");
        _folder.CreateFile("not json", ThemesFolderName + "/a/b.json");
        WriteConfig(ConfigJsonWith("Theme", "\"a/b\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_EmptyThemeName_ReturnsNull()
    {
        _folder.CreateFolder(ThemesFolderName);
        _folder.CreateFile("not json", ThemesFolderName + "/.json");
        WriteConfig(ConfigJsonWith("Theme", "\"\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_TargetLanguageFrench_ReturnsConfigWithTargetLanguage()
    {
        WriteConfig(ConfigJsonWith("TargetLanguage", "\"fr_FR\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { TargetLanguage = "fr_FR" }, result);
    }

    [Theory]
    [InlineData("french")]
    [InlineData("fr_fr")]
    [InlineData("FR_FR")]
    [InlineData("fr-FR")]
    [InlineData("fr_FRA")]
    [InlineData("")]
    [InlineData(" fr_FR")]
    [InlineData("fé_FR")]
    public void Load_TargetLanguageNotMatchingPattern_ReturnsNull(string language)
    {
        WriteConfig(ConfigJsonWith("TargetLanguage", $"\"{language}\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("Thomas")]
    [InlineData("Amélie")]
    public void Load_VoiceName_ReturnsConfigWithVoice(string voice)
    {
        WriteConfig(ConfigJsonWith("Voice", $"\"{voice}\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { Voice = voice }, result);
    }

    [Fact]
    public void Load_AutoPlayTrue_ReturnsConfigWithAutoPlayTrue()
    {
        WriteConfig(ConfigJsonWith("AutoPlay", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { AutoPlay = true }, result);
    }

    [Fact]
    public void Load_PlayAtStartTrue_ReturnsConfigWithPlayAtStartTrue()
    {
        WriteConfig(ConfigJsonWith("PlayAtStart", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { PlayAtStart = true }, result);
    }

    [Fact]
    public void Load_DisplayVocabularyOnStartTrue_ReturnsConfigWithDisplayVocabularyOnStartTrue()
    {
        WriteConfig(ConfigJsonWith("DisplayVocabularyOnStart", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { DisplayVocabularyOnStart = true }, result);
    }

    [Fact]
    public void Load_AutoTipsTrue_ReturnsConfigWithAutoTipsTrue()
    {
        WriteConfig(ConfigJsonWith("AutoTips", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { AutoTips = true }, result);
    }

    [Theory]
    [InlineData("AutoPlay")]
    [InlineData("DisplayVocabularyOnStart")]
    [InlineData("AutoTips")]
    public void Load_BooleanFieldFalse_ReturnsConfigWithFieldFalse(string field)
    {
        WriteConfig(ConfigJsonWith(field, "false"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig, result);
    }

    [Theory]
    [InlineData("AutoPlay")]
    [InlineData("AutoTips")]
    public void Load_MissingBooleanFieldWithFalseDefault_ReturnsConfigWithFieldFalse(string field)
    {
        WriteConfig(ConfigJsonWith(field, null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig, result);
    }

    [Fact]
    public void Load_MissingPlayAtStart_ReturnsConfigWithPlayAtStartTrue()
    {
        WriteConfig(ConfigJsonWith("PlayAtStart", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { PlayAtStart = true }, result);
    }

    [Fact]
    public void Load_MissingDisplayVocabularyOnStart_ReturnsConfigWithDisplayVocabularyOnStartTrue()
    {
        WriteConfig(ConfigJsonWith("DisplayVocabularyOnStart", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { DisplayVocabularyOnStart = true }, result);
    }

    [Theory]
    [MemberData(nameof(BooleanFieldsWithNonBooleanValues))]
    public void Load_BooleanFieldNotBoolean_ReturnsNull(string field, string value)
    {
        WriteConfig(ConfigJsonWith(field, value));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_ModeSimple_ReturnsConfigWithModeSimple()
    {
        WriteConfig(ConfigJsonWith("Mode", "\"Simple\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { Mode = AppMode.Simple }, result);
    }

    [Fact]
    public void Load_ModeSmart_ReturnsConfigWithModeSmart()
    {
        WriteConfig(ConfigJsonWith("Mode", "\"Smart\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { Mode = AppMode.Smart }, result);
    }

    [Fact]
    public void Load_ModeBoth_ReturnsConfigWithModeBoth()
    {
        WriteConfig(ConfigJsonWith("Mode", "\"Both\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { Mode = AppMode.Both }, result);
    }

    [Fact]
    public void Load_MissingMode_ReturnsConfigWithModeSmart()
    {
        WriteConfig(ConfigJsonWith("Mode", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { Mode = AppMode.Smart }, result);
    }

    [Theory]
    [InlineData("\"simple\"")]
    [InlineData("\"SMART\"")]
    [InlineData("\"both\"")]
    [InlineData("\"\"")]
    [InlineData("\" Smart\"")]
    [InlineData("\"Smart \"")]
    [InlineData("\"Combined\"")]
    [InlineData("\"Simple, Smart\"")]
    [InlineData("\"0\"")]
    [InlineData("\"1\"")]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void Load_ModeNotValid_ReturnsNull(string value)
    {
        WriteConfig(ConfigJsonWith("Mode", value));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(999)]
    public void Load_SessionWordsAmountAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("SessionWordsAmount", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { SessionWordsAmount = value }, result);
    }

    [Fact]
    public void Load_MissingSessionWordsAmount_ReturnsConfigWithSessionWordsAmount20()
    {
        WriteConfig(ConfigJsonWith("SessionWordsAmount", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { SessionWordsAmount = 20 }, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Load_SuccessRateForSuccessAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("SuccessRateForSuccess", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { SuccessRateForSuccess = value }, result);
    }

    [Fact]
    public void Load_MissingSuccessRateForSuccess_ReturnsConfigWithSuccessRateForSuccess80()
    {
        WriteConfig(ConfigJsonWith("SuccessRateForSuccess", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { SuccessRateForSuccess = 80 }, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    public void Load_RepetitionsForSuccessAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("RepetitionsForSuccess", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { RepetitionsForSuccess = value }, result);
    }

    [Fact]
    public void Load_MissingRepetitionsForSuccess_ReturnsConfigWithRepetitionsForSuccess3()
    {
        WriteConfig(ConfigJsonWith("RepetitionsForSuccess", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ValidFieldsConfig with { RepetitionsForSuccess = 3 }, result);
    }

    [Fact]
    public void Load_TargetLanguageWithTrailingNewline_ReturnsNull()
    {
        WriteConfig(ConfigJsonWith("TargetLanguage", "\"fr_FR\\n\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("Theme")]
    [InlineData("TargetLanguage")]
    [InlineData("Voice")]
    public void Load_StringFieldWithLoneSurrogateEscape_ReturnsNull(string field)
    {
        WriteConfig(ConfigJsonWith(field, "\"\\ud800\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_VoiceWithInvalidUtf8Bytes_ReturnsNull()
    {
        var content = Encoding.UTF8.GetBytes(ConfigJsonWith("Voice", "\"Am__lie\""));
        var index = content.AsSpan().IndexOf("__"u8);
        content[index] = 0xC3;
        content[index + 1] = 0x28;
        _folder.CreateFolder(ConfigFolderName);
        _folder.CreateFile(content, ConfigFileName);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_FileAbsent_ReturnsNull()
    {
        _folder.CreateFolder(ConfigFolderName);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_ConfigurationFolderAbsent_ReturnsNull()
    {
        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("5")]
    [InlineData("null")]
    public void Load_ContentNotJsonObject_ReturnsNull(string content)
    {
        WriteConfig(content);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_UnreadableFile_ReturnsNull()
    {
        _folder.CreateFolder(ConfigFolderName);
        _folder.CreateUnreadableFile(DefaultContent, ConfigFileName);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Restore_ConfigurationFolderAbsent_CreatesConfigurationFolder()
    {
        ConfigurationModule.Restore(_folder.Path);

        Assert.True(Directory.Exists(Path.Combine(_folder.Path, ConfigFolderName)));
    }

    [Fact]
    public void Restore_ConfigurationFolderAbsent_WritesDefaultBytes()
    {
        ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(DefaultBytes, ReadConfigBytes());
    }

    [Fact]
    public void Restore_ConfigurationFolderAbsent_ReturnsDefaultConfig()
    {
        var result = ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Fact]
    public void Restore_ConfigurationFolderWithoutFile_WritesDefaultBytes()
    {
        _folder.CreateFolder(ConfigFolderName);

        ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(DefaultBytes, ReadConfigBytes());
    }

    [Fact]
    public void Restore_InvalidFile_ReplacesWithDefaultBytes()
    {
        WriteConfig("not json");

        ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(DefaultBytes, ReadConfigBytes());
    }

    [Fact]
    public void Restore_InvalidFileLongerThanDefault_ReplacesWithDefaultBytes()
    {
        WriteConfig(ConfigJsonWith("Voice", "\"" + new string('é', 200) + "\"").Replace("\"Dark\"", "\"Unknown\"", StringComparison.Ordinal));

        ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(DefaultBytes, ReadConfigBytes());
    }

    [Fact]
    public void Restore_InvalidFile_ReturnsDefaultConfig()
    {
        WriteConfig("not json");

        var result = ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Fact]
    public void Load_AfterRestore_ReturnsDefaultConfig()
    {
        WriteConfig("not json");
        ConfigurationModule.Restore(_folder.Path);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Restore_ReadOnlyConfigurationFolder_ReturnsDefaultConfig()
    {
        _folder.MakeFolderReadOnly(_folder.CreateFolder(ConfigFolderName));

        var result = ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Restore_ReadOnlyConfigurationFolder_CreatesNoFile()
    {
        _folder.MakeFolderReadOnly(_folder.CreateFolder(ConfigFolderName));

        ConfigurationModule.Restore(_folder.Path);

        Assert.False(File.Exists(Path.Combine(_folder.Path, ConfigFileName)));
    }

    [Fact]
    public void Restore_ConfigurationIsRegularFile_ReturnsDefaultConfig()
    {
        _folder.CreateFile("not a folder", ConfigFolderName);

        var result = ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Fact]
    public void Restore_ConfigurationIsRegularFile_LeavesFileUnchanged()
    {
        var path = _folder.CreateFile("not a folder", ConfigFolderName);

        ConfigurationModule.Restore(_folder.Path);

        Assert.Equal("not a folder"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Restore_ReadOnlyConfigFile_ReturnsDefaultConfig()
    {
        WriteConfig("not json");
        _folder.MakeFileReadOnly(ConfigFileName);

        var result = ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(ExpectedConfig.Default, result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Restore_ReadOnlyConfigFile_LeavesFileUnchanged()
    {
        WriteConfig("not json");
        _folder.MakeFileReadOnly(ConfigFileName);

        ConfigurationModule.Restore(_folder.Path);

        Assert.Equal("not json"u8.ToArray(), ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OneZeroZeroFile_AppendsAllOptionalFieldsWithDefaultValues()
    {
        WriteConfig(OneZeroZeroContent);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(CompletedContent), ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OnlyDisplayVocabularyOnStartMissing_AppendsItAndKeepsAutoPlay()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 7,\n" +
            "  \"FileCompletionsForSuccess\": 2,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"Thomas\",\n" +
            "  \"AutoPlay\": true,\n" +
            "  \"PlayAtStart\": false,\n" +
            "  \"AutoTips\": true,\n" +
            "  \"Mode\": \"Simple\",\n" +
            "  \"SessionWordsAmount\": 15,\n" +
            "  \"SuccessRateForSuccess\": 90,\n" +
            "  \"RepetitionsForSuccess\": 7\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"Thomas\",\n" +
                "  \"AutoPlay\": true,\n" +
                "  \"PlayAtStart\": false,\n" +
                "  \"AutoTips\": true,\n" +
                "  \"Mode\": \"Simple\",\n" +
                "  \"SessionWordsAmount\": 15,\n" +
                "  \"SuccessRateForSuccess\": 90,\n" +
                "  \"RepetitionsForSuccess\": 7,\n" +
                "  \"DisplayVocabularyOnStart\": true\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OnlyAutoPlayMissingAndOwnFieldOrder_KeepsOrderAndAppendsAutoPlayAtEnd()
    {
        WriteConfig(
            "{\n" +
            "  \"SuccessRateForSuccess\": 90,\n" +
            "  \"RepetitionsForSuccess\": 7,\n" +
            "  \"SessionWordsAmount\": 15,\n" +
            "  \"Mode\": \"Simple\",\n" +
            "  \"AutoTips\": true,\n" +
            "  \"DisplayVocabularyOnStart\": false,\n" +
            "  \"PlayAtStart\": false,\n" +
            "  \"Voice\": \"\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Theme\": \"Nord\",\n" +
            "  \"FileCompletionsForSuccess\": 2,\n" +
            "  \"WordRepetitionsAmount\": 7\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"SuccessRateForSuccess\": 90,\n" +
                "  \"RepetitionsForSuccess\": 7,\n" +
                "  \"SessionWordsAmount\": 15,\n" +
                "  \"Mode\": \"Simple\",\n" +
                "  \"AutoTips\": true,\n" +
                "  \"DisplayVocabularyOnStart\": false,\n" +
                "  \"PlayAtStart\": false,\n" +
                "  \"Voice\": \"\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Theme\": \"Nord\",\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"AutoPlay\": false\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OnlyPlayAtStartMissing_AppendsPlayAtStartTrueAtEnd()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 7,\n" +
            "  \"FileCompletionsForSuccess\": 2,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"Thomas\",\n" +
            "  \"AutoPlay\": true,\n" +
            "  \"DisplayVocabularyOnStart\": false,\n" +
            "  \"AutoTips\": true,\n" +
            "  \"Mode\": \"Simple\",\n" +
            "  \"SessionWordsAmount\": 15,\n" +
            "  \"SuccessRateForSuccess\": 90,\n" +
            "  \"RepetitionsForSuccess\": 7\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"Thomas\",\n" +
                "  \"AutoPlay\": true,\n" +
                "  \"DisplayVocabularyOnStart\": false,\n" +
                "  \"AutoTips\": true,\n" +
                "  \"Mode\": \"Simple\",\n" +
                "  \"SessionWordsAmount\": 15,\n" +
                "  \"SuccessRateForSuccess\": 90,\n" +
                "  \"RepetitionsForSuccess\": 7,\n" +
                "  \"PlayAtStart\": true\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OnlyAutoTipsMissing_AppendsAutoTipsFalseAtEnd()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 7,\n" +
            "  \"FileCompletionsForSuccess\": 2,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"Thomas\",\n" +
            "  \"AutoPlay\": true,\n" +
            "  \"PlayAtStart\": false,\n" +
            "  \"DisplayVocabularyOnStart\": false,\n" +
            "  \"Mode\": \"Simple\",\n" +
            "  \"SessionWordsAmount\": 15,\n" +
            "  \"SuccessRateForSuccess\": 90,\n" +
            "  \"RepetitionsForSuccess\": 7\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"Thomas\",\n" +
                "  \"AutoPlay\": true,\n" +
                "  \"PlayAtStart\": false,\n" +
                "  \"DisplayVocabularyOnStart\": false,\n" +
                "  \"Mode\": \"Simple\",\n" +
                "  \"SessionWordsAmount\": 15,\n" +
                "  \"SuccessRateForSuccess\": 90,\n" +
                "  \"RepetitionsForSuccess\": 7,\n" +
                "  \"AutoTips\": false\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OneElevenZeroFile_AppendsSmartModeFieldsAtEnd()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 7,\n" +
            "  \"FileCompletionsForSuccess\": 2,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"Thomas\",\n" +
            "  \"AutoPlay\": true,\n" +
            "  \"PlayAtStart\": false,\n" +
            "  \"DisplayVocabularyOnStart\": false,\n" +
            "  \"AutoTips\": true\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"Thomas\",\n" +
                "  \"AutoPlay\": true,\n" +
                "  \"PlayAtStart\": false,\n" +
                "  \"DisplayVocabularyOnStart\": false,\n" +
                "  \"AutoTips\": true,\n" +
                "  \"Mode\": \"Smart\",\n" +
                "  \"SessionWordsAmount\": 20,\n" +
                "  \"SuccessRateForSuccess\": 80,\n" +
                "  \"RepetitionsForSuccess\": 3\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OnlyModeMissing_AppendsModeSmartAtEnd()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 7,\n" +
            "  \"FileCompletionsForSuccess\": 2,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"Thomas\",\n" +
            "  \"AutoPlay\": true,\n" +
            "  \"PlayAtStart\": false,\n" +
            "  \"DisplayVocabularyOnStart\": false,\n" +
            "  \"AutoTips\": true,\n" +
            "  \"SessionWordsAmount\": 15,\n" +
            "  \"SuccessRateForSuccess\": 90,\n" +
            "  \"RepetitionsForSuccess\": 7\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"Thomas\",\n" +
                "  \"AutoPlay\": true,\n" +
                "  \"PlayAtStart\": false,\n" +
                "  \"DisplayVocabularyOnStart\": false,\n" +
                "  \"AutoTips\": true,\n" +
                "  \"SessionWordsAmount\": 15,\n" +
                "  \"SuccessRateForSuccess\": 90,\n" +
                "  \"RepetitionsForSuccess\": 7,\n" +
                "  \"Mode\": \"Smart\"\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OnlySessionWordsAmountMissing_AppendsSessionWordsAmount20AtEnd()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 7,\n" +
            "  \"FileCompletionsForSuccess\": 2,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"Thomas\",\n" +
            "  \"AutoPlay\": true,\n" +
            "  \"PlayAtStart\": false,\n" +
            "  \"DisplayVocabularyOnStart\": false,\n" +
            "  \"AutoTips\": true,\n" +
            "  \"Mode\": \"Both\",\n" +
            "  \"SuccessRateForSuccess\": 90,\n" +
            "  \"RepetitionsForSuccess\": 7\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"Thomas\",\n" +
                "  \"AutoPlay\": true,\n" +
                "  \"PlayAtStart\": false,\n" +
                "  \"DisplayVocabularyOnStart\": false,\n" +
                "  \"AutoTips\": true,\n" +
                "  \"Mode\": \"Both\",\n" +
                "  \"SuccessRateForSuccess\": 90,\n" +
                "  \"RepetitionsForSuccess\": 7,\n" +
                "  \"SessionWordsAmount\": 20\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_TwoThreeZeroFile_AppendsRepetitionsForSuccess3AtEnd()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 7,\n" +
            "  \"FileCompletionsForSuccess\": 2,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"Thomas\",\n" +
            "  \"AutoPlay\": true,\n" +
            "  \"PlayAtStart\": false,\n" +
            "  \"DisplayVocabularyOnStart\": false,\n" +
            "  \"AutoTips\": true,\n" +
            "  \"Mode\": \"Both\",\n" +
            "  \"SessionWordsAmount\": 15,\n" +
            "  \"SuccessRateForSuccess\": 90\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"Thomas\",\n" +
                "  \"AutoPlay\": true,\n" +
                "  \"PlayAtStart\": false,\n" +
                "  \"DisplayVocabularyOnStart\": false,\n" +
                "  \"AutoTips\": true,\n" +
                "  \"Mode\": \"Both\",\n" +
                "  \"SessionWordsAmount\": 15,\n" +
                "  \"SuccessRateForSuccess\": 90,\n" +
                "  \"RepetitionsForSuccess\": 3\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_UnknownScalarFields_KeepsThemInPlace()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 7,\n" +
            "  \"Foo\": 1,\n" +
            "  \"FileCompletionsForSuccess\": 2,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"Note\": \"chat, été\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"\",\n" +
            "  \"Enabled\": null\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 7,\n" +
                "  \"Foo\": 1,\n" +
                "  \"FileCompletionsForSuccess\": 2,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"Note\": \"chat, été\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"\",\n" +
                "  \"Enabled\": null,\n" +
                "  \"AutoPlay\": false,\n" +
                "  \"PlayAtStart\": true,\n" +
                "  \"DisplayVocabularyOnStart\": true,\n" +
                "  \"AutoTips\": false,\n" +
                "  \"Mode\": \"Smart\",\n" +
                "  \"SessionWordsAmount\": 20,\n" +
                "  \"SuccessRateForSuccess\": 80,\n" +
                "  \"RepetitionsForSuccess\": 3\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_UnknownNestedFields_KeepsFieldOrder()
    {
        WriteConfig(NestedUnknownFieldsContent);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        using var document = JsonDocument.Parse(ReadConfigBytes());
        Assert.Equal(
            [
                "WordRepetitionsAmount", "Notes", "FileCompletionsForSuccess", "Theme", "TargetLanguage", "Tags", "Voice",
                "AutoPlay", "PlayAtStart", "DisplayVocabularyOnStart", "AutoTips", "Mode", "SessionWordsAmount", "SuccessRateForSuccess", "RepetitionsForSuccess",
            ],
            document.RootElement.EnumerateObject().Select(property => property.Name));
    }

    [Theory]
    [InlineData("Notes")]
    [InlineData("Tags")]
    public void CompleteOptionalFields_UnknownNestedField_KeepsItsValue(string field)
    {
        WriteConfig(NestedUnknownFieldsContent);
        using var original = JsonDocument.Parse(NestedUnknownFieldsContent);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        using var document = JsonDocument.Parse(ReadConfigBytes());
        Assert.True(JsonElement.DeepEquals(original.RootElement.GetProperty(field), document.RootElement.GetProperty(field)));
    }

    [Fact]
    public void CompleteOptionalFields_CompactOneZeroZeroFile_WritesDefaultFormatting()
    {
        WriteConfig(
            "{\"WordRepetitionsAmount\":5,\"FileCompletionsForSuccess\":3,\"Theme\":\"Dark\"," +
            "\"TargetLanguage\":\"fr_FR\",\"Voice\":\"Amélie (French (Canada))\"}");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(CompletedContent), ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OneZeroZeroFileWithCrlf_WritesLfLineEndings()
    {
        WriteConfig(OneZeroZeroContent.Replace("\n", "\r\n", StringComparison.Ordinal));

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(CompletedContent), ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OneZeroZeroFileWithBom_WritesWithoutBom()
    {
        _folder.CreateFolder(ConfigFolderName);
        _folder.CreateFileWithBom(OneZeroZeroContent, ConfigFileName);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(CompletedContent), ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_AllFieldsPresentInOwnFormatting_LeavesBytesUnchanged()
    {
        const string content =
            "{\"Voice\":\"Amélie (French (Canada))\",\"WordRepetitionsAmount\":7,\"FileCompletionsForSuccess\":2,\r\n" +
            "\"Theme\":\"Dark\",\"TargetLanguage\":\"fr_FR\",\"Foo\":1,\"AutoPlay\":true,\"PlayAtStart\":false,\"DisplayVocabularyOnStart\":false,\"AutoTips\":true,\r\n" +
            "\"SuccessRateForSuccess\":90,\"RepetitionsForSuccess\":7,\"Mode\":\"Simple\",\"SessionWordsAmount\":15}";
        WriteConfig(content);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(content), ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_DefaultContent_DoesNotWriteFile()
    {
        WriteConfig(DefaultContent);
        var path = Path.Combine(_folder.Path, ConfigFileName);
        var lastWrite = new DateTime(2026, 1, 15, 8, 30, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(path, lastWrite);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(lastWrite, File.GetLastWriteTimeUtc(path));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 0,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\"\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\"\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"french\",\n  \"Voice\": \"\"\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Custom\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\"\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\",\n  \"AutoPlay\": \"true\"\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\",\n  \"PlayAtStart\": \"false\"\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\",\n  \"DisplayVocabularyOnStart\": null\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\",\n  \"AutoTips\": 1\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\",\n  \"Mode\": \"smart\"\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\",\n  \"SessionWordsAmount\": 0\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\",\n  \"SuccessRateForSuccess\": 101\n}\n")]
    [InlineData("{\n  \"WordRepetitionsAmount\": 5,\n  \"FileCompletionsForSuccess\": 3,\n  \"Theme\": \"Dark\",\n  \"TargetLanguage\": \"fr_FR\",\n  \"Voice\": \"\",\n  \"RepetitionsForSuccess\": 100\n}\n")]
    public void CompleteOptionalFields_InvalidFile_LeavesBytesUnchanged(string content)
    {
        WriteConfig(content);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(content), ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_FileAbsent_CreatesNoFile()
    {
        _folder.CreateFolder(ConfigFolderName);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.False(File.Exists(Path.Combine(_folder.Path, ConfigFileName)));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void CompleteOptionalFields_ReadOnlyFileAndFolder_DoesNotThrow()
    {
        WriteReadOnlyConfig(OneZeroZeroContent);

        var exception = Record.Exception(() => ConfigurationModule.CompleteOptionalFields(_folder.Path));

        Assert.Null(exception);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void CompleteOptionalFields_ReadOnlyFileAndFolder_LeavesFileUnchanged()
    {
        WriteReadOnlyConfig(OneZeroZeroContent);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(OneZeroZeroContent), ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_ThenLoad_ReturnsUserValuesWithDefaultOptionalValues()
    {
        WriteConfig(OneZeroZeroContent);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(ExpectedConfig.Default with { TargetLanguage = "fr_FR", Voice = "Amélie (French (Canada))" }, ConfigurationModule.Load(_folder.Path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void CompleteOptionalFields_ReadOnlyFileInWritableFolder_LeavesBytesUnchanged()
    {
        WriteConfig(OneZeroZeroContent);
        _folder.MakeFileReadOnly(ConfigFileName);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(OneZeroZeroContent), ReadConfigBytes());
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void CompleteOptionalFields_ReadOnlyFileInWritableFolder_LeavesOnlyConfigFileInFolder()
    {
        WriteConfig(OneZeroZeroContent);
        _folder.MakeFileReadOnly(ConfigFileName);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal([ConfigPath()], Directory.GetFileSystemEntries(ConfigFolderPath()));
    }

    [Fact]
    public void CompleteOptionalFields_LeftoverTemporaryFile_WritesCompletedContent()
    {
        WriteConfig(OneZeroZeroContent);
        _folder.CreateFile([0x00, 0xFF, 0xC3, 0x0A, 0x7A], TemporaryFileName);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(CompletedContent), ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_LeftoverTemporaryFile_LeavesOnlyConfigFileInFolder()
    {
        WriteConfig(OneZeroZeroContent);
        _folder.CreateFile([0x00, 0xFF, 0xC3, 0x0A, 0x7A], TemporaryFileName);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal([ConfigPath()], Directory.GetFileSystemEntries(ConfigFolderPath()));
    }

    [Fact]
    public void CompleteOptionalFields_OneZeroZeroFile_LeavesOnlyConfigFileInFolder()
    {
        WriteConfig(OneZeroZeroContent);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal([ConfigPath()], Directory.GetFileSystemEntries(ConfigFolderPath()));
    }

    [Theory]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite)]
    [UnsupportedOSPlatform("windows")]
    public void CompleteOptionalFields_OneZeroZeroFile_KeepsUnixFileMode(UnixFileMode mode)
    {
        WriteConfig(OneZeroZeroContent);
        File.SetUnixFileMode(ConfigPath(), mode);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(mode, File.GetUnixFileMode(ConfigPath()));
    }

    [Fact]
    public void CompleteOptionalFields_FileOpenBeforeCompletion_OpenHandleStillReadsOriginalBytes()
    {
        WriteConfig(OneZeroZeroContent);
        using var handle = new FileStream(ConfigPath(), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        using var content = new MemoryStream();
        handle.CopyTo(content);
        Assert.Equal(Encoding.UTF8.GetBytes(OneZeroZeroContent), content.ToArray());
    }

    [Fact]
    public void CompleteOptionalFields_UnknownFieldWithEmoji_WritesEmojiAsEscapesAndAccentsAsTheyAre()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 5,\n" +
            "  \"FileCompletionsForSuccess\": 3,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"\",\n" +
            "  \"Note\": \"chat 😺 été\"\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 5,\n" +
                "  \"FileCompletionsForSuccess\": 3,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"\",\n" +
                "  \"Note\": \"chat \\uD83D\\uDE3A été\",\n" +
                "  \"AutoPlay\": false,\n" +
                "  \"PlayAtStart\": true,\n" +
                "  \"DisplayVocabularyOnStart\": true,\n" +
                "  \"AutoTips\": false,\n" +
                "  \"Mode\": \"Smart\",\n" +
                "  \"SessionWordsAmount\": 20,\n" +
                "  \"SuccessRateForSuccess\": 80,\n" +
                "  \"RepetitionsForSuccess\": 3\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_AutoPlayInWrongCase_KeepsItAsUnknownAndAppendsAutoPlay()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 5,\n" +
            "  \"FileCompletionsForSuccess\": 3,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"\",\n" +
            "  \"autoplay\": true,\n" +
            "  \"PlayAtStart\": true,\n" +
            "  \"DisplayVocabularyOnStart\": true,\n" +
            "  \"AutoTips\": true,\n" +
            "  \"Mode\": \"Simple\",\n" +
            "  \"SessionWordsAmount\": 15,\n" +
            "  \"SuccessRateForSuccess\": 90,\n" +
            "  \"RepetitionsForSuccess\": 7\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 5,\n" +
                "  \"FileCompletionsForSuccess\": 3,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"\",\n" +
                "  \"autoplay\": true,\n" +
                "  \"PlayAtStart\": true,\n" +
                "  \"DisplayVocabularyOnStart\": true,\n" +
                "  \"AutoTips\": true,\n" +
                "  \"Mode\": \"Simple\",\n" +
                "  \"SessionWordsAmount\": 15,\n" +
                "  \"SuccessRateForSuccess\": 90,\n" +
                "  \"RepetitionsForSuccess\": 7,\n" +
                "  \"AutoPlay\": false\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_DuplicateAutoPlayLastValid_KeepsBothEntriesAndAppendsMissingField()
    {
        WriteConfig(
            "{\n" +
            "  \"WordRepetitionsAmount\": 5,\n" +
            "  \"FileCompletionsForSuccess\": 3,\n" +
            "  \"Theme\": \"Dark\",\n" +
            "  \"TargetLanguage\": \"fr_FR\",\n" +
            "  \"Voice\": \"\",\n" +
            "  \"AutoPlay\": \"x\",\n" +
            "  \"AutoPlay\": true\n" +
            "}\n");

        ConfigurationModule.CompleteOptionalFields(_folder.Path);

        Assert.Equal(
            Encoding.UTF8.GetBytes(
                "{\n" +
                "  \"WordRepetitionsAmount\": 5,\n" +
                "  \"FileCompletionsForSuccess\": 3,\n" +
                "  \"Theme\": \"Dark\",\n" +
                "  \"TargetLanguage\": \"fr_FR\",\n" +
                "  \"Voice\": \"\",\n" +
                "  \"AutoPlay\": \"x\",\n" +
                "  \"AutoPlay\": true,\n" +
                "  \"PlayAtStart\": true,\n" +
                "  \"DisplayVocabularyOnStart\": true,\n" +
                "  \"AutoTips\": false,\n" +
                "  \"Mode\": \"Smart\",\n" +
                "  \"SessionWordsAmount\": 20,\n" +
                "  \"SuccessRateForSuccess\": 80,\n" +
                "  \"RepetitionsForSuccess\": 3\n" +
                "}\n"),
            ReadConfigBytes());
    }

    private string ConfigPath() => Path.Combine(_folder.Path, ConfigFileName);

    private string ConfigFolderPath() => Path.Combine(_folder.Path, ConfigFolderName);

    private byte[] ReadConfigBytes() => File.ReadAllBytes(Path.Combine(_folder.Path, ConfigFileName));

    [UnsupportedOSPlatform("windows")]
    private void WriteReadOnlyConfig(string content)
    {
        WriteConfig(content);
        _folder.MakeFileReadOnly(ConfigFileName);
        _folder.MakeFolderReadOnly(Path.Combine(_folder.Path, ConfigFolderName));
    }

    public static TheoryData<string, string> BooleanFieldsWithNonBooleanValues()
    {
        string[] fields = ["AutoPlay", "PlayAtStart", "DisplayVocabularyOnStart", "AutoTips"];
        string[] values = ["\"true\"", "\"false\"", "1", "0", "null", "[]"];
        var data = new TheoryData<string, string>();
        foreach (var field in fields)
        {
            foreach (var value in values)
            {
                data.Add(field, value);
            }
        }

        return data;
    }

    private static string ConfigJsonWith(string field, string? value)
    {
        var members = ValidFields
            .Where(pair => pair.Name != field || value is not null)
            .Select(pair => $"  \"{pair.Name}\": {(pair.Name == field ? value : pair.Value)}");
        return "{\n" + string.Join(",\n", members) + "\n}\n";
    }

    private void WriteConfig(string content)
    {
        _folder.CreateFolder(ConfigFolderName);
        _folder.CreateFile(content, ConfigFileName);
    }
}
