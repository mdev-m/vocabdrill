namespace VocabDrill;

internal abstract record ReadResult
{
    private ReadResult()
    {
    }

    internal sealed record Exercises(IReadOnlyList<Exercise> Items) : ReadResult;

    internal sealed record InvalidStructure(int Line) : ReadResult;

    internal sealed record InvalidEncoding : ReadResult;
}
