namespace VocabDrill;

internal abstract record ReadResult
{
    private ReadResult()
    {
    }

    internal sealed record Exercises(IReadOnlyList<Exercise> Items, string Notes, SpokenSide SpokenSide) : ReadResult;

    internal sealed record Empty : ReadResult;

    internal sealed record InvalidStructure(int Line) : ReadResult;

    internal sealed record NotesNotClosed(int Line) : ReadResult;

    internal sealed record InvalidEncoding : ReadResult;

    internal sealed record NotFound : ReadResult;

    internal sealed record AccessDenied : ReadResult;

    internal sealed record ReadFailed : ReadResult;
}
