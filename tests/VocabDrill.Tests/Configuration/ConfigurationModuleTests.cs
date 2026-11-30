using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class ConfigurationModuleTests : IDisposable
{
    private const string ConfigFolderName = "configuration";

    private const string ConfigFileName = "configuration/config.json";

    private const string ThemesFolderName = "configuration/themes";

    private const string DefaultContent =
        "{\n" +
        "  \"WordRepetitionsAmount\": 5,\n" +
        "  \"FileCompletionsForSuccess\": 3,\n" +
        "  \"Theme\": \"Dark\",\n" +
        "  \"TargetLanguage\": \"en_US\",\n" +
        "  \"Voice\": \"\",\n" +
        "  \"AutoPlay\": false,\n" +
        "  \"DisplayVocabularyOnStart\": true\n" +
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
        ("DisplayVocabularyOnStart", "false"),
    ];

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Load_DefaultContent_ReturnsDefaultConfig()
    {
        WriteConfig(DefaultContent);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
    }

    [Fact]
    public void Load_DefaultContentWithBom_ReturnsDefaultConfig()
    {
        _folder.CreateFolder(ConfigFolderName);
        _folder.CreateFileWithBom(DefaultContent, ConfigFileName);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
    }

    [Fact]
    public void Load_DefaultContentWithCrlf_ReturnsDefaultConfig()
    {
        WriteConfig(DefaultContent.Replace("\n", "\r\n", StringComparison.Ordinal));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Load_WordRepetitionsAmountAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("WordRepetitionsAmount", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(value, 3, "Dark", "en_US", "", false, false), result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Load_FileCompletionsForSuccessAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("FileCompletionsForSuccess", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, value, "Dark", "en_US", "", false, false), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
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

        Assert.Equal(new Config(5, 3, theme, "en_US", "", false, false), result);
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

        Assert.Equal(new Config(5, 3, "Custom", "en_US", "", false, false), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "fr_FR", "", false, false), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", voice, false, false), result);
    }

    [Fact]
    public void Load_AutoPlayTrue_ReturnsConfigWithAutoPlayTrue()
    {
        WriteConfig(ConfigJsonWith("AutoPlay", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", true, false), result);
    }

    [Fact]
    public void Load_AutoPlayFalse_ReturnsConfigWithAutoPlayFalse()
    {
        WriteConfig(ConfigJsonWith("AutoPlay", "false"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false), result);
    }

    [Fact]
    public void Load_MissingAutoPlay_ReturnsConfigWithAutoPlayFalse()
    {
        WriteConfig(ConfigJsonWith("AutoPlay", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false), result);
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
    public void Load_DisplayVocabularyOnStartTrue_ReturnsConfigWithDisplayVocabularyOnStartTrue()
    {
        WriteConfig(ConfigJsonWith("DisplayVocabularyOnStart", "true"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
    }

    [Fact]
    public void Load_DisplayVocabularyOnStartFalse_ReturnsConfigWithDisplayVocabularyOnStartFalse()
    {
        WriteConfig(ConfigJsonWith("DisplayVocabularyOnStart", "false"));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, false), result);
    }

    [Fact]
    public void Load_MissingDisplayVocabularyOnStart_ReturnsConfigWithDisplayVocabularyOnStartTrue()
    {
        WriteConfig(ConfigJsonWith("DisplayVocabularyOnStart", null));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
    }

    [Fact]
    public void Load_AfterRestore_ReturnsDefaultConfig()
    {
        WriteConfig("not json");
        ConfigurationModule.Restore(_folder.Path);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Restore_ReadOnlyConfigurationFolder_ReturnsDefaultConfig()
    {
        _folder.MakeFolderReadOnly(_folder.CreateFolder(ConfigFolderName));

        var result = ConfigurationModule.Restore(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", "", false, true), result);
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

    private byte[] ReadConfigBytes() => File.ReadAllBytes(Path.Combine(_folder.Path, ConfigFileName));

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
