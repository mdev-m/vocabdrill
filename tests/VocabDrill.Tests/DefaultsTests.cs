using System.Text.Json;

namespace VocabDrill.Tests;

public sealed class DefaultsTests
{
    private const string ExpectedConfigText =
        "{\n" +
        "  \"WordRepetitionsAmount\": 5,\n" +
        "  \"FileCompletionsForSuccess\": 3,\n" +
        "  \"Theme\": \"Dark\",\n" +
        "  \"TargetLanguage\": \"en_US\",\n" +
        "  \"Voice\": \"\"\n" +
        "}\n";

    [Fact]
    public void DefaultConfig_ReturnsSpecDefaultValues()
    {
        var config = Defaults.DefaultConfig;

        Assert.Equal(new Config(5, 3, "Dark", "en_US", ""), config);
    }

    [Fact]
    public void ConfigText_ReturnsExactDefaultJsonText()
    {
        var text = Defaults.ConfigText;

        Assert.Equal(ExpectedConfigText, text, StringComparer.Ordinal);
    }

    [Fact]
    public void ConfigText_ParsedAsJson_ContainsDefaultValues()
    {
        using var document = JsonDocument.Parse(Defaults.ConfigText);

        var root = document.RootElement;
        Assert.Equal(5, root.GetProperty("WordRepetitionsAmount").GetInt32());
        Assert.Equal(3, root.GetProperty("FileCompletionsForSuccess").GetInt32());
        Assert.Equal("Dark", root.GetProperty("Theme").GetString());
        Assert.Equal("en_US", root.GetProperty("TargetLanguage").GetString());
        Assert.Equal("", root.GetProperty("Voice").GetString());
    }

    [Theory]
    [InlineData("Dark", "#1E1E1E", "#FFFFFF", "#4EC94E", "#F14C4C")]
    [InlineData("Light", "#FFFFFF", "#1E1E1E", "#107C10", "#C50F1F")]
    [InlineData("Blue", "#012456", "#FFFFFF", "#3BD16F", "#FF6B6B")]
    [InlineData("SolarizedDark", "#002B36", "#93A1A1", "#859900", "#DC322F")]
    [InlineData("Nord", "#2E3440", "#ECEFF4", "#A3BE8C", "#BF616A")]
    [InlineData("Gruvbox", "#282828", "#EBDBB2", "#B8BB26", "#FB4934")]
    [InlineData("Dracula", "#282A36", "#F8F8F2", "#50FA7B", "#FF5555")]
    [InlineData("Monokai", "#272822", "#F8F8F2", "#A6E22E", "#F92672")]
    public void BuiltInThemes_ThemeName_HasSpecColors(string name, string background, string text, string success, string error)
    {
        var theme = Assert.Single(Defaults.BuiltInThemes, pair => pair.Key == name).Value;

        Assert.Equal(new Theme(background, text, success, error), theme);
    }

    [Fact]
    public void BuiltInThemes_Names_AreInSpecOrder()
    {
        var names = Defaults.BuiltInThemes.Select(pair => pair.Key);

        Assert.Equal(["Dark", "Light", "Blue", "SolarizedDark", "Nord", "Gruvbox", "Dracula", "Monokai"], names);
    }
}
