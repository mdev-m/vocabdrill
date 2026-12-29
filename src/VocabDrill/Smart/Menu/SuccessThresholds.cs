namespace VocabDrill;

internal sealed record SuccessThresholds(int SuccessRate, int Repetitions)
{
    internal bool IsReached(VocabularySummary summary) =>
        SuccessRates.Percent(summary.SuccessRate) >= SuccessRate && summary.Repetitions >= Repetitions;
}
