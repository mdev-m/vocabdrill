namespace VocabDrill;

internal abstract record StatisticsLoad
{
    private StatisticsLoad()
    {
    }

    internal sealed record Loaded(IReadOnlyList<StatisticsRecord> Records) : StatisticsLoad;

    internal sealed record Reset(string BackupFileName) : StatisticsLoad;
}
