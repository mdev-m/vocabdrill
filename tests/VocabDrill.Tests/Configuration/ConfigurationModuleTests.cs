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
        "  \"AutoTips\": false\n" +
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
        "  \"AutoTips\": false\n" +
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
    ];

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Load_DefaultContent_ReturnsDefaultConfig()
    {
        WriteConfig(DefaultContent);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
    }

    [Fact]
    public void Load_DefaultContentWithBom_ReturnsDefaultConfig()
    {
        _folder.CreateFolder(ConfigFolderName);
        _folder.CreateFileWithBom(DefaultContent, ConfigFileName);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
    }

    [Fact]
    public void Load_DefaultContentWithCrlf_ReturnsDefaultConfig()
    {
        WriteConfig(DefaultContent.Replace("\n", "\r\n", StringComparison.Ordinal));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Load_WordRepetitionsAmountAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("WordRepetitionsAmount", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(value, 3, "Dark", "en_US", "", false, false, false, false), result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Load_FileCompletionsForSuccessAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("FileCompletionsForSuccess", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, value, "Dark", "en_US", "", false, false, false, false), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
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
    public void Load_BuiltInThemeWithoutThemeFile_ReturnsConfigWithTheme(string theme)
    {
        WriteConfig(ConfigJsonWith("Theme", $"\"{theme}\""));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, theme, "en_US", "", false, false, false, false), result);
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

        Assert.Equal(new Config(5, 3, "Custom", "en_US", "", false, false, false, false), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "fr_FR", "", false, false, false, false), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", voice, false, false, false, false), result);
    }

    [Fact]
    public void Load_AutoPlayTrue_ReturnsConfigWithAutoPlayTrue()
    {
        WriteConfig(ConfigJsonWith("AutoPlay", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", true, false, false, false), result);
    }

    [Fact]
    public void Load_AutoPlayFalse_ReturnsConfigWithAutoPlayFalse()
    {
        WriteConfig(ConfigJsonWith("AutoPlay", "false"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false, false, false), result);
    }

    [Fact]
    public void Load_MissingAutoPlay_ReturnsConfigWithAutoPlayFalse()
    {
        WriteConfig(ConfigJsonWith("AutoPlay", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false, false, false), result);
    }

    [Theory]
    [InlineData("\"true\"")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("\"false\"")]
    [InlineData("0")]
    [InlineData("[]")]
    public void Load_AutoPlayNotBoolean_ReturnsNull(string value)
    {
        WriteConfig(ConfigJsonWith("AutoPlay", value));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_PlayAtStartTrue_ReturnsConfigWithPlayAtStartTrue()
    {
        WriteConfig(ConfigJsonWith("PlayAtStart", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, false, false), result);
    }

    [Fact]
    public void Load_MissingPlayAtStart_ReturnsConfigWithPlayAtStartTrue()
    {
        WriteConfig(ConfigJsonWith("PlayAtStart", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, false, false), result);
    }

    [Theory]
    [InlineData("\"false\"")]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"true\"")]
    [InlineData("1")]
    [InlineData("[]")]
    public void Load_PlayAtStartNotBoolean_ReturnsNull(string value)
    {
        WriteConfig(ConfigJsonWith("PlayAtStart", value));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_DisplayVocabularyOnStartTrue_ReturnsConfigWithDisplayVocabularyOnStartTrue()
    {
        WriteConfig(ConfigJsonWith("DisplayVocabularyOnStart", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false, true, false), result);
    }

    [Fact]
    public void Load_DisplayVocabularyOnStartFalse_ReturnsConfigWithDisplayVocabularyOnStartFalse()
    {
        WriteConfig(ConfigJsonWith("DisplayVocabularyOnStart", "false"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false, false, false), result);
    }

    [Fact]
    public void Load_MissingDisplayVocabularyOnStart_ReturnsConfigWithDisplayVocabularyOnStartTrue()
    {
        WriteConfig(ConfigJsonWith("DisplayVocabularyOnStart", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false, true, false), result);
    }

    [Theory]
    [InlineData("\"true\"")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("\"false\"")]
    [InlineData("0")]
    [InlineData("[]")]
    public void Load_DisplayVocabularyOnStartNotBoolean_ReturnsNull(string value)
    {
        WriteConfig(ConfigJsonWith("DisplayVocabularyOnStart", value));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
    }

    [Fact]
    public void Load_AutoTipsTrue_ReturnsConfigWithAutoTipsTrue()
    {
        WriteConfig(ConfigJsonWith("AutoTips", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false, false, true), result);
    }

    [Fact]
    public void Load_AutoTipsFalse_ReturnsConfigWithAutoTipsFalse()
    {
        WriteConfig(ConfigJsonWith("AutoTips", "false"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false, false, false), result);
    }

    [Fact]
    public void Load_MissingAutoTips_ReturnsConfigWithAutoTipsFalse()
    {
        WriteConfig(ConfigJsonWith("AutoTips", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false, false, false), result);
    }

    [Theory]
    [InlineData("\"true\"")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("\"false\"")]
    [InlineData("0")]
    [InlineData("[]")]
    public void Load_AutoTipsNotBoolean_ReturnsNull(string value)
    {
        WriteConfig(ConfigJsonWith("AutoTips", value));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Null(result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
    }

    [Fact]
    public void Load_AfterRestore_ReturnsDefaultConfig()
    {
        WriteConfig("not json");
        ConfigurationModule.Restore(_folder.Path);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Restore_ReadOnlyConfigurationFolder_ReturnsDefaultConfig()
    {
        _folder.MakeFolderReadOnly(_folder.CreateFolder(ConfigFolderName));

        var result = ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true, true, false), result);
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
                "  \"AutoTips\": true,\n" +
                "  \"DisplayVocabularyOnStart\": true\n" +
                "}\n"),
            ReadConfigBytes());
    }

    [Fact]
    public void CompleteOptionalFields_OnlyAutoPlayMissingAndOwnFieldOrder_KeepsOrderAndAppendsAutoPlayAtEnd()
    {
        WriteConfig(
            "{\n" +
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
                "  \"DisplayVocabularyOnStart\": false,\n" +
                "  \"AutoTips\": true,\n" +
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
            "  \"DisplayVocabularyOnStart\": false\n" +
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
                "  \"AutoTips\": false\n" +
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
                "  \"AutoTips\": false\n" +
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
                "AutoPlay", "PlayAtStart", "DisplayVocabularyOnStart", "AutoTips",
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
            "\"Theme\":\"Dark\",\"TargetLanguage\":\"fr_FR\",\"Foo\":1,\"AutoPlay\":true,\"PlayAtStart\":false,\"DisplayVocabularyOnStart\":false,\"AutoTips\":true}";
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

        Assert.Equal(new Config(5, 3, "Dark", "fr_FR", "Amélie (French (Canada))", false, true, true, false), ConfigurationModule.Load(_folder.Path));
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
                "  \"AutoTips\": false\n" +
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
            "  \"AutoTips\": true\n" +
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
                "  \"AutoTips\": false\n" +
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
