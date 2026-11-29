namespace VocabDrill;

internal abstract record IdResult
{
    private IdResult()
    {
    }

    internal sealed record Found(string Id) : IdResult;

    internal sealed record Missing : IdResult;

    internal sealed record Unreadable : IdResult;
}
