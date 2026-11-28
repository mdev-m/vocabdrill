namespace VocabDrill;

internal abstract record SaveResult
{
    private SaveResult()
    {
    }

    internal sealed record Saved : SaveResult;

    internal sealed record Failed(FailureReason Reason) : SaveResult;
}
