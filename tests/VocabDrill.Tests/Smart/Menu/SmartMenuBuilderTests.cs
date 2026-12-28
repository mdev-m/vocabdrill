using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SmartMenuBuilderTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryDatabase _store = new(Clock);

    private int _nextFileId;

    public void Dispose() => _store.Dispose();

    [Fact]
    public void Build_NoVocabularies_ReturnsNoEntries()
    {
        var menu = SmartMenuBuilder.Build(_store.Database);

        Assert.Empty(menu.Entries);
    }

    [Fact]
    public void Build_FilesWithoutCategory_AreOrderedByName()
    {
        Synced("numbers.txt", null);
        Synced("greetings.txt", null);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 greetings", "2 numbers"], entries);
    }

    [Fact]
    public void Build_FilesWithoutCategory_ComeBeforeCategories()
    {
        var french = Category("French");
        Synced("French/food.txt", french);
        Synced("numbers.txt", null);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 numbers", "== 1. French ==", "2 food"], entries);
    }

    [Fact]
    public void Build_VocabularyNumbers_ContinueAcrossCategories()
    {
        var french = Category("French");
        var travel = Category("Travel");
        Synced("Travel/hotel.txt", travel);
        Synced("French/food.txt", french);
        Synced("greetings.txt", null);

        var numbers = SmartMenuBuilder.Build(_store.Database).Entries.OfType<SmartMenuEntry.Vocabulary>().Select(row => row.Number);

        Assert.Equal([1, 2, 3], numbers);
    }

    [Fact]
    public void Build_FileNames_AreComparedWithTheirExtension()
    {
        Synced("food.txt", null);
        Synced("food and drink.txt", null);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 food and drink", "2 food"], entries);
    }

    [Fact]
    public void Build_FileAndSubfolderAtSecondLevel_ListsFileFirst()
    {
        var french = Category("French");
        Synced("French/grammar/adverbs/often.txt", french);
        Synced("French/grammar/zoo.txt", french);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. French ==", "1 zoo", "2 often"], entries);
    }

    [Fact]
    public void Build_FoldersDifferingInCaseWithOneCategory_ShowCategoryOnceWithFolderContentsInOrdinalOrder()
    {
        var french = Category("French");
        Synced("french/food.txt", french);
        Synced("French/grammar/irregular verbs.txt", french);
        Synced("French/verbs.txt", french);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. French ==", "1 verbs", "2 irregular verbs", "3 food"], entries);
    }

    [Fact]
    public void Build_CategorySplitByAnotherFolderInPathOrder_ShowsItOnceAtItsFirstVocabulary()
    {
        var frenchVerbs = Category("French verbs");
        var frenchZ = Category("French  z");
        Synced("French verbs/irregular.txt", frenchVerbs);
        Synced("French  z/zoo.txt", frenchZ);
        Synced("French  verbs/regular.txt", frenchVerbs);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. French verbs ==", "1 regular", "2 irregular", "== 2. French  z ==", "3 zoo"], entries);
    }

    [Fact]
    public void Build_CategoryWithSubfolders_ListsOwnFilesThenSubfoldersDepthFirst()
    {
        var french = Category("French");
        Synced("French/verbs.txt", french);
        Synced("French/grammar/irregular verbs.txt", french);
        Synced("French/food.txt", french);
        Synced("French/basics/greetings.txt", french);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. French ==", "1 food", "2 verbs", "3 greetings", "4 irregular verbs"], entries);
    }

    [Fact]
    public void Build_TwoCategories_OrdersAndNumbersThemByFolderName()
    {
        var travel = Category("Travel");
        var french = Category("French");
        Synced("Travel/hotel.txt", travel);
        Synced("French/food.txt", french);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. French ==", "1 food", "== 2. Travel ==", "2 hotel"], entries);
    }

    [Fact]
    public void Build_NamesDifferingInCase_SortsCaseInsensitively()
    {
        var french = Category("French");
        Synced("French/Verbs.txt", french);
        Synced("French/food.txt", french);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. French ==", "1 food", "2 Verbs"], entries);
    }

    [Fact]
    public void Build_NamesEqualIgnoringCase_OrdersThemOrdinally()
    {
        var french = Category("French");
        Synced("French/verbs.txt", french);
        Synced("French/Verbs.txt", french);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. French ==", "1 Verbs", "2 verbs"], entries);
    }

    [Fact]
    public void Build_NameWithAccentedFirstLetter_SortsCultureInvariant()
    {
        var french = Category("French");
        Synced("French/fruit.txt", french);
        Synced("French/élève.txt", french);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. French ==", "1 élève", "2 fruit"], entries);
    }

    [Fact]
    public void Build_ArchivedSyncedVocabulary_IsHidden()
    {
        Synced("food.txt", null, isArchived: true);
        Synced("greetings.txt", null);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 greetings"], entries);
    }

    [Fact]
    public void Build_MissingSyncedVocabulary_IsHidden()
    {
        Synced("food.txt", null, isMissing: true);
        Synced("greetings.txt", null);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 greetings"], entries);
    }

    [Fact]
    public void Build_CategoryWithOnlyHiddenVocabularies_IsHiddenAndNotNumbered()
    {
        var french = Category("French");
        var travel = Category("Travel");
        Synced("French/food.txt", french, isArchived: true);
        Synced("French/verbs.txt", french, isMissing: true);
        Synced("Travel/hotel.txt", travel);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. Travel ==", "1 hotel"], entries);
    }

    [Fact]
    public void Build_CategoryWithoutVocabularies_IsHidden()
    {
        Category("French");
        Synced("greetings.txt", null);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 greetings"], entries);
    }

    [Fact]
    public void Build_CollapsedCategory_ShowsSeparatorWithoutRowsAndNumbersContinueAfterIt()
    {
        var french = Category("French", isCollapsed: true);
        var travel = Category("Travel");
        Synced("greetings.txt", null);
        Synced("French/food.txt", french);
        Synced("French/verbs.txt", french);
        Synced("Travel/hotel.txt", travel);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 greetings", "== 1. French ==", "== 2. Travel ==", "2 hotel"], entries);
    }

    [Fact]
    public void Build_CollapsedCategory_ReturnsCategoryMarkedCollapsed()
    {
        var french = Category("French", isCollapsed: true);
        Synced("French/food.txt", french);

        var entries = SmartMenuBuilder.Build(_store.Database).Entries;

        Assert.Equal([new SmartMenuEntry.Category(1, french, "French", false, true)], entries);
    }

    [Fact]
    public void Build_ExpandedCategory_ReturnsCategoryIdNameAndFlags()
    {
        var french = Category("French");
        Synced("French/food.txt", french);

        var category = Assert.IsType<SmartMenuEntry.Category>(SmartMenuBuilder.Build(_store.Database).Entries[0]);

        Assert.Equal(new SmartMenuEntry.Category(1, french, "French", false, false), category);
    }

    [Fact]
    public void Build_SyncedVocabulary_TakesWordsRateRepetitionsAndLastPracticedFromItsLiveExercises()
    {
        var food = Synced("food.txt", null);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 3, 1);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "summer", "été"), "2026-12-19", 2, 6);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 3, "dog", "chien", isRemoved: true), "2026-12-22", 0, 4);

        var entries = SmartMenuBuilder.Build(_store.Database).Entries;

        Assert.Equal(
            [new SmartMenuEntry.Vocabulary(1, food, "food", false, new VocabularySummary(2, 0.5, 2, new DateOnly(2026, 12, 20)))],
            entries);
    }

    [Fact]
    public void Build_SyncedVocabularyWithoutLiveExercises_IsShownWithZeroWords()
    {
        var food = Synced("food.txt", null);
        Exercise(food, 1, "cat", "chat", isRemoved: true);

        var entries = SmartMenuBuilder.Build(_store.Database).Entries;

        Assert.Equal([new SmartMenuEntry.Vocabulary(1, food, "food", false, new VocabularySummary(0, 0d, 0, null))], entries);
    }

    [Fact]
    public void Build_CombinedCategory_ComesLastAfterOrdinaryCategoriesWithNextNumber()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection, isCollapsed: false);
        var french = Category("French");
        var food = Synced("French/food.txt", french);
        Synced("greetings.txt", null);
        Combined(combinedCategory, "food Combined 1", Exercise(food, 1, "cat", "chat"));

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 greetings", "== 1. French ==", "2 food", "== 2. Combined ==", "3 food Combined 1"], entries);
    }

    [Fact]
    public void Build_CombinedCategory_ReturnsCategoryNamedCombinedAndMarkedCombined()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection, isCollapsed: false);
        var food = Synced("food.txt", null, isArchived: true);
        Combined(combinedCategory, "food Combined 1", Exercise(food, 1, "cat", "chat"));

        var category = Assert.IsType<SmartMenuEntry.Category>(SmartMenuBuilder.Build(_store.Database).Entries[0]);

        Assert.Equal(new SmartMenuEntry.Category(1, combinedCategory, "Combined", true, false), category);
    }

    [Fact]
    public void Build_FolderNamedCombined_IsAnOrdinaryCategoryBeforeTheCombinedCategory()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection, isCollapsed: false);
        var folder = Category("Combined");
        var food = Synced("Combined/food.txt", folder);
        Combined(combinedCategory, "food Combined 1", Exercise(food, 1, "cat", "chat"));

        var categories = SmartMenuBuilder.Build(_store.Database).Entries.OfType<SmartMenuEntry.Category>();

        Assert.Equal(
            [
                new SmartMenuEntry.Category(1, folder, "Combined", false, false),
                new SmartMenuEntry.Category(2, combinedCategory, "Combined", true, false),
            ],
            categories);
    }

    [Fact]
    public void Build_CollapsedCombinedCategory_ShowsSeparatorWithoutRows()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection);
        var food = Synced("food.txt", null);
        Combined(combinedCategory, "food Combined 1", Exercise(food, 1, "cat", "chat"));

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 food", "== 1. Combined =="], entries);
    }

    [Fact]
    public void Build_CombinedVocabularies_AreOrderedByName()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection, isCollapsed: false);
        var food = Synced("food.txt", null, isArchived: true);
        var cat = Exercise(food, 1, "cat", "chat");
        Combined(combinedCategory, "food Combined 2", cat);
        Combined(combinedCategory, "verbs Combined 1", cat);
        Combined(combinedCategory, "Combined 1", cat);
        Combined(combinedCategory, "food and verbs Combined 1", cat);
        Combined(combinedCategory, "Verbs Combined 1", cat);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(
            [
                "== 1. Combined ==",
                "1 Combined 1",
                "2 food and verbs Combined 1",
                "3 food Combined 2",
                "4 Verbs Combined 1",
                "5 verbs Combined 1",
            ],
            entries);
    }

    [Fact]
    public void Build_CombinedVocabulary_TakesWordsRateRepetitionsAndLastPracticedFromItsLiveExercises()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection, isCollapsed: false);
        var food = Synced("food.txt", null, isArchived: true);
        var cat = Exercise(food, 1, "cat", "chat");
        var summer = Exercise(food, 2, "summer", "été");
        var dog = Exercise(food, 3, "dog", "chien", isRemoved: true);
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-21", 3, 1);
        SmartRows.InsertDay(_store.Connection, summer, "2026-12-20", 2, 6);
        SmartRows.InsertDay(_store.Connection, dog, "2026-12-22", 1, 0);
        var combined = Combined(combinedCategory, "food Combined 1", cat, summer, dog);

        var row = Assert.IsType<SmartMenuEntry.Vocabulary>(SmartMenuBuilder.Build(_store.Database).Entries[1]);

        Assert.Equal(
            new SmartMenuEntry.Vocabulary(1, combined, "food Combined 1", true, new VocabularySummary(2, 0.5, 2, new DateOnly(2026, 12, 21))),
            row);
    }

    [Fact]
    public void Build_CombinedVocabularyWithOnlyRemovedExercises_IsHidden()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection, isCollapsed: false);
        var food = Synced("food.txt", null, isArchived: true);
        Combined(combinedCategory, "food Combined 1", Exercise(food, 1, "cat", "chat"));
        Combined(combinedCategory, "food Combined 2", Exercise(food, 2, "summer", "été", isRemoved: true));

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. Combined ==", "1 food Combined 1"], entries);
    }

    [Fact]
    public void Build_CombinedVocabularyWithOnlyExercisesOfMissingVocabularies_IsHidden()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection, isCollapsed: false);
        var food = Synced("food.txt", null, isArchived: true);
        var verbs = Synced("verbs.txt", null, isMissing: true);
        Combined(combinedCategory, "food Combined 1", Exercise(food, 1, "cat", "chat"));
        Combined(combinedCategory, "verbs Combined 1", Exercise(verbs, 1, "to eat", "manger"));

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. Combined ==", "1 food Combined 1"], entries);
    }

    [Fact]
    public void Build_ArchivedCombinedVocabulary_IsHidden()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection, isCollapsed: false);
        var food = Synced("food.txt", null, isArchived: true);
        var cat = Exercise(food, 1, "cat", "chat");
        Combined(combinedCategory, "food Combined 1", cat);
        Combined(combinedCategory, "food Combined 2", isArchived: true, cat);

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["== 1. Combined ==", "1 food Combined 1"], entries);
    }

    [Fact]
    public void Build_CombinedCategoryWithoutShownVocabularies_IsHidden()
    {
        var combinedCategory = SmartRows.InsertCombinedCategory(_store.Connection, isCollapsed: false);
        var food = Synced("food.txt", null);
        var cat = Exercise(food, 1, "cat", "chat");
        Combined(combinedCategory, "food Combined 1", isArchived: true, cat);
        Combined(combinedCategory, "food Combined 2", Exercise(food, 2, "summer", "été", isRemoved: true));

        var entries = Describe(SmartMenuBuilder.Build(_store.Database));

        Assert.Equal(["1 food"], entries);
    }

    private static IReadOnlyList<string> Describe(SmartMenu menu) =>
        [.. menu.Entries.Select(entry => entry switch
        {
            SmartMenuEntry.Category category => $"== {category.Number}. {category.Name} ==",
            SmartMenuEntry.Vocabulary vocabulary => $"{vocabulary.Number} {vocabulary.Name}",
            _ => throw new InvalidOperationException(),
        })];

    private long Category(string name, bool isCollapsed = false) =>
        SmartRows.InsertCategory(_store.Connection, name, isCollapsed);

    private long Synced(string path, long? categoryId, bool isArchived = false, bool isMissing = false)
    {
        _nextFileId++;
        return SmartRows.InsertSyncedVocabularyAt(
            _store.Connection,
            $"7f3a9c{_nextFileId:x2}",
            path,
            categoryId,
            isArchived,
            isMissing);
    }

    private long Exercise(long vocabularyId, long position, string original, string translation, bool isRemoved = false) =>
        SmartRows.InsertExercise(_store.Connection, vocabularyId, position, original, translation, isRemoved);

    private long Combined(long categoryId, string name, params long[] exerciseIds) =>
        Combined(categoryId, name, false, exerciseIds);

    private long Combined(long categoryId, string name, bool isArchived, params long[] exerciseIds)
    {
        var combined = SmartRows.InsertCombinedVocabulary(_store.Connection, name, categoryId, isArchived);
        for (var index = 0; index < exerciseIds.Length; index++)
        {
            SmartRows.InsertCombinedExercise(_store.Connection, combined, exerciseIds[index], index + 1);
        }

        return combined;
    }
}
