namespace VocabDrill;

internal static class MenuLayout
{
    private const int NumberWidth = 5;
    private const int NameWidth = 53;
    private const int WordsWidth = 5;
    private static readonly int[] ColumnWidths = [NumberWidth, NameWidth, WordsWidth];

    internal static int PageCount(int fileCount) => MenuScreen.Pages.PageCount(fileCount);

    internal static IReadOnlyList<MenuLine> Render(
        IReadOnlyList<MenuRow> rows,
        int page,
        int fileCompletionsForSuccess,
        PracticeTotals totals,
        IReadOnlyList<string> messages)
    {
        var lines = MenuScreen.Opening(messages, HeaderLine());
        AddList(lines, rows, page, fileCompletionsForSuccess);
        MenuScreen.AddClosing(lines, MenuScreen.Pages.PageLine(rows.Count, page), totals);
        return lines;
    }

    internal static string HeaderLine() => MenuScreen.Columns(ColumnWidths, ["No.", "File name", "Words", "Completions"]);

    internal static string RowLine(MenuRow row) =>
        MenuScreen.Columns(
            ColumnWidths,
            [
                InvariantNumber.Format(row.Number),
                TextLayout.Cut(row.File.Name, NameWidth),
                InvariantNumber.Format(row.Words),
                InvariantNumber.Format(row.Completions),
            ]);

    private static void AddList(List<MenuLine> lines, IReadOnlyList<MenuRow> rows, int page, int fileCompletionsForSuccess)
    {
        if (rows.Count == 0)
        {
            lines.Add(MenuLine.Plain(Messages.NoFiles));
            return;
        }

        string? previousCategory = null;
        foreach (var row in MenuScreen.Pages.Page(rows, page))
        {
            var category = row.File.Category;
            if (category is not null && category != previousCategory)
            {
                lines.Add(MenuLine.Plain(TextLayout.SeparatorLine(category)));
            }

            lines.Add(new MenuLine(RowLine(row), row.Completions >= fileCompletionsForSuccess));
            previousCategory = category;
        }
    }
}
