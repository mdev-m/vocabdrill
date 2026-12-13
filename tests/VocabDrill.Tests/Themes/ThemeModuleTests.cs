using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class ThemeModuleTests : IDisposable
{
    private const string ThemesFolderName = "configuration/themes";

    private const string DarkContent =
        "{\n" +
        "  \"Background\": \"#1E1E1E\",\n" +
        "  \"Text\": \"#FFFFFF\",\n" +
        "  \"Success\": \"#4EC94E\",\n" +
        "  \"Error\": \"#F14C4C\",\n" +
        "  \"Notes\": \"#FFD700\"\n" +
        "}\n";

    private const string DarkWithoutNotesContent =
        "{\n" +
        "  \"Background\": \"#1E1E1E\",\n" +
        "  \"Text\": \"#FFFFFF\",\n" +
        "  \"Success\": \"#4EC94E\",\n" +
        "  \"Error\": \"#F14C4C\"\n" +
        "}\n";

    private const string NordContent =
        "{\n" +
        "  \"Background\": \"#2E3440\",\n" +
        "  \"Text\": \"#ECEFF4\",\n" +
        "  \"Success\": \"#A3BE8C\",\n" +
        "  \"Error\": \"#BF616A\",\n" +
        "  \"Notes\": \"#EBCB8B\"\n" +
        "}\n";

    private const string OceanContent =
        "{\n" +
        "  \"Background\": \"#102030\",\n" +
        "  \"Text\": \"#E0E0E0\",\n" +
        "  \"Success\": \"#00AA00\",\n" +
        "  \"Error\": \"#AA0000\"\n" +
        "}\n";

    private const string OceanWithNotesContent =
        "{\n" +
        "  \"Background\": \"#102030\",\n" +
        "  \"Text\": \"#E0E0E0\",\n" +
        "  \"Success\": \"#00AA00\",\n" +
        "  \"Error\": \"#AA0000\",\n" +
        "  \"Notes\": \"#C0A000\"\n" +
        "}\n";

    private static readonly Theme HardCodedDark = new("#1E1E1E", "#FFFFFF", "#4EC94E", "#F14C4C", "#FFD700");

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    public static TheoryData<string> InvalidContents { get; } = new()
    {
        "not json",
        "",
        "[]",
        "{ \"Text\": \"#FFFFFF\", \"Success\": \"#4EC94E\", \"Error\": \"#F14C4C\" }",
        "{ \"Background\": \"#1E1E1E\", \"Success\": \"#4EC94E\", \"Error\": \"#F14C4C\" }",
        "{ \"Background\": \"#1E1E1E\", \"Text\": \"#FFFFFF\", \"Error\": \"#F14C4C\" }",
        "{ \"Background\": \"#1E1E1E\", \"Text\": \"#FFFFFF\", \"Success\": \"#4EC94E\" }",
        "{ \"Background\": \"#12345\", \"Text\": \"#FFFFFF\", \"Success\": \"#4EC94E\", \"Error\": \"#F14C4C\" }",
        "{ \"Background\": \"1E1E1E\", \"Text\": \"#FFFFFF\", \"Success\": \"#4EC94E\", \"Error\": \"#F14C4C\" }",
        "{ \"Background\": \"#1E1E1E\", \"Text\": \"#GGGGGG\", \"Success\": \"#4EC94E\", \"Error\": \"#F14C4C\" }",
        "{ \"Background\": \"#1E1E1E\", \"Text\": \"#FFFFFF\", \"Success\": \"#1E1E1E0\", \"Error\": \"#F14C4C\" }",
        "{ \"Background\": \"#1E1E1E\", \"Text\": \"#FFFFFF\", \"Success\": \"#4EC94E\", \"Error\": 16777215 }",
        "{ \"Background\": \"#1E1E1E\", \"Text\": \"#FFFFFF\", \"Success\": \"#4EC94E\", \"Error\": null }",
        "null",
        "{ \"Background\": \"#102030\", \"Text\": \"#E0E0E0\", \"Success\": \"#00AA00\", \"Error\": \"#AA0000\", \"Notes\": \"yellow\" }",
        "{ \"Background\": \"#102030\", \"Text\": \"#E0E0E0\", \"Success\": \"#00AA00\", \"Error\": \"#AA0000\", \"Notes\": null }",
        "{ \"Background\": \"#102030\", \"Text\": \"#E0E0E0\", \"Success\": \"#00AA00\", \"Error\": \"#AA0000\", \"Notes\": 5 }",
    };

    public static TheoryData<byte[]> InvalidTextContents { get; } = new()
    {
        Encoding.UTF8.GetBytes("{ \"Background\": \"#102030\", \"Text\": \"#E0E0E0\", \"Success\": \"#00AA00\", \"Error\": \"\\ud800\" }"),
        (byte[])[.. Encoding.UTF8.GetBytes("{ \"Background\": \"#102030\", \"Text\": \"#E0E0E0\", \"Success\": \"#00AA00\", \"Error\": \"#AA"), 0xFF, .. Encoding.UTF8.GetBytes("0000\" }")],
    };

    [Theory]
    [InlineData("Dark", "#1E1E1E", "#FFFFFF", "#4EC94E", "#F14C4C", "#FFD700")]
    [InlineData("Light", "#FFFFFF", "#1E1E1E", "#107C10", "#C50F1F", "#986801")]
    [InlineData("Blue", "#012456", "#FFFFFF", "#3BD16F", "#FF6B6B", "#FFD700")]
    [InlineData("SolarizedDark", "#002B36", "#93A1A1", "#859900", "#DC322F", "#B58900")]
    [InlineData("Nord", "#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B")]
    [InlineData("Gruvbox", "#282828", "#EBDBB2", "#B8BB26", "#FB4934", "#FABD2F")]
    [InlineData("Dracula", "#282A36", "#F8F8F2", "#50FA7B", "#FF5555", "#F1FA8C")]
    [InlineData("Monokai", "#272822", "#F8F8F2", "#A6E22E", "#F92672", "#E6DB74")]
    [InlineData("Latte", "#EFF1F5", "#4C4F69", "#2E7D1F", "#D20F39", "#A0620F")]
    [InlineData("Paper", "#F7F0E1", "#433422", "#3F6B2A", "#A33A2B", "#8A5A12")]
    public void Load_BuiltInFileMissing_ReturnsBuiltInTheme(string name, string background, string text, string success, string error, string notes)
    {
        _folder.CreateFolder(ThemesFolderName);

        var result = ThemeModule.Load(_folder.Path, name);

        Assert.Equal(new ThemeLoad(new Theme(background, text, success, error, notes), false), result);
    }

    [Theory]
    [InlineData("Dark", "#1E1E1E", "#FFFFFF", "#4EC94E", "#F14C4C", "#FFD700")]
    [InlineData("Light", "#FFFFFF", "#1E1E1E", "#107C10", "#C50F1F", "#986801")]
    [InlineData("Blue", "#012456", "#FFFFFF", "#3BD16F", "#FF6B6B", "#FFD700")]
    [InlineData("SolarizedDark", "#002B36", "#93A1A1", "#859900", "#DC322F", "#B58900")]
    [InlineData("Nord", "#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B")]
    [InlineData("Gruvbox", "#282828", "#EBDBB2", "#B8BB26", "#FB4934", "#FABD2F")]
    [InlineData("Dracula", "#282A36", "#F8F8F2", "#50FA7B", "#FF5555", "#F1FA8C")]
    [InlineData("Monokai", "#272822", "#F8F8F2", "#A6E22E", "#F92672", "#E6DB74")]
    [InlineData("Latte", "#EFF1F5", "#4C4F69", "#2E7D1F", "#D20F39", "#A0620F")]
    [InlineData("Paper", "#F7F0E1", "#433422", "#3F6B2A", "#A33A2B", "#8A5A12")]
    public void Load_BuiltInFileMissing_CreatesFileInSpecLayout(string name, string background, string text, string success, string error, string notes)
    {
        _folder.CreateFolder(ThemesFolderName);

        ThemeModule.Load(_folder.Path, name);

        Assert.Equal(Encoding.UTF8.GetBytes(Layout(background, text, success, error, notes)), File.ReadAllBytes(ThemePath(name)));
    }

    [Fact]
    public void Load_NordFileMissing_CreatesExactNordBytes()
    {
        _folder.CreateFolder(ThemesFolderName);

        ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(Encoding.UTF8.GetBytes(NordContent), File.ReadAllBytes(ThemePath("Nord")));
    }

    [Fact]
    public void Load_BuiltInWithThemesFolderMissing_ReturnsBuiltInTheme()
    {
        _folder.CreateFolder("configuration");

        var result = ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(new ThemeLoad(new Theme("#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B"), false), result);
    }

    [Fact]
    public void Load_BuiltInWithThemesFolderMissing_CreatesFolderAndFile()
    {
        _folder.CreateFolder("configuration");

        ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(Encoding.UTF8.GetBytes(NordContent), File.ReadAllBytes(ThemePath("Nord")));
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void Load_BuiltInFileInvalid_ReturnsBuiltInTheme(string content)
    {
        WriteTheme("Nord", content);

        var result = ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(new ThemeLoad(new Theme("#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B"), false), result);
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void Load_BuiltInFileInvalid_RecreatesFileInSpecLayout(string content)
    {
        WriteTheme("Nord", content);

        ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(Encoding.UTF8.GetBytes(NordContent), File.ReadAllBytes(ThemePath("Nord")));
    }

    [Theory]
    [MemberData(nameof(InvalidTextContents))]
    public void Load_BuiltInFileWithInvalidTextInColor_ReturnsBuiltInTheme(byte[] content)
    {
        WriteThemeBytes("Nord", content);

        var result = ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(new ThemeLoad(new Theme("#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B"), false), result);
    }

    [Theory]
    [MemberData(nameof(InvalidTextContents))]
    public void Load_BuiltInFileWithInvalidTextInColor_RecreatesFileInSpecLayout(byte[] content)
    {
        WriteThemeBytes("Nord", content);

        ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(Encoding.UTF8.GetBytes(NordContent), File.ReadAllBytes(ThemePath("Nord")));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_BuiltInFileUnreadable_ReturnsBuiltInTheme()
    {
        _folder.CreateFolder(ThemesFolderName);
        _folder.CreateUnreadableFile(OceanContent, ThemesFolderName + "/Nord.json");

        var result = ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(new ThemeLoad(new Theme("#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B"), false), result);
    }

    [Fact]
    public void Load_BuiltInFileIsFolder_ReturnsBuiltInTheme()
    {
        _folder.CreateFolder(ThemesFolderName + "/Nord.json");

        var result = ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(new ThemeLoad(new Theme("#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B"), false), result);
    }

    [Fact]
    public void Load_BuiltInFileWithChangedColors_ReturnsFileColors()
    {
        WriteTheme("Dark", DarkContent.Replace("#1E1E1E", "#000000", StringComparison.Ordinal));

        var result = ThemeModule.Load(_folder.Path, "Dark");

        Assert.Equal(new ThemeLoad(new Theme("#000000", "#FFFFFF", "#4EC94E", "#F14C4C", "#FFD700"), false), result);
    }

    [Fact]
    public void Load_BuiltInFileWithChangedColors_LeavesFileUnchanged()
    {
        var content = DarkContent.Replace("#1E1E1E", "#000000", StringComparison.Ordinal);
        WriteTheme("Dark", content);

        ThemeModule.Load(_folder.Path, "Dark");

        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(ThemePath("Dark")));
    }

    [Theory]
    [InlineData("Nord", "#EBCB8B")]
    [InlineData("Ocean", "#eceff4")]
    public void Load_FileWithLowerCaseHex_ReturnsColorsAsWritten(string name, string notes)
    {
        WriteTheme(name, "{ \"Background\": \"#2e3440\", \"Text\": \"#eceff4\", \"Success\": \"#a3Be8c\", \"Error\": \"#bf616a\" }");

        var result = ThemeModule.Load(_folder.Path, name);

        Assert.Equal(new ThemeLoad(new Theme("#2e3440", "#eceff4", "#a3Be8c", "#bf616a", notes), false), result);
    }

    [Theory]
    [InlineData("Nord")]
    [InlineData("Ocean")]
    public void Load_FileWithLowerCaseHex_LeavesFileUnchanged(string name)
    {
        const string content = "{ \"Background\": \"#2e3440\", \"Text\": \"#eceff4\", \"Success\": \"#a3Be8c\", \"Error\": \"#bf616a\" }";
        WriteTheme(name, content);

        ThemeModule.Load(_folder.Path, name);

        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(ThemePath(name)));
    }

    [Theory]
    [InlineData("Nord", "#EBCB8B")]
    [InlineData("Ocean", "#E0E0E0")]
    public void Load_FileWithUnknownFields_ReturnsFileColors(string name, string notes)
    {
        WriteTheme(name, "{ \"Name\": \"été\", \"Background\": \"#102030\", \"Text\": \"#E0E0E0\", \"Success\": \"#00AA00\", \"Error\": \"#AA0000\", \"Border\": 3 }");

        var result = ThemeModule.Load(_folder.Path, name);

        Assert.Equal(new ThemeLoad(new Theme("#102030", "#E0E0E0", "#00AA00", "#AA0000", notes), false), result);
    }

    [Theory]
    [InlineData("Nord")]
    [InlineData("Ocean")]
    public void Load_FileWithUnknownFields_LeavesFileUnchanged(string name)
    {
        const string content = "{ \"Name\": \"été\", \"Background\": \"#102030\", \"Text\": \"#E0E0E0\", \"Success\": \"#00AA00\", \"Error\": \"#AA0000\", \"Border\": 3 }";
        WriteTheme(name, content);

        ThemeModule.Load(_folder.Path, name);

        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(ThemePath(name)));
    }

    [Theory]
    [InlineData("Nord", "#EBCB8B")]
    [InlineData("Ocean", "#E0E0E0")]
    public void Load_FileWithBom_ReturnsFileColors(string name, string notes)
    {
        WriteThemeWithBom(name, OceanContent);

        var result = ThemeModule.Load(_folder.Path, name);

        Assert.Equal(new ThemeLoad(new Theme("#102030", "#E0E0E0", "#00AA00", "#AA0000", notes), false), result);
    }

    [Theory]
    [InlineData("Nord")]
    [InlineData("Ocean")]
    public void Load_FileWithBom_LeavesFileUnchanged(string name)
    {
        WriteThemeWithBom(name, OceanContent);

        ThemeModule.Load(_folder.Path, name);

        Assert.Equal([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(OceanContent)], File.ReadAllBytes(ThemePath(name)));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_BuiltInFileMissingInReadOnlyThemesFolder_ReturnsBuiltInTheme()
    {
        _folder.MakeFolderReadOnly(_folder.CreateFolder(ThemesFolderName));

        var result = ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(new ThemeLoad(new Theme("#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B"), false), result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_BuiltInFileMissingInReadOnlyThemesFolder_CreatesNoFile()
    {
        _folder.MakeFolderReadOnly(_folder.CreateFolder(ThemesFolderName));

        ThemeModule.Load(_folder.Path, "Nord");

        Assert.False(File.Exists(ThemePath("Nord")));
    }

    [Fact]
    public void Load_CustomFileValid_ReturnsFileColors()
    {
        WriteTheme("Ocean", OceanContent);

        var result = ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Equal(new ThemeLoad(new Theme("#102030", "#E0E0E0", "#00AA00", "#AA0000", "#E0E0E0"), false), result);
    }

    [Fact]
    public void Load_CustomFileWithNotes_ReturnsFileNotes()
    {
        WriteTheme("Ocean", OceanWithNotesContent);

        var result = ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Equal(new ThemeLoad(new Theme("#102030", "#E0E0E0", "#00AA00", "#AA0000", "#C0A000"), false), result);
    }

    [Theory]
    [InlineData("Dark", "#FFD700")]
    [InlineData("Light", "#986801")]
    [InlineData("Blue", "#FFD700")]
    [InlineData("SolarizedDark", "#B58900")]
    [InlineData("Nord", "#EBCB8B")]
    [InlineData("Gruvbox", "#FABD2F")]
    [InlineData("Dracula", "#F1FA8C")]
    [InlineData("Monokai", "#E6DB74")]
    [InlineData("Latte", "#A0620F")]
    [InlineData("Paper", "#8A5A12")]
    public void Load_BuiltInNamedFileWithoutNotes_ReturnsBuiltInNotes(string name, string notes)
    {
        WriteTheme(name, OceanContent);

        var result = ThemeModule.Load(_folder.Path, name);

        Assert.Equal(new ThemeLoad(new Theme("#102030", "#E0E0E0", "#00AA00", "#AA0000", notes), false), result);
    }

    [Fact]
    public void Load_BuiltInFileWithoutNotes_LeavesFileUnchanged()
    {
        WriteTheme("Dark", DarkWithoutNotesContent);

        ThemeModule.Load(_folder.Path, "Dark");

        Assert.Equal(Encoding.UTF8.GetBytes(DarkWithoutNotesContent), File.ReadAllBytes(ThemePath("Dark")));
    }

    [Fact]
    public void Load_BuiltInNamedFileWithNotes_ReturnsFileNotes()
    {
        WriteTheme("Nord", OceanWithNotesContent);

        var result = ThemeModule.Load(_folder.Path, "Nord");

        Assert.Equal(new ThemeLoad(new Theme("#102030", "#E0E0E0", "#00AA00", "#AA0000", "#C0A000"), false), result);
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void Load_CustomFileInvalid_ReturnsHardCodedDarkAndCustomInvalid(string content)
    {
        WriteTheme("Ocean", content);

        var result = ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Equal(new ThemeLoad(HardCodedDark, true), result);
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void Load_CustomFileInvalid_LeavesFileUnchanged(string content)
    {
        WriteTheme("Ocean", content);

        ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(ThemePath("Ocean")));
    }

    [Theory]
    [MemberData(nameof(InvalidTextContents))]
    public void Load_CustomFileWithInvalidTextInColor_ReturnsHardCodedDarkAndCustomInvalid(byte[] content)
    {
        WriteThemeBytes("Ocean", content);

        var result = ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Equal(new ThemeLoad(HardCodedDark, true), result);
    }

    [Fact]
    public void Load_CustomFileInvalidWithChangedDarkFile_ReturnsHardCodedDark()
    {
        WriteTheme("Dark", DarkContent.Replace("#1E1E1E", "#000000", StringComparison.Ordinal));
        WriteTheme("Ocean", "not json");

        var result = ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Equal(new ThemeLoad(HardCodedDark, true), result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_CustomFileUnreadable_ReturnsHardCodedDarkAndCustomInvalid()
    {
        _folder.CreateFolder(ThemesFolderName);
        _folder.CreateUnreadableFile(OceanContent, ThemesFolderName + "/Ocean.json");

        var result = ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Equal(new ThemeLoad(HardCodedDark, true), result);
    }

    [Fact]
    public void Load_CustomFileIsFolder_ReturnsHardCodedDarkAndCustomInvalid()
    {
        _folder.CreateFolder(ThemesFolderName + "/Ocean.json");

        var result = ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Equal(new ThemeLoad(HardCodedDark, true), result);
    }

    [Fact]
    public void Load_CustomFileMissing_ReturnsHardCodedDarkAndCustomInvalid()
    {
        _folder.CreateFolder(ThemesFolderName);

        var result = ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Equal(new ThemeLoad(HardCodedDark, true), result);
    }

    [Fact]
    public void Load_CustomFileMissing_CreatesNoFile()
    {
        var themesFolder = _folder.CreateFolder(ThemesFolderName);

        ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Empty(Directory.EnumerateFileSystemEntries(themesFolder));
    }

    [Fact]
    public void Load_CustomFileMissingWithThemesFolderMissing_CreatesNothing()
    {
        var configurationFolder = _folder.CreateFolder("configuration");

        ThemeModule.Load(_folder.Path, "Ocean");

        Assert.Empty(Directory.EnumerateFileSystemEntries(configurationFolder));
    }

    [Theory]
    [InlineData("Dark", "#1E1E1E", "#FFFFFF", "#4EC94E", "#F14C4C", "#FFD700")]
    [InlineData("Light", "#FFFFFF", "#1E1E1E", "#107C10", "#C50F1F", "#986801")]
    [InlineData("Blue", "#012456", "#FFFFFF", "#3BD16F", "#FF6B6B", "#FFD700")]
    [InlineData("SolarizedDark", "#002B36", "#93A1A1", "#859900", "#DC322F", "#B58900")]
    [InlineData("Nord", "#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A", "#EBCB8B")]
    [InlineData("Gruvbox", "#282828", "#EBDBB2", "#B8BB26", "#FB4934", "#FABD2F")]
    [InlineData("Dracula", "#282A36", "#F8F8F2", "#50FA7B", "#FF5555", "#F1FA8C")]
    [InlineData("Monokai", "#272822", "#F8F8F2", "#A6E22E", "#F92672", "#E6DB74")]
    [InlineData("Latte", "#EFF1F5", "#4C4F69", "#2E7D1F", "#D20F39", "#A0620F")]
    [InlineData("Paper", "#F7F0E1", "#433422", "#3F6B2A", "#A33A2B", "#8A5A12")]
    public void RestoreBuiltIns_ThemesFolderMissing_CreatesFileInSpecLayout(string name, string background, string text, string success, string error, string notes)
    {
        _folder.CreateFolder("configuration");

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(Layout(background, text, success, error, notes)), File.ReadAllBytes(ThemePath(name)));
    }

    [Fact]
    public void RestoreBuiltIns_ThemesFolderMissing_CreatesOnlyTenBuiltInFiles()
    {
        _folder.CreateFolder("configuration");

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(
            ["Blue.json", "Dark.json", "Dracula.json", "Gruvbox.json", "Latte.json", "Light.json", "Monokai.json", "Nord.json", "Paper.json", "SolarizedDark.json"],
            ThemeFileNames());
    }

    [Fact]
    public void RestoreBuiltIns_EmptyThemesFolder_CreatesOnlyTenBuiltInFiles()
    {
        _folder.CreateFolder(ThemesFolderName);

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(
            ["Blue.json", "Dark.json", "Dracula.json", "Gruvbox.json", "Latte.json", "Light.json", "Monokai.json", "Nord.json", "Paper.json", "SolarizedDark.json"],
            ThemeFileNames());
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void RestoreBuiltIns_BuiltInFileInvalid_RewritesFileInSpecLayout(string content)
    {
        WriteTheme("Nord", content);

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(NordContent), File.ReadAllBytes(ThemePath("Nord")));
    }

    [Theory]
    [MemberData(nameof(InvalidTextContents))]
    public void RestoreBuiltIns_BuiltInFileWithInvalidTextInColor_RewritesFileInSpecLayout(byte[] content)
    {
        WriteThemeBytes("Nord", content);

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(NordContent), File.ReadAllBytes(ThemePath("Nord")));
    }

    [Fact]
    public void RestoreBuiltIns_BuiltInFileWithChangedColors_LeavesFileUnchanged()
    {
        var content = DarkContent.Replace("#1E1E1E", "#000000", StringComparison.Ordinal);
        WriteTheme("Dark", content);

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(ThemePath("Dark")));
    }

    [Fact]
    public void RestoreBuiltIns_BuiltInFileWithoutNotes_LeavesFileUnchanged()
    {
        WriteTheme("Dark", DarkWithoutNotesContent);

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(DarkWithoutNotesContent), File.ReadAllBytes(ThemePath("Dark")));
    }

    [Fact]
    public void RestoreBuiltIns_BuiltInFileWithBom_LeavesFileUnchanged()
    {
        WriteThemeWithBom("Nord", NordContent);

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(NordContent)], File.ReadAllBytes(ThemePath("Nord")));
    }

    [Fact]
    public void RestoreBuiltIns_BuiltInFileMissing_CreatesItBesideOtherFiles()
    {
        WriteTheme("Dark", DarkContent);

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(NordContent), File.ReadAllBytes(ThemePath("Nord")));
    }

    [Fact]
    public void RestoreBuiltIns_CustomFileValid_LeavesFileUnchanged()
    {
        WriteTheme("Ocean", OceanContent);

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(OceanContent), File.ReadAllBytes(ThemePath("Ocean")));
    }

    [Fact]
    public void RestoreBuiltIns_CustomFileInvalid_LeavesFileUnchanged()
    {
        WriteTheme("Ocean", "not json");

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes("not json"), File.ReadAllBytes(ThemePath("Ocean")));
    }

    [Fact]
    public void RestoreBuiltIns_BuiltInFileIsFolder_DoesNotThrow()
    {
        _folder.CreateFolder(ThemesFolderName + "/Nord.json");

        var exception = Record.Exception(() => ThemeModule.RestoreBuiltIns(_folder.Path));

        Assert.Null(exception);
    }

    [Fact]
    public void RestoreBuiltIns_BuiltInFileIsFolder_WritesOtherBuiltInFiles()
    {
        _folder.CreateFolder(ThemesFolderName + "/Nord.json");

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Equal(Encoding.UTF8.GetBytes(DarkContent), File.ReadAllBytes(ThemePath("Dark")));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RestoreBuiltIns_ReadOnlyThemesFolder_DoesNotThrow()
    {
        _folder.MakeFolderReadOnly(_folder.CreateFolder(ThemesFolderName));

        var exception = Record.Exception(() => ThemeModule.RestoreBuiltIns(_folder.Path));

        Assert.Null(exception);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RestoreBuiltIns_ReadOnlyThemesFolder_CreatesNoFile()
    {
        var themesFolder = _folder.CreateFolder(ThemesFolderName);
        _folder.MakeFolderReadOnly(themesFolder);

        ThemeModule.RestoreBuiltIns(_folder.Path);

        Assert.Empty(Directory.EnumerateFileSystemEntries(themesFolder));
    }

    [Theory]
    [InlineData("truecolor")]
    [InlineData("24bit")]
    public void IsTrueColor_SpecColorTermWithoutWtSession_ReturnsTrue(string colorTerm)
    {
        var result = ThemeModule.IsTrueColor(colorTerm, null);

        Assert.True(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("TrueColor")]
    [InlineData("256color")]
    [InlineData(" truecolor")]
    public void IsTrueColor_OtherColorTermWithoutWtSession_ReturnsFalse(string? colorTerm)
    {
        var result = ThemeModule.IsTrueColor(colorTerm, null);

        Assert.False(result);
    }

    [Theory]
    [InlineData(null, "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0")]
    [InlineData("256color", "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0")]
    [InlineData("", "1")]
    [InlineData("truecolor", "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0")]
    public void IsTrueColor_NonEmptyWtSession_ReturnsTrue(string? colorTerm, string wtSession)
    {
        var result = ThemeModule.IsTrueColor(colorTerm, wtSession);

        Assert.True(result);
    }

    [Theory]
    [InlineData("truecolor")]
    [InlineData("24bit")]
    public void IsTrueColor_SpecColorTermWithEmptyWtSession_ReturnsTrue(string colorTerm)
    {
        var result = ThemeModule.IsTrueColor(colorTerm, "");

        Assert.True(result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("256color")]
    public void IsTrueColor_OtherColorTermWithEmptyWtSession_ReturnsFalse(string? colorTerm)
    {
        var result = ThemeModule.IsTrueColor(colorTerm, "");

        Assert.False(result);
    }

    [Theory]
    [InlineData("#000000", 16)]
    [InlineData("#FFFFFF", 231)]
    [InlineData("#FF0000", 196)]
    [InlineData("#5F87AF", 67)]
    public void Nearest256_ExactCubeColor_ReturnsCubeIndex(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#080808", 232)]
    [InlineData("#EEEEEE", 255)]
    [InlineData("#808080", 244)]
    public void Nearest256_ExactGray_ReturnsGrayIndex(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#5f87af", 67)]
    [InlineData("#ebdbb2", 187)]
    [InlineData("#1e1e1e", 234)]
    public void Nearest256_LowerCaseHex_ReturnsSameIndexAsUpperCase(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#040404", 16)]
    [InlineData("#0D0D0D", 232)]
    [InlineData("#EBDBB2", 187)]
    public void Nearest256_TieBetweenEntries_ReturnsLowestIndex(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#1E1E1E", 234)]
    [InlineData("#FFFFFF", 231)]
    [InlineData("#4EC94E", 77)]
    [InlineData("#F14C4C", 203)]
    [InlineData("#107C10", 28)]
    [InlineData("#C50F1F", 160)]
    [InlineData("#012456", 17)]
    [InlineData("#3BD16F", 77)]
    [InlineData("#FF6B6B", 203)]
    [InlineData("#002B36", 234)]
    [InlineData("#93A1A1", 247)]
    [InlineData("#859900", 100)]
    [InlineData("#DC322F", 166)]
    [InlineData("#2E3440", 237)]
    [InlineData("#ECEFF4", 255)]
    [InlineData("#A3BE8C", 144)]
    [InlineData("#BF616A", 131)]
    [InlineData("#282828", 235)]
    [InlineData("#B8BB26", 142)]
    [InlineData("#FB4934", 203)]
    [InlineData("#282A36", 236)]
    [InlineData("#F8F8F2", 255)]
    [InlineData("#50FA7B", 84)]
    [InlineData("#FF5555", 203)]
    [InlineData("#272822", 235)]
    [InlineData("#A6E22E", 148)]
    [InlineData("#F92672", 197)]
    public void Nearest256_BuiltInThemeColor_ReturnsNearestIndex(string color, int expected)
    {
        var result = ThemeModule.Nearest256(color);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#F14C4C", "\u001b[38;2;241;76;76m")]
    [InlineData("#f14c4c", "\u001b[38;2;241;76;76m")]
    [InlineData("#000000", "\u001b[38;2;0;0;0m")]
    public void Foreground_TrueColor_ReturnsRgbSequence(string color, string expected)
    {
        var result = ThemeModule.Foreground(color, trueColor: true);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#1E1E1E", "\u001b[48;2;30;30;30m")]
    [InlineData("#1e1e1e", "\u001b[48;2;30;30;30m")]
    [InlineData("#012456", "\u001b[48;2;1;36;86m")]
    public void Background_TrueColor_ReturnsRgbSequence(string color, string expected)
    {
        var result = ThemeModule.Background(color, trueColor: true);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#FFFFFF", "\u001b[38;5;231m")]
    [InlineData("#F14C4C", "\u001b[38;5;203m")]
    [InlineData("#ebdbb2", "\u001b[38;5;187m")]
    public void Foreground_256Colors_ReturnsPaletteSequence(string color, string expected)
    {
        var result = ThemeModule.Foreground(color, trueColor: false);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#FFFFFF", "\u001b[48;5;231m")]
    [InlineData("#1E1E1E", "\u001b[48;5;234m")]
    [InlineData("#012456", "\u001b[48;5;17m")]
    public void Background_256Colors_ReturnsPaletteSequence(string color, string expected)
    {
        var result = ThemeModule.Background(color, trueColor: false);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#1E1E1E", "#FFFFFF", "#9A9A9A")]
    [InlineData("#FFFFFF", "#1E1E1E", "#838383")]
    [InlineData("#002B36", "#93A1A1", "#516C71")]
    [InlineData("#000000", "#FFFFFF", "#8C8C8C")]
    public void Muted_ThemeColors_ReturnsWeightedMixOfTextAndBackground(string background, string text, string expected)
    {
        var theme = new Theme(background, text, "#4EC94E", "#F14C4C", "#FFD700");

        var result = ThemeModule.Muted(theme);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("#0A0A0A", "#000000", "#050505")]
    [InlineData("#2E3440", "#ECEFF4", "#979BA3")]
    public void Muted_ChannelEndsInHalf_RoundsHalfUp(string background, string text, string expected)
    {
        var theme = new Theme(background, text, "#4EC94E", "#F14C4C", "#FFD700");

        var result = ThemeModule.Muted(theme);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Muted_LowerCaseThemeColors_ReturnsSameColorAsUpperCase()
    {
        var theme = new Theme("#1e1e1e", "#ffffff", "#4ec94e", "#f14c4c", "#ffd700");

        var result = ThemeModule.Muted(theme);

        Assert.Equal("#9A9A9A", result);
    }

    [Fact]
    public void Reset_ReturnsResetSequence()
    {
        var result = ThemeModule.Reset;

        Assert.Equal("\u001b[0m", result);
    }

    private static string Layout(string background, string text, string success, string error, string notes) =>
        "{\n" +
        $"  \"Background\": \"{background}\",\n" +
        $"  \"Text\": \"{text}\",\n" +
        $"  \"Success\": \"{success}\",\n" +
        $"  \"Error\": \"{error}\",\n" +
        $"  \"Notes\": \"{notes}\"\n" +
        "}\n";

    private string ThemePath(string name) => Path.Combine(_folder.Path, ThemesFolderName, name + ".json");

    private string[] ThemeFileNames() =>
        [.. Directory.EnumerateFileSystemEntries(Path.Combine(_folder.Path, ThemesFolderName)).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];

    private void WriteTheme(string name, string content)
    {
        _folder.CreateFolder(ThemesFolderName);
        _folder.CreateFile(content, ThemesFolderName + "/" + name + ".json");
    }

    private void WriteThemeBytes(string name, byte[] content)
    {
        _folder.CreateFolder(ThemesFolderName);
        _folder.CreateFile(content, ThemesFolderName + "/" + name + ".json");
    }

    private void WriteThemeWithBom(string name, string content)
    {
        _folder.CreateFolder(ThemesFolderName);
        _folder.CreateFileWithBom(content, ThemesFolderName + "/" + name + ".json");
    }
}
