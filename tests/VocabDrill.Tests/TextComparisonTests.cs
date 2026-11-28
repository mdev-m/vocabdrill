namespace VocabDrill.Tests;

public sealed class TextComparisonTests
{
    [Theory]
    [InlineData("bonjour", "Bonjour")]
    [InlineData("J'ai un chien", "  j'ai  un chien ")]
    [InlineData("café", "café")]
    public void Matches_SpecMatchingAnswer_ReturnsTrue(string expected, string actual)
    {
        Assert.True(TextComparison.Matches(expected, actual));
    }

    [Theory]
    [InlineData("café", "cafe")]
    [InlineData("garçon", "garcon")]
    public void Matches_AnswerWithoutDiacritic_ReturnsFalse(string expected, string actual)
    {
        Assert.False(TextComparison.Matches(expected, actual));
    }

    [Fact]
    public void Matches_EmptyAnswer_ReturnsFalse()
    {
        Assert.False(TextComparison.Matches("bonjour", ""));
    }

    [Fact]
    public void Matches_UpperCaseCedilla_ReturnsTrue()
    {
        Assert.True(TextComparison.Matches("garçon", "GARÇON"));
    }

    [Fact]
    public void Matches_UpperCaseAcuteAccent_ReturnsTrue()
    {
        Assert.True(TextComparison.Matches("été", "ÉTÉ"));
    }

    [Fact]
    public void Matches_NfcTranslationAndNfdAnswer_ReturnsTrue()
    {
        Assert.True(TextComparison.Matches("café", "café"));
    }

    [Theory]
    [InlineData("J'ai\tun chien")]
    [InlineData("J'ai un chien")]
    [InlineData("J'ai \t  un chien")]
    [InlineData(" J'ai un chien\t")]
    public void Matches_AnswerWithTabOrNonBreakingSpace_ReturnsTrue(string actual)
    {
        Assert.True(TextComparison.Matches("J'ai un chien", actual));
    }

    [Fact]
    public void Matches_TranslationWithStrayWhitespace_ReturnsTrue()
    {
        Assert.True(TextComparison.Matches("  J'ai  un\tchien ", "J'ai un chien"));
    }

    [Fact]
    public void Matches_AnswerWithSpaceInsideWord_ReturnsFalse()
    {
        Assert.False(TextComparison.Matches("bonjour", "bon jour"));
    }

    [Fact]
    public void Matches_DifferentWord_ReturnsFalse()
    {
        Assert.False(TextComparison.Matches("chat", "chien"));
    }

    [Fact]
    public void Matches_GraveInsteadOfAcuteAccent_ReturnsFalse()
    {
        Assert.False(TextComparison.Matches("été", "ètè"));
    }
}
