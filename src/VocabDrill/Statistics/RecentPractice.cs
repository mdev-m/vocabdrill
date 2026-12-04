namespace VocabDrill;

internal sealed record RecentPractice(DateOnly Date, long DaySeconds, long WeekSeconds)
{
    internal long DaySecondsOn(DateOnly today) => Date == today ? DaySeconds : 0;

    internal long WeekSecondsIn(DateOnly today) => WeekStart(Date) == WeekStart(today) ? WeekSeconds : 0;

    private static DateOnly WeekStart(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7));
}
