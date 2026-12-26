namespace VocabDrill.Tests;

public sealed class PracticeTypesTests
{
    [Fact]
    public void Visible_EmptyPool_ReturnsNoTypes()
    {
        var types = PracticeTypes.Visible([]);

        Assert.Empty(types);
    }

    [Fact]
    public void Visible_SeveralExercisesOfEachType_ReturnsEachTypeOnceInTermOrder()
    {
        var types = PracticeTypes.Visible(
            [
                Candidate(1, ExerciseType.Writing),
                Candidate(2, ExerciseType.Pronunciation),
                Candidate(3, ExerciseType.Translation),
                Candidate(4, ExerciseType.Pronunciation),
                Candidate(5, ExerciseType.Translation),
            ]);

        Assert.Equal([ExerciseType.Translation, ExerciseType.Pronunciation, ExerciseType.Writing], types);
    }

    private static SelectionCandidate Candidate(long id, ExerciseType type) =>
        new(new PracticeItem(id, new Exercise("cat", "chat", type: type), SpokenSide.Translation), 1, null, 0d, 0, null);
}
