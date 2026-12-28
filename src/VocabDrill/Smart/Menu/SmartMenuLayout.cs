using System.Globalization;

namespace VocabDrill;

internal static class SmartMenuLayout
{
    private const int NumberWidth = 5;
    private const int NameWidth = 38;
    private const int WordsWidth = 5;
    private const int RateWidth = 4;
    private const int RepetitionsWidth = 4;
    private static readonly int[] ColumnWidths = [NumberWidth, NameWidth, WordsWidth, RateWidth, RepetitionsWidth];

    internal static int PageCount(SmartMenu menu) => MenuScreen.Pages.PageCount(VocabularyCount(menu));

    internal static IReadOnlyList<MenuLine> Render(
        SmartMenu menu,
        int page,
        SuccessThresholds thresholds,
        PracticeTotals totals,
        IReadOnlyList<string> messages)
    {
        var lines = MenuScreen.Opening(messages, HeaderLine());
        AddList(lines, menu, page, thresholds);
        MenuScreen.AddClosing(lines, MenuScreen.Pages.PageLine(VocabularyCount(menu), page), totals);
        lines.Add(MenuLine.Plain(string.Empty));
        lines.Add(MenuLine.Plain(Messages.MenuCommands));
        return lines;
    }

    internal static string HeaderLine() =>
        MenuScreen.Columns(ColumnWidths, ["No.", "Vocabulary", "Words", "Rate", "Reps", "Last practiced"]);

    internal static string RowLine(SmartMenuEntry.Vocabulary row) =>
        MenuScreen.Columns(
            ColumnWidths,
            [
                InvariantNumber.Format(row.Number),
                TextLayout.Cut(row.Name, NameWidth),
                InvariantNumber.Format(row.Summary.Words),
                InvariantNumber.Format(SuccessRates.Percent(row.Summary.SuccessRate)) + "%",
                InvariantNumber.Format(row.Summary.Repetitions),
                row.Summary.LastPracticed?.ToString(IsoDate.Format, CultureInfo.InvariantCulture) ?? string.Empty,
            ]);

    private static void AddList(List<MenuLine> lines, SmartMenu menu, int page, SuccessThresholds thresholds)
    {
        if (menu.Entries.Count == 0)
        {
            lines.Add(MenuLine.Plain(Messages.NoVocabularies));
            return;
        }

        foreach (var entry in PageEntries(menu, page))
        {
            lines.Add(entry is SmartMenuEntry.Vocabulary row
                ? new MenuLine(RowLine(row), thresholds.IsReached(row.Summary))
                : Separator((SmartMenuEntry.Category)entry));
        }
    }

    private static IEnumerable<SmartMenuEntry> PageEntries(SmartMenu menu, int page)
    {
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
                        yield return next;
                    }

                    break;
                case SmartMenuEntry.Vocabulary row:
                    if (MenuScreen.Pages.PageOf(vocabularies++) == page)
                    {
                        if (category is not null && !categoryShown)
                        {
                            yield return category;
                            categoryShown = true;
                        }

                        yield return row;
                    }

                    break;
            }
        }
    }

    private static int PageOf(SmartMenuEntry.Category category, int vocabulariesBefore) =>
        category.IsCollapsed
            ? MenuScreen.Pages.PageOf(Math.Max(0, vocabulariesBefore - 1))
            : MenuScreen.Pages.PageOf(vocabulariesBefore);

    private static MenuLine Separator(SmartMenuEntry.Category category) =>
        MenuLine.Plain(TextLayout.SeparatorLine($"{InvariantNumber.Format(category.Number)}. {category.Name}"));

    private static int VocabularyCount(SmartMenu menu) => menu.Entries.OfType<SmartMenuEntry.Vocabulary>().Count();
}
