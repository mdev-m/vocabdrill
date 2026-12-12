namespace VocabDrill;

internal sealed record StatisticsRecord(
    string FileId,
    int FileCompletions,
    long TotalPracticeSeconds,
    IReadOnlyDictionary<DateOnly, long>? Days = null);
