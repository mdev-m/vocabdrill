namespace VocabDrill;

internal sealed record StatisticsRecord(string FileId, int FileCompletions, long TotalPracticeSeconds, RecentPractice? Recent = null);
