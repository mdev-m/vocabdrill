using System.Globalization;

namespace VocabDrill.Tests;

public sealed class TextLayoutTests
{
    [Theory]
    [InlineData("French", "==================================== FRENCH ====================================")]
    [InlineData("Verbs 1", "=================================== VERBS 1 ====================================")]
    public void SeparatorLine_CategorySeparatorExample_ReturnsCenteredUpperCaseName(string title, string expected)
    {
        var line = TextLayout.SeparatorLine(title);

        Assert.Equal(expected, line, StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_LowerCaseAccentedName_UpperCasesAccents()
    {
        var line = TextLayout.SeparatorLine("été");

        Assert.Equal(
            "===================================== ÉTÉ ======================================",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_DecomposedName_CentersByUserPerceivedCharacters()
    {
        var line = TextLayout.SeparatorLine("été");

        Assert.Equal(
            "===================================== ÉTÉ ======================================",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_TurkishCurrentCulture_UpperCasesWithInvariantCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        string line;
        try
        {
            line = TextLayout.SeparatorLine("Irregular verbs");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        Assert.Equal(
            "=============================== IRREGULAR VERBS ================================",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_NameOfSeventyFourCharacters_KeepsWholeName()
    {
        var line = TextLayout.SeparatorLine("french verbs and nouns for the summer holiday at the seaside village of ni");

        Assert.Equal(
            "== FRENCH VERBS AND NOUNS FOR THE SUMMER HOLIDAY AT THE SEASIDE VILLAGE OF NI ==",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_NameOfSeventyFiveCharacters_CutsToSeventyThreePlusEllipsis()
    {
        var line = TextLayout.SeparatorLine("french verbs and nouns for the summer holiday at the seaside village of nic");

        Assert.Equal(
            "== FRENCH VERBS AND NOUNS FOR THE SUMMER HOLIDAY AT THE SEASIDE VILLAGE OF N… ==",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_DecomposedNameOfSeventyFiveUserPerceivedCharacters_CutsToSeventyThreePlusEllipsis()
    {
        var line = TextLayout.SeparatorLine("french verbs and nouns for the summer holiday at the seaside villages été a");

        Assert.Equal(
            "== FRENCH VERBS AND NOUNS FOR THE SUMMER HOLIDAY AT THE SEASIDE VILLAGES ÉTÉ… ==",
            line,
            StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("French")]
    [InlineData("Verbs 1")]
    [InlineData("été")]
    [InlineData("été")]
    [InlineData("french verbs and nouns for the summer holiday at the seaside village of ni")]
    [InlineData("french verbs and nouns for the summer holiday at the seaside village of nic")]
    [InlineData("french verbs and nouns for the summer holiday at the seaside villages été a")]
    public void SeparatorLine_AnyName_IsEightyUserPerceivedCharactersLong(string title)
    {
        var line = TextLayout.SeparatorLine(title);

        Assert.Equal(80, new StringInfo(line).LengthInTextElements);
    }

    [Theory]
    [InlineData("café", 4)]
    [InlineData("cafe\u0301", 4)]
    [InlineData("été", 3)]
    public void Length_ComposedOrDecomposedText_CountsUserPerceivedCharacters(string text, int expected)
    {
        var length = TextLayout.Length(text);

        Assert.Equal(expected, length);
    }

    [Fact]
    public void PadRight_DecomposedText_PadsByUserPerceivedCharacters()
    {
        var padded = TextLayout.PadRight("cafe\u0301", 7);

        Assert.Equal("cafe\u0301   ", padded, StringComparer.Ordinal);
    }
}
