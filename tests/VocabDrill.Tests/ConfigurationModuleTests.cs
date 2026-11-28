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
        "  \"Voice\": \"\"\n" +
        "}\n";

    private static readonly (string Name, string Value)[] DefaultFields =
    [
        ("WordRepetitionsAmount", "5"),
        ("FileCompletionsForSuccess", "3"),
        ("Theme", "\"Dark\""),
        ("TargetLanguage", "\"en_US\""),
        ("Voice", "\"\""),
    ];

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Load_DefaultContent_ReturnsDefaultConfig()
    {
        WriteConfig(DefaultContent);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", ""), result);
    }

    [Fact]
    public void Load_DefaultContentWithBom_ReturnsDefaultConfig()
    {
        _folder.CreateFolder(ConfigFolderName);
        _folder.CreateFileWithBom(DefaultContent, ConfigFileName);

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", ""), result);
    }

    [Fact]
    public void Load_DefaultContentWithCrlf_ReturnsDefaultConfig()
    {
        WriteConfig(DefaultContent.Replace("\n", "\r\n", StringComparison.Ordinal));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, 3, "Dark", "en_US", ""), result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Load_WordRepetitionsAmountAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("WordRepetitionsAmount", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(value, 3, "Dark", "en_US", ""), result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void Load_FileCompletionsForSuccessAtBoundary_ReturnsConfigWithValue(int value)
    {
        WriteConfig(ConfigJsonWith("FileCompletionsForSuccess", value.ToString(CultureInfo.InvariantCulture)));

        var result = ConfigurationModule.Load(_folder.Path);

        Assert.Equal(new Config(5, value, "Dark", "en_US", ""), result);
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
    [InlineData("FileCompletionsForSuccess", "3.0")]
    [InlineData("FileCompletionsForSuccess", "\"3\"")]
    [InlineData("FileCompletionsForSuccess", "null")]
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", ""), result);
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

        Assert.Equal(new Config(5, 3, theme, "en_US", ""), result);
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

        Assert.Equal(new Config(5, 3, "Custom", "en_US", ""), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "fr_FR", ""), result);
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

        Assert.Equal(new Config(5, 3, "Dark", "en_US", voice), result);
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

    private static string ConfigJsonWith(string field, string? value)
    {
        var members = DefaultFields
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
