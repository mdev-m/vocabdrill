namespace VocabDrill;

internal static class SmartMenuBuilder
{
    internal static SmartMenu Build(SmartDatabase database)
    {
        var rows = new SmartMenuRows(database.Connection);
        var categories = rows.LoadCategories();
        var summaries = new VocabularySummaryRows(database.Connection).Load();
        var vocabularies = rows.LoadVocabularies();

        var shown = Order(vocabularies, summaries);
        var groups = shown.GroupBy(vocabulary => vocabulary.CategoryId);
        return new SmartMenu(Emit(groups, categories, summaries));
    }

    private static IEnumerable<MenuVocabularyRow> Order(
        IReadOnlyList<MenuVocabularyRow> vocabularies,
        IReadOnlyDictionary<long, VocabularySummary> summaries) =>
        vocabularies
            .Where(vocabulary => !vocabulary.IsCombined)
            .OrderBy(vocabulary => vocabulary.Path, ContentPathOrder.Instance)
            .Concat(vocabularies
                .Where(vocabulary => vocabulary.IsCombined && summaries[vocabulary.Id].Words > 0)
                .OrderBy(vocabulary => vocabulary.Name, NameOrder.Instance));

    private static List<SmartMenuEntry> Emit(
        IEnumerable<IGrouping<long?, MenuVocabularyRow>> groups,
        IReadOnlyDictionary<long, MenuCategoryRow> categories,
        IReadOnlyDictionary<long, VocabularySummary> summaries)
    {
        var entries = new List<SmartMenuEntry>();
        var categoryNumber = 0;
        var vocabularyNumber = 0;
        foreach (var group in groups)
        {
            if (group.Key is { } categoryId)
            {
                var category = categories[categoryId];
                entries.Add(new SmartMenuEntry.Category(
                    ++categoryNumber,
                    category.Id,
                    category.Name,
                    category.IsCombined,
                    category.IsCollapsed));
                if (category.IsCollapsed)
                {
                    continue;
                }
            }

            foreach (var vocabulary in group)
            {
                entries.Add(new SmartMenuEntry.Vocabulary(
                    ++vocabularyNumber,
                    vocabulary.Id,
                    vocabulary.Name,
                    vocabulary.IsCombined,
                    summaries[vocabulary.Id]));
            }
        }

        return entries;
    }
}
