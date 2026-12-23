namespace VocabDrill;

internal static class SmartMenuBuilder
{
    internal static SmartMenu Build(SmartDatabase database)
    {
        var rows = new SmartMenuRows(database.Connection);
        var categories = rows.LoadCategories();
        var summaries = new VocabularySummaryRows(database.Connection).Load();
        var vocabularies = rows.LoadVocabularies();
        var shown = vocabularies
            .Where(vocabulary => !vocabulary.IsCombined)
            .OrderBy(vocabulary => vocabulary.Path, ContentPathOrder.Instance)
            .Concat(vocabularies
                .Where(vocabulary => vocabulary.IsCombined && summaries[vocabulary.Id].Words > 0)
                .OrderBy(vocabulary => vocabulary.Name, NameOrder.Instance));

        var entries = new List<SmartMenuEntry>();
        var categoryNumber = 0;
        var vocabularyNumber = 0;
        foreach (var group in shown.GroupBy(vocabulary => vocabulary.CategoryId))
        {
            var collapsed = false;
            if (group.Key is { } categoryId)
            {
                var category = categories[categoryId];
                collapsed = category.IsCollapsed;
                entries.Add(new SmartMenuEntry.Category(
                    ++categoryNumber,
                    category.Id,
                    category.Name,
                    category.IsCombined,
                    category.IsCollapsed));
            }

            if (collapsed)
            {
                continue;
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

        return new SmartMenu(entries);
    }
}
