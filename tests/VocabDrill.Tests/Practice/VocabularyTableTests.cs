namespace VocabDrill.Tests;

public sealed class VocabularyTableTests
{
    private const string Separator = "================================== VOCABULARY ==================================";

    [Fact]
    public void Render_VocabularyExample_ReturnsSeparatorAlignedRowsAndEmptyLine()
    {
        var lines = VocabularyTable.Render([new Exercise("a sofa", "un canapé"), new Exercise("a chair", "une chaise")]);

        Assert.Equal(
            [Separator, "a sofa   un canapé", "a chair  une chaise", string.Empty],
            lines,
            StringComparer.Ordinal);
    }

    [Fact]
    public void Render_SingleExercise_SeparatesOriginalAndTranslationWithTwoSpaces()
    {
        var lines = VocabularyTable.Render([new Exercise("cat", "chat")]);

        Assert.Equal([Separator, "cat  chat", string.Empty], lines, StringComparer.Ordinal);
    }

    [Fact]
    public void Render_DuplicateExercisesOutOfAlphabeticalOrder_KeepsFileOrderAndDuplicates()
    {
        var lines = VocabularyTable.Render(
        [
            new Exercise("dog", "chien"),
            new Exercise("cat", "chat"),
            new Exercise("dog", "chien"),
        ]);

        Assert.Equal(
            [Separator, "dog  chien", "cat  chat", "dog  chien", string.Empty],
            lines,
            StringComparer.Ordinal);
    }

    [Fact]
    public void Render_DecomposedAccentInLongestOriginal_MeasuresColumnInUserPerceivedCharacters()
    {
        var lines = VocabularyTable.Render([new Exercise("cafe\u0301", "un café"), new Exercise("tea", "du thé")]);

        Assert.Equal(
            [Separator, "cafe\u0301  un café", "tea   du thé", string.Empty],
            lines,
            StringComparer.Ordinal);
    }

    [Fact]
    public void Render_DecomposedAccentInShorterOriginal_PadsInUserPerceivedCharacters()
    {
        var lines = VocabularyTable.Render([new Exercise("cafe\u0301", "un café"), new Exercise("a dog", "un chien")]);

        Assert.Equal(
            [Separator, "cafe\u0301   un café", "a dog  un chien", string.Empty],
            lines,
            StringComparer.Ordinal);
    }

    [Fact]
    public void Render_LineLongerThanLayoutWidth_KeepsWholeText()
    {
        var lines = VocabularyTable.Render(
        [
            new Exercise(
                "the old wooden chair next to the big blue sofa in the living room",
                "la vieille chaise en bois à côté du grand canapé bleu dans le salon"),
        ]);

        Assert.Equal(
            [
                Separator,
                "the old wooden chair next to the big blue sofa in the living room  la vieille chaise en bois à côté du grand canapé bleu dans le salon",
                string.Empty,
            ],
            lines,
            StringComparer.Ordinal);
    }
}
