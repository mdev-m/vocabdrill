using System.Globalization;

namespace VocabDrill;

internal static class StatisticsScreen
{
    private const int DateWidth = 10;
    private const int DayWidth = 9;
    private const int ColumnGap = 2;
    private const string DateFormat = "yyyy-MM-dd";
    private static readonly Paging Pages = new(30);

    internal static int PageCount(int dayCount) => Pages.PageCount(dayCount);

    internal static IReadOnlyList<string> Render(IReadOnlyList<DayPractice> days, long totalSeconds, int page)
    {
        List<string> lines =
        [
            TextLayout.SeparatorLine(Messages.StatisticsTitle),
            Columns("Date", "Day", "Practice time"),
            Paging.Underline(),
        ];
        if (days.Count == 0)
        {
            lines.Add(Messages.NoPractice);
        }

        lines.AddRange(Pages.Page(days, page).Select(DayLine));
        if (Pages.PageLine(days.Count, page) is { } pageLine)
        {
            lines.Add(pageLine);
        }

        lines.Add(string.Empty);
        lines.Add(Messages.TotalTime(StatisticsModule.FormatTotalTime(totalSeconds)));
        lines.Add(Messages.StatisticsReturn);
        return lines;
    }

    private static string DayLine(DayPractice day) =>
        Columns(
            day.Date.ToString(DateFormat, CultureInfo.InvariantCulture),
            day.Date.ToString("dddd", CultureInfo.InvariantCulture),
            StatisticsModule.FormatTotalTime(day.Seconds));

    private static string Columns(string date, string day, string time) =>
        TextLayout.PadRight(date, DateWidth + ColumnGap) + TextLayout.PadRight(day, DayWidth + ColumnGap) + time;
}
