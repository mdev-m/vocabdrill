namespace VocabDrill.Tests;

public sealed class SelectionCriteriaTests
{
    [Fact]
    public void For_Pronunciation_ReturnsCriteriaWithoutSuccessRate()
    {
        var criteria = SelectionCriteria.For(ExerciseType.Pronunciation);

        Assert.Equal(
            [
                SelectionCriterion.NewOnly,
                SelectionCriterion.LeastPracticed,
                SelectionCriterion.NotPracticedForLong,
                SelectionCriterion.ChosenVocabularies,
            ],
            criteria);
    }

    [Theory]
    [InlineData("Translation")]
    [InlineData("Writing")]
    [InlineData(null)]
    public void For_OtherTypeOrCombined_ReturnsAllCriteriaInOrder(string? type)
    {
        var criteria = SelectionCriteria.For(type is null ? null : Enum.Parse<ExerciseType>(type));

        Assert.Equal(
            [
                SelectionCriterion.Recommended,
                SelectionCriterion.Weakest,
                SelectionCriterion.LeastPracticed,
                SelectionCriterion.NotPracticedForLong,
                SelectionCriterion.NewOnly,
                SelectionCriterion.ReviewKnown,
                SelectionCriterion.ChosenVocabularies,
            ],
            criteria);
    }
}
