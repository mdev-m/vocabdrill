using System.Globalization;

namespace VocabDrill;

internal static class StatisticsScreen
{
    private const int DateWidth = 10;
    private const int DayWidth = 9;
    private const int ColumnGap = 2;
    private static readonly Paging Pages = new(30);

    internal static int PageCount(IReadOnlyList<DayPractice> days, long totalSeconds) =>
        Pages.PageCount(Rows(days, totalSeconds).Count);

    internal static IReadOnlyList<string> Render(IReadOnlyList<DayPractice> days, long totalSeconds, int page)
    {
        List<string> lines =
        [
            TextLayout.SeparatorLine(Messages.StatisticsTitle),
            Columns("Date", "Day", "Practice time"),
            TextLayout.Underline(),
        ];
        var rows = Rows(days, totalSeconds);
        if (rows.Count == 0)
        {
            lines.Add(Messages.NoPractice);
        }

        lines.AddRange(Pages.Page(rows, page));
        if (Pages.PageLine(rows.Count, page) is { } pageLine)
        {
            lines.Add(pageLine);
        }

        lines.Add(string.Empty);
        lines.Add(Messages.TotalTime(StatisticsModule.FormatTotalTime(totalSeconds)));
        lines.Add(Messages.StatisticsReturn);
        return lines;
    }

    private static List<string> Rows(IReadOnlyList<DayPractice> days, long totalSeconds)
    {
        List<string> rows = [.. days.Select(DayLine)];
        var earlierSeconds = totalSeconds - days.Sum(day => day.Seconds);
        if (earlierSeconds > 0)
        {
            rows.Add(Columns(Messages.Earlier, string.Empty, StatisticsModule.FormatTotalTime(earlierSeconds)));
        }

        return rows;
    }

    private static string DayLine(DayPractice day) =>
        Columns(
            StatisticsModule.FormatDate(day.Date),
            day.Date.ToString("dddd", CultureInfo.InvariantCulture),
            StatisticsModule.FormatTotalTime(day.Seconds));

    private static string Columns(string date, string day, string time) =>
        TextLayout.PadRight(date, DateWidth + ColumnGap) + TextLayout.PadRight(day, DayWidth + ColumnGap) + time;
}
