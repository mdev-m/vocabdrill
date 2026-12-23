using System.Globalization;
using System.Text;

namespace VocabDrill;

internal static class MenuLayout
{
    private const int NumberWidth = 5;
    private const int NameWidth = 53;
    private const int WordsWidth = 5;
    private const int ColumnGap = 2;
    private static readonly Paging Pages = new(100);

    internal static int PageCount(int fileCount) => Pages.PageCount(fileCount);

    internal static IReadOnlyList<MenuLine> Render(
        IReadOnlyList<MenuRow> rows,
        int page,
        int fileCompletionsForSuccess,
        PracticeTotals totals,
        IReadOnlyList<string> messages)
    {
        var lines = Opening(messages, HeaderLine());
        AddList(lines, rows, page, fileCompletionsForSuccess);
        AddClosing(lines, Pages.PageLine(rows.Count, page), totals);
        return lines;
    }

    internal static List<MenuLine> Opening(IReadOnlyList<string> messages, string headerLine)
    {
        var lines = messages.Select(Plain).ToList();
        lines.Add(Plain(Messages.Welcome));
        lines.Add(Plain(string.Empty));
        lines.Add(Plain(headerLine));
        lines.Add(Plain(TextLayout.Underline()));
        return lines;
    }

    internal static void AddClosing(List<MenuLine> lines, string? pageLine, PracticeTotals totals)
    {
        if (pageLine is not null)
        {
            lines.Add(Plain(pageLine));
        }

        lines.Add(Plain(string.Empty));
        lines.Add(TimeLine(Messages.TodayTime, totals.TodaySeconds));
        lines.Add(TimeLine(Messages.WeekTime, totals.WeekSeconds));
        lines.Add(TimeLine(Messages.TotalTime, totals.TotalSeconds));
    }

    private static MenuLine TimeLine(Func<string, string> message, long seconds) =>
        Plain(message(StatisticsModule.FormatTotalTime(seconds)));

    internal static string HeaderLine() => Columns("No.", "File name", "Words", "Completions");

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
        foreach (var row in Pages.Page(rows, page))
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

    internal static MenuLine Plain(string text) => new(text, false);

    private static string Columns(string number, string name, string words, string completions)
    {
        var line = new StringBuilder()
            .Append(TextLayout.PadRight(number, NumberWidth + ColumnGap))
            .Append(TextLayout.PadRight(name, NameWidth + ColumnGap))
            .Append(TextLayout.PadRight(words, WordsWidth + ColumnGap))
            .Append(completions);
        return line.ToString();
    }

    internal static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
