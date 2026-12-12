namespace VocabDrill.Tests;

public sealed class WindowsVoicesTests
{
    [Theory]
    [InlineData("fr-FR", "fr_FR")]
    [InlineData("en-US", "en_US")]
    [InlineData("fr-CA", "fr_CA")]
    public void LocaleOf_CultureNameWithHyphen_ReplacesHyphenWithUnderscore(string cultureName, string expected)
    {
        var result = WindowsVoices.LocaleOf(cultureName);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void LocaleOf_CultureNameWithUnderscore_ReturnsItUnchanged()
    {
        var result = WindowsVoices.LocaleOf("fr_FR");

        Assert.Equal("fr_FR", result);
    }

    [Fact]
    public void LocaleOf_EmptyCultureName_ReturnsEmpty()
    {
        var result = WindowsVoices.LocaleOf("");

        Assert.Equal("", result);
    }
}
