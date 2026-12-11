using System.Globalization;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class TextLayoutTests
{
    [Fact]
    public void Underline_Always_ReturnsEightyUnderscores()
    {
        var underline = TextLayout.Underline();

        Assert.Equal(
            "________________________________________________________________________________",
            underline,
            StringComparer.Ordinal);
    }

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

    [Fact]
    public void Wrap_NotesLineExampleOfHundredCharacters_BreaksAtSpaceInColumnSeventyFive()
    {
        var lines = TextLayout.Wrap(NotesText.SummerTheory + " " + NotesText.Everywhere, 80);

        Assert.Equal([NotesText.SummerTheory, NotesText.Everywhere], lines);
    }

    [Fact]
    public void Wrap_NotesLineExampleOfHundredCharacters_ReturnsLinesOfSeventyFourAndTwentyFive()
    {
        var lines = TextLayout.Wrap(NotesText.SummerTheory + " " + NotesText.Everywhere, 80);

        Assert.Equal([74, 25], lines.Select(TextLayout.Length));
    }

    [Theory]
    [InlineData("Window in a house")]
    [InlineData("The French word for summer is été and it is a masculine noun: un été chaud today")]
    public void Wrap_LineOfEightyCharactersOrFewer_ReturnsLineUnchanged(string line)
    {
        var lines = TextLayout.Wrap(line, 80);

        Assert.Equal([line], lines);
    }

    [Fact]
    public void Wrap_LineOfEightyOneCharactersWithSpaceInColumnEighty_BreaksAtThatSpace()
    {
        var first = new string('é', 79);

        var lines = TextLayout.Wrap(first + " " + "a", 80);

        Assert.Equal([first, "a"], lines);
    }

    [Fact]
    public void Wrap_LineWithSpaceInColumnEightyOne_BreaksAtThatSpace()
    {
        var first = new string('é', 80);

        var lines = TextLayout.Wrap(first + " a", 80);

        Assert.Equal([first, "a"], lines);
    }

    [Fact]
    public void Wrap_LongWordAfterSingleLeadingSpace_BreaksWordAtWidthKeepingLeadingSpace()
    {
        var lines = TextLayout.Wrap(" " + new string('é', 100), 80);

        Assert.Equal([" " + new string('é', 79), new string('é', 21)], lines);
    }

    [Fact]
    public void Wrap_EmptyLine_ReturnsOneEmptyLine()
    {
        var lines = TextLayout.Wrap(string.Empty, 80);

        Assert.Equal([string.Empty], lines);
    }

    [Fact]
    public void Wrap_LineWithLeadingSpaces_KeepsLeadingSpaces()
    {
        var lines = TextLayout.Wrap("    Plural: des fenêtres", 80);

        Assert.Equal(["    Plural: des fenêtres"], lines);
    }

    [Fact]
    public void Wrap_LongLineWithLeadingSpaces_KeepsLeadingSpacesOnFirstLine()
    {
        var lines = TextLayout.Wrap("  " + NotesText.SummerTheory + " " + NotesText.Everywhere, 80);

        Assert.Equal(["  " + NotesText.SummerTheory, NotesText.Everywhere], lines);
    }

    [Fact]
    public void Wrap_WordLongerThanWidth_BreaksWordAtWidth()
    {
        var lines = TextLayout.Wrap(new string('é', 100), 80);

        Assert.Equal([new string('é', 80), new string('é', 20)], lines);
    }

    [Fact]
    public void Wrap_WordLongerThanTwiceTheWidth_BreaksWordAtEveryWidth()
    {
        var lines = TextLayout.Wrap(new string('é', 170), 80);

        Assert.Equal([new string('é', 80), new string('é', 80), new string('é', 10)], lines);
    }

    [Fact]
    public void Wrap_LineLongerThanTwiceTheWidth_WrapsEveryContinuation()
    {
        var lines = TextLayout.Wrap(NotesText.SummerTheory + " " + NotesText.SummerTheory + " " + NotesText.Everywhere, 80);

        Assert.Equal([NotesText.SummerTheory + " The", NotesText.SummerTheory["The ".Length..], NotesText.Everywhere], lines);
    }

    [Fact]
    public void Wrap_DoubleSpaceBeforeBreak_KeepsDoubleSpace()
    {
        var first = "Summer:  " + new string('é', 65);

        var lines = TextLayout.Wrap(first + " " + NotesText.Everywhere, 80);

        Assert.Equal([first, NotesText.Everywhere], lines);
    }

    [Fact]
    public void Wrap_DecomposedLineOfEightyUserPerceivedCharacters_ReturnsLineUnchanged()
    {
        var line = string.Concat(Enumerable.Repeat("e\u0301", 80));

        var lines = TextLayout.Wrap(line, 80);

        Assert.Equal([line], lines);
    }

    [Fact]
    public void Wrap_DecomposedWordOfEightyOneUserPerceivedCharacters_BreaksAfterEightyCharacters()
    {
        var lines = TextLayout.Wrap(string.Concat(Enumerable.Repeat("e\u0301", 81)), 80);

        Assert.Equal([string.Concat(Enumerable.Repeat("e\u0301", 80)), "e\u0301"], lines);
    }

    [Fact]
    public void Wrap_DecomposedAccentsBeforeBreak_CountsUserPerceivedCharacters()
    {
        var first = string.Concat(Enumerable.Repeat("e\u0301", 74));

        var lines = TextLayout.Wrap(first + " " + NotesText.Everywhere, 80);

        Assert.Equal([first, NotesText.Everywhere], lines);
    }

    [Fact]
    public void Wrap_NarrowWidth_BreaksAfterLastSpaceThatFits()
    {
        var lines = TextLayout.Wrap("a cat and a dog", 7);

        Assert.Equal(["a cat", "and a", "dog"], lines);
    }
}
