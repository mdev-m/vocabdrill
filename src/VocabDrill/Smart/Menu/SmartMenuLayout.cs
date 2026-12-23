using System.Globalization;
using System.Text;

namespace VocabDrill;

internal static class SmartMenuLayout
{
    private const int NumberWidth = 5;
    private const int NameWidth = 41;
    private const int WordsWidth = 5;
    private const int SuccessWidth = 7;
    private const int ColumnGap = 2;
    private const double PercentScale = 100d;
    private static readonly Paging Pages = new(100);

    internal static int PageCount(SmartMenu menu) => Pages.PageCount(VocabularyCount(menu));

    internal static IReadOnlyList<MenuLine> Render(
        SmartMenu menu,
        int page,
        int successRateForSuccess,
        PracticeTotals totals,
        IReadOnlyList<string> messages)
    {
        var lines = MenuLayout.Opening(messages, HeaderLine());
        AddList(lines, menu, page, successRateForSuccess);
        MenuLayout.AddClosing(lines, Pages.PageLine(VocabularyCount(menu), page), totals);
        return lines;
    }

    internal static string HeaderLine() => Columns("No.", "Vocabulary", "Words", "Success", "Last practiced");

    internal static string RowLine(SmartMenuEntry.Vocabulary row) =>
        Columns(
            MenuLayout.Number(row.Number),
            TextLayout.Cut(row.Name, NameWidth),
            MenuLayout.Number(row.Summary.Words),
            MenuLayout.Number(SuccessRates.Percent(row.Summary.SuccessRate)) + "%",
            row.Summary.LastPracticed?.ToString(IsoDate.Format, CultureInfo.InvariantCulture) ?? string.Empty);

    private static void AddList(List<MenuLine> lines, SmartMenu menu, int page, int successRateForSuccess)
    {
        if (menu.Entries.Count == 0)
        {
            lines.Add(MenuLayout.Plain(Messages.NoVocabularies));
            return;
        }

        var vocabularies = 0;
        SmartMenuEntry.Category? category = null;
        var categoryShown = false;
        foreach (var entry in menu.Entries)
        {
            switch (entry)
            {
                case SmartMenuEntry.Category next:
                    category = next;
                    categoryShown = PageOf(next, vocabularies) == page;
                    if (categoryShown)
                    {
                        lines.Add(Separator(next));
                    }

                    break;
                case SmartMenuEntry.Vocabulary row:
                    if (Pages.PageOf(vocabularies++) == page)
                    {
                        if (category is not null && !categoryShown)
                        {
                            lines.Add(Separator(category));
                            categoryShown = true;
                        }

                        lines.Add(new MenuLine(RowLine(row), row.Summary.SuccessRate >= successRateForSuccess / PercentScale));
                    }

                    break;
            }
        }
    }

    private static int PageOf(SmartMenuEntry.Category category, int vocabulariesBefore) =>
        category.IsCollapsed
            ? Pages.PageOf(Math.Max(0, vocabulariesBefore - 1))
            : Pages.PageOf(vocabulariesBefore);

    private static MenuLine Separator(SmartMenuEntry.Category category) =>
        MenuLayout.Plain(TextLayout.SeparatorLine($"{MenuLayout.Number(category.Number)}. {category.Name}"));

    private static int VocabularyCount(SmartMenu menu) => menu.Entries.OfType<SmartMenuEntry.Vocabulary>().Count();

    private static string Columns(string number, string name, string words, string success, string lastPracticed)
    {
        var line = new StringBuilder()
            .Append(TextLayout.PadRight(number, NumberWidth + ColumnGap))
            .Append(TextLayout.PadRight(name, NameWidth + ColumnGap))
            .Append(TextLayout.PadRight(words, WordsWidth + ColumnGap))
            .Append(TextLayout.PadRight(success, SuccessWidth + ColumnGap))
            .Append(lastPracticed);
        return line.ToString().TrimEnd(' ');
    }
}
