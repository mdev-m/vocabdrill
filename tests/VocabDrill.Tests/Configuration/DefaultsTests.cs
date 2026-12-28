using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class DefaultsTests
{
    private const string ExpectedConfigText =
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

    [Fact]
    public void DefaultConfig_ReturnsSpecDefaultValues()
    {
        var config = Defaults.DefaultConfig;

        Assert.Equal(ExpectedConfig.Default, config);
    }

    [Fact]
    public void ConfigText_ReturnsExactDefaultJsonText()
    {
        var text = Defaults.ConfigText;

        Assert.Equal(ExpectedConfigText, text, StringComparer.Ordinal);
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
    public void BuiltInThemes_ThemeName_HasSpecColors(string name, string background, string text, string success, string error, string notes)
    {
        var theme = Assert.Single(Defaults.BuiltInThemes, pair => pair.Key == name).Value;

        Assert.Equal(new Theme(background, text, success, error, notes), theme);
    }

    [Fact]
    public void BuiltInThemes_Names_AreInSpecOrder()
    {
        var names = Defaults.BuiltInThemes.Select(pair => pair.Key);

        Assert.Equal(["Dark", "Light", "Blue", "SolarizedDark", "Nord", "Gruvbox", "Dracula", "Monokai", "Latte", "Paper"], names);
    }
}
