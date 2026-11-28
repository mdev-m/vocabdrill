namespace VocabDrill;

internal sealed class PracticeModule
{
    public PracticeModule(
        ITerminal terminal,
        IReadOnlyList<Exercise> exercises,
        int repetitions,
        Random random,
        TimeProvider timeProvider,
        PracticeColors colors,
        Action<string>? speak,
        Action<long, bool> record)
    {
        throw new NotImplementedException();
    }

    public void Run() => throw new NotImplementedException();

    public void Interrupt() => throw new NotImplementedException();
}
