using System.Globalization;

namespace VocabDrill.Tests;

public sealed class MenuLayoutTests
{
    [Fact]
    public void HeaderLine_Always_ReturnsColumnTitles()
    {
        var header = MenuBuilder.HeaderLine();

        Assert.Equal(
            "No.    File name                                              Words  Completions",
            header,
            StringComparer.Ordinal);
    }

    [Fact]
    public void HeaderLine_Always_IsEightyCharactersLong()
    {
        var header = MenuBuilder.HeaderLine();

        Assert.Equal(80, header.Length);
    }

    [Fact]
    public void Underline_Always_ReturnsEightyUnderscores()
    {
        var underline = MenuBuilder.Underline();

        Assert.Equal(
            "________________________________________________________________________________",
            underline,
            StringComparer.Ordinal);
    }

    [Theory]
    [InlineData(1, "greetings", 24, 3, "1      greetings                                              24     3")]
    [InlineData(3, "irregular verbs", 112, 1, "3      irregular verbs                                        112    1")]
    public void RowLine_LayoutExampleRow_ReturnsAlignedColumnsWithoutTrailingSpaces(
        int number, string name, int words, int completions, string expected)
    {
        var line = MenuBuilder.RowLine(Row(number, name, words, completions));

        Assert.Equal(expected, line, StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_FourDigitNumber_PadsNumberToFiveColumns()
    {
        var line = MenuBuilder.RowLine(Row(3000, "cat", 2, 0));

        Assert.Equal(
            "3000   cat                                                    2      0",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_FiveDigitWordsAndTenDigitCompletions_FillsTheirColumns()
    {
        var line = MenuBuilder.RowLine(Row(12, "summer", 99999, 2147483647));

        Assert.Equal(
            "12     summer                                                 99999  2147483647",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_NameOfFiftyThreeCharacters_KeepsWholeName()
    {
        var line = MenuBuilder.RowLine(Row(1, "summer holiday words from the french seaside villages", 24, 3));

        Assert.Equal(
            "1      summer holiday words from the french seaside villages  24     3",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_NameOfFiftyFourCharacters_CutsToFiftyTwoPlusEllipsis()
    {
        var line = MenuBuilder.RowLine(Row(1, "summer holiday words from all the french seaside towns", 24, 3));

        Assert.Equal(
            "1      summer holiday words from all the french seaside tow…  24     3",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_DecomposedShortName_PadsByUserPerceivedCharacters()
    {
        var line = MenuBuilder.RowLine(Row(1, "été", 24, 3));

        Assert.Equal(
            "1      été                                                    24     3",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_DecomposedNameOfFiftyThreeUserPerceivedCharacters_KeepsWholeName()
    {
        var line = MenuBuilder.RowLine(Row(1, "summer holiday words from the french été seaside town", 24, 3));

        Assert.Equal(
            "1      summer holiday words from the french été seaside town  24     3",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void RowLine_DecomposedNameOfFiftyFourUserPerceivedCharacters_CutsToFiftyTwoPlusEllipsis()
    {
        var line = MenuBuilder.RowLine(Row(1, "summer holiday words from the french seaside, étés été", 24, 3));

        Assert.Equal(
            "1      summer holiday words from the french seaside, étés é…  24     3",
            line,
            StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("French", "==================================== FRENCH ====================================")]
    [InlineData("Verbs 1", "=================================== VERBS 1 ====================================")]
    public void SeparatorLine_CategorySeparatorExample_ReturnsCenteredUpperCaseName(string category, string expected)
    {
        var line = MenuBuilder.SeparatorLine(category);

        Assert.Equal(expected, line, StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_LowerCaseAccentedName_UpperCasesAccents()
    {
        var line = MenuBuilder.SeparatorLine("été");

        Assert.Equal(
            "===================================== ÉTÉ ======================================",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_DecomposedName_CentersByUserPerceivedCharacters()
    {
        var line = MenuBuilder.SeparatorLine("été");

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
            line = MenuBuilder.SeparatorLine("Irregular verbs");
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
        var line = MenuBuilder.SeparatorLine("french verbs and nouns for the summer holiday at the seaside village of ni");

        Assert.Equal(
            "== FRENCH VERBS AND NOUNS FOR THE SUMMER HOLIDAY AT THE SEASIDE VILLAGE OF NI ==",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_NameOfSeventyFiveCharacters_CutsToSeventyThreePlusEllipsis()
    {
        var line = MenuBuilder.SeparatorLine("french verbs and nouns for the summer holiday at the seaside village of nic");

        Assert.Equal(
            "== FRENCH VERBS AND NOUNS FOR THE SUMMER HOLIDAY AT THE SEASIDE VILLAGE OF N… ==",
            line,
            StringComparer.Ordinal);
    }

    [Fact]
    public void SeparatorLine_DecomposedNameOfSeventyFiveUserPerceivedCharacters_CutsToSeventyThreePlusEllipsis()
    {
        var line = MenuBuilder.SeparatorLine("french verbs and nouns for the summer holiday at the seaside villages été a");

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
    public void SeparatorLine_AnyName_IsEightyUserPerceivedCharactersLong(string category)
    {
        var line = MenuBuilder.SeparatorLine(category);

        Assert.Equal(80, new StringInfo(line).LengthInTextElements);
    }

    private static MenuRow Row(int number, string name, int words, int completions) =>
        new(number, new MenuFile($"/content/{name}.txt", name, null), words, completions);
}
