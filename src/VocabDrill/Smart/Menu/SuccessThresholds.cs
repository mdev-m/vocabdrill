namespace VocabDrill;

internal sealed record SuccessThresholds(int SuccessRate, int Repetitions)
{
    internal bool IsReached(VocabularySummary summary) => throw new NotImplementedException();
}
