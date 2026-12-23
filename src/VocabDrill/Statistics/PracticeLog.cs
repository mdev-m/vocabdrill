namespace VocabDrill;

internal sealed record PracticeLog(IReadOnlyList<DayPractice> Days, long TotalSeconds)
{
    internal PracticeTotals Totals(DateOnly today)
    {
        var weekStart = WeekStart(today);
        return new(
            Days.Where(day => day.Date == today).Sum(day => day.Seconds),
            Days.Where(day => WeekStart(day.Date) == weekStart).Sum(day => day.Seconds),
            TotalSeconds);
    }

    internal IReadOnlyList<DayPractice> PracticeDays() =>
        [.. Days
            .GroupBy(day => day.Date, day => day.Seconds)
            .Select(group => new DayPractice(group.Key, group.Sum()))
            .Where(day => day.Seconds > 0)
            .OrderByDescending(day => day.Date)];

    private static DateOnly WeekStart(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7));
}
