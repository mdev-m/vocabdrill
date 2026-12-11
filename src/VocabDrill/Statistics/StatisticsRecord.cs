namespace VocabDrill;

internal sealed record StatisticsRecord(
    string FileId,
    int FileCompletions,
    long TotalPracticeSeconds,
    RecentPractice? Recent = null,
    IReadOnlyDictionary<DateOnly, long>? Days = null)
{
    internal IReadOnlyDictionary<DateOnly, long> PracticeDays() => throw new NotImplementedException();
}
