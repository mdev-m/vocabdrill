namespace VocabDrill;

internal sealed record StatisticsRecord(
    string FileId,
    int FileCompletions,
    long TotalPracticeSeconds,
    RecentPractice? Recent = null,
    IReadOnlyDictionary<DateOnly, long>? Days = null)
{
    internal IReadOnlyDictionary<DateOnly, long> PracticeDays() =>
        Days ?? (Recent is { } recent
            ? new Dictionary<DateOnly, long> { [recent.Date] = recent.DaySeconds }
            : new Dictionary<DateOnly, long>());
}
