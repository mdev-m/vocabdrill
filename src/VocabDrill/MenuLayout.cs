using System.Globalization;
using System.Text;

namespace VocabDrill;

internal static class MenuLayout
{
    private const int Width = 80;
    private const int NumberWidth = 5;
    private const int NameWidth = 53;
    private const int WordsWidth = 5;
    private const int ColumnGap = 2;
    private const int SeparatorPadding = 6;
    private const char Underscore = '_';
    private const char SeparatorFill = '=';
    private const string Ellipsis = "…";
    private const int PageSize = 100;
    private const string Welcome = "WELCOME TO VOCABDRILL!";
    private const string NoFiles = "No files found. Add .txt files to the content folder.";
    private const string TotalTimePrefix = "Total practice time: ";

    internal static int PageCount(int fileCount) => Math.Max(1, (fileCount + PageSize - 1) / PageSize);

    internal static IReadOnlyList<MenuLine> Render(
        IReadOnlyList<MenuRow> rows,
        int page,
        int fileCompletionsForSuccess,
        long totalPracticeSeconds,
        IReadOnlyList<string> messages)
    {
        var lines = messages.Select(Plain).ToList();
        lines.Add(Plain(Welcome));
        lines.Add(Plain(string.Empty));
        lines.Add(Plain(HeaderLine()));
        lines.Add(Plain(Underline()));
        AddList(lines, rows, page, fileCompletionsForSuccess);
        if (rows.Count > PageSize)
        {
            lines.Add(Plain(PageLine(rows.Count, page)));
        }

        lines.Add(Plain(string.Empty));
        lines.Add(Plain(TotalTimePrefix + StatisticsModule.FormatTotalTime(totalPracticeSeconds)));
        return lines;
    }

    internal static string HeaderLine() => Columns("No.", "File name", "Words", "Completions");

    internal static string Underline() => new(Underscore, Width);

    internal static string RowLine(MenuRow row) =>
        Columns(
            Number(row.Number),
            Cut(row.File.Name, NameWidth),
            Number(row.Words),
            Number(row.Completions));

    internal static string SeparatorLine(string category)
    {
        var title = $" {Cut(category.ToUpperInvariant(), Width - SeparatorPadding)} ";
        var fill = Width - Length(title);
        var left = fill / 2;
        return new string(SeparatorFill, left) + title + new string(SeparatorFill, fill - left);
    }

    private static void AddList(List<MenuLine> lines, IReadOnlyList<MenuRow> rows, int page, int fileCompletionsForSuccess)
    {
        if (rows.Count == 0)
        {
            lines.Add(Plain(NoFiles));
            return;
        }

        string? previousCategory = null;
        foreach (var row in rows.Skip(page * PageSize).Take(PageSize))
        {
            var category = row.File.Category;
            if (category is not null && category != previousCategory)
            {
                lines.Add(Plain(SeparatorLine(category)));
            }

            lines.Add(new MenuLine(RowLine(row), row.Completions >= fileCompletionsForSuccess));
            previousCategory = category;
        }
    }

    private static string PageLine(int total, int page)
    {
        var from = page * PageSize + 1;
        var to = Math.Min(total, (page + 1) * PageSize);
        var range = $"{Number(from)}–{Number(to)} of {Number(total)}.";
        if (page == 0)
        {
            return $"{range} Press → for the next page.";
        }

        return to == total
            ? $"{range} Press ← for the previous page."
            : $"{range} Press ← for the previous page, → for the next page.";
    }

    private static MenuLine Plain(string text) => new(text, false);

    private static string Columns(string number, string name, string words, string completions)
    {
        var line = new StringBuilder()
            .Append(Pad(number, NumberWidth + ColumnGap))
            .Append(Pad(name, NameWidth + ColumnGap))
            .Append(Pad(words, WordsWidth + ColumnGap))
            .Append(completions);
        return line.ToString().TrimEnd(' ');
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Pad(string text, int width) => text + new string(' ', Math.Max(0, width - Length(text)));

    private static string Cut(string text, int width)
    {
        var info = new StringInfo(text);
        return info.LengthInTextElements <= width
            ? text
            : info.SubstringByTextElements(0, width - 1) + Ellipsis;
    }

    private static int Length(string text) => new StringInfo(text).LengthInTextElements;
}
