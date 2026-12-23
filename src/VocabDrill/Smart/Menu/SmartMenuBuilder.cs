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
        long? currentCategory = null;
        var collapsed = false;
        var categoryNumber = 0;
        var vocabularyNumber = 0;
        foreach (var vocabulary in shown)
        {
            if (vocabulary.CategoryId is { } categoryId && categoryId != currentCategory)
            {
                var category = categories[categoryId];
                currentCategory = categoryId;
                collapsed = category.IsCollapsed;
                entries.Add(new SmartMenuEntry.Category(
                    ++categoryNumber,
                    category.Id,
                    category.Name,
                    category.IsCombined,
                    category.IsCollapsed));
            }

            if (!collapsed)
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
