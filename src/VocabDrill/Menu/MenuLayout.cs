using System.Globalization;
using System.Text;

namespace VocabDrill;

internal static class MenuLayout
{
    private const int NumberWidth = 5;
    private const int NameWidth = 53;
    private const int WordsWidth = 5;
    private const int ColumnGap = 2;
    private const char Underscore = '_';
    private const int PageSize = 100;

    internal static int PageCount(int fileCount) => Math.Max(1, (fileCount + PageSize - 1) / PageSize);

    internal static IReadOnlyList<MenuLine> Render(
        IReadOnlyList<MenuRow> rows,
        int page,
        int fileCompletionsForSuccess,
        PracticeTotals totals,
        IReadOnlyList<string> messages)
    {
        var lines = messages.Select(Plain).ToList();
        lines.Add(Plain(Messages.Welcome));
        lines.Add(Plain(string.Empty));
        lines.Add(Plain(HeaderLine()));
        lines.Add(Plain(Underline()));
        AddList(lines, rows, page, fileCompletionsForSuccess);
        if (rows.Count > PageSize)
        {
            lines.Add(Plain(PageLine(rows.Count, page)));
        }

        lines.Add(Plain(string.Empty));
        lines.Add(TimeLine(Messages.TodayTime, totals.TodaySeconds));
        lines.Add(TimeLine(Messages.WeekTime, totals.WeekSeconds));
        lines.Add(TimeLine(Messages.TotalTime, totals.TotalSeconds));
        return lines;
    }

    private static MenuLine TimeLine(Func<string, string> message, long seconds) =>
        Plain(message(StatisticsModule.FormatTotalTime(seconds)));

    internal static string HeaderLine() => Columns("No.", "File name", "Words", "Completions");

    internal static string Underline() => new(Underscore, TextLayout.Width);

    internal static string RowLine(MenuRow row) =>
        Columns(
            Number(row.Number),
            TextLayout.Cut(row.File.Name, NameWidth),
            Number(row.Words),
            Number(row.Completions));

    private static void AddList(List<MenuLine> lines, IReadOnlyList<MenuRow> rows, int page, int fileCompletionsForSuccess)
    {
        if (rows.Count == 0)
        {
            lines.Add(Plain(Messages.NoFiles));
            return;
        }

        string? previousCategory = null;
        foreach (var row in rows.Skip(page * PageSize).Take(PageSize))
        {
            var category = row.File.Category;
            if (category is not null && category != previousCategory)
            {
                lines.Add(Plain(TextLayout.SeparatorLine(category)));
            }

            lines.Add(new MenuLine(RowLine(row), row.Completions >= fileCompletionsForSuccess));
            previousCategory = category;
        }
    }

    private static string PageLine(int total, int page)
    {
        var from = page * PageSize + 1;
        var to = Math.Min(total, (page + 1) * PageSize);
        if (page == 0)
        {
            return Messages.PageFirst(from, to, total);
        }

        return to == total
            ? Messages.PageLast(from, to, total)
            : Messages.PageMiddle(from, to, total);
    }

    private static MenuLine Plain(string text) => new(text, false);

    private static string Columns(string number, string name, string words, string completions)
    {
        var line = new StringBuilder()
            .Append(TextLayout.PadRight(number, NumberWidth + ColumnGap))
            .Append(TextLayout.PadRight(name, NameWidth + ColumnGap))
            .Append(TextLayout.PadRight(words, WordsWidth + ColumnGap))
            .Append(completions);
        return line.ToString();
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
