using System.Text;

namespace VocabDrill;

internal static class MenuScreen
{
    private const int ColumnGap = 2;

    internal static readonly Paging Pages = new(100);

    internal static List<MenuLine> Opening(IReadOnlyList<string> messages, string headerLine)
    {
        var lines = messages.Select(MenuLine.Plain).ToList();
        lines.Add(MenuLine.Plain(Messages.Welcome));
        lines.Add(MenuLine.Plain(string.Empty));
        lines.Add(MenuLine.Plain(headerLine));
        lines.Add(MenuLine.Plain(TextLayout.Underline()));
        return lines;
    }

    internal static void AddClosing(List<MenuLine> lines, string? pageLine, PracticeTotals totals)
    {
        if (pageLine is not null)
        {
            lines.Add(MenuLine.Plain(pageLine));
        }

        lines.Add(MenuLine.Plain(string.Empty));
        lines.Add(TimeLine(Messages.TodayTime, totals.TodaySeconds));
        lines.Add(TimeLine(Messages.WeekTime, totals.WeekSeconds));
        lines.Add(TimeLine(Messages.TotalTime, totals.TotalSeconds));
    }

    internal static string Columns(IReadOnlyList<int> widths, IReadOnlyList<string> cells)
    {
        var line = new StringBuilder();
        for (var column = 0; column < widths.Count; column++)
        {
            line.Append(TextLayout.PadRight(cells[column], widths[column] + ColumnGap));
        }

        return line.Append(cells[^1]).ToString().TrimEnd(' ');
    }

    private static MenuLine TimeLine(Func<string, string> message, long seconds) =>
        MenuLine.Plain(message(StatisticsModule.FormatTotalTime(seconds)));
}
