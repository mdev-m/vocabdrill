namespace VocabDrill;

internal sealed class PracticeSession
{
    public PracticeSession(IReadOnlyList<Exercise> exercises, int repetitions)
    {
        throw new NotImplementedException();
    }

    public Exercise Current => throw new NotImplementedException();

    public bool IsFinished => throw new NotImplementedException();

    public bool AllShown => throw new NotImplementedException();

    public Exercise Next(Random random) => throw new NotImplementedException();

    public AnswerResult Answer(string input) => throw new NotImplementedException();
}
