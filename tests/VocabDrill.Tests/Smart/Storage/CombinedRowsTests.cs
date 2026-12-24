using Microsoft.Data.Sqlite;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class CombinedRowsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryDatabase _store = new(Clock);

    public void Dispose() => _store.Dispose();

    [Fact]
    public void Save_ExercisesOfOneVocabulary_InsertsCombinedVocabularyRow()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(Connection, food, 2, "dog", "chien");

        var id = Rows().Save([cat, dog]);

        var category = Assert.Single(SmartRows.Categories(Connection));
        Assert.Equal(
            new VocabularyRow(id!.Value, "", "food Combined 1", category.Id, true, false, false, "", "", 0, 0, false),
            Saved(id));
    }

    [Fact]
    public void Save_SourceVocabularyWithNotes_InsertsEmptyNotes()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.SetNotes(Connection, food, "Les noms des animaux");
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var id = Rows().Save([cat]);

        Assert.Equal("", Saved(id).Notes);
    }

    [Fact]
    public void Save_Exercises_ReturnsIdOfInsertedVocabulary()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var id = Rows().Save([cat]);

        Assert.Equal(SmartRows.Vocabularies(Connection)[1].Id, id);
    }

    [Fact]
    public void Save_NoCombinedCategory_CreatesCollapsedCombinedCategory()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        Rows().Save([cat]);

        var category = Assert.Single(SmartRows.Categories(Connection));
        Assert.Equal(new CategoryRow(category.Id, "Combined", true, true), category);
    }

    [Fact]
    public void Save_CombinedCategoryExists_PutsVocabularyIntoIt()
    {
        var existing = SmartRows.InsertCombinedCategory(Connection, isCollapsed: false);
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var id = Rows().Save([cat]);

        Assert.Equal(existing, Saved(id).CategoryId);
    }

    [Fact]
    public void Save_CombinedCategoryExists_LeavesCategoriesUnchanged()
    {
        var existing = SmartRows.InsertCombinedCategory(Connection, isCollapsed: false);
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        Rows().Save([cat]);

        Assert.Equal([new CategoryRow(existing, "Combined", true, false)], SmartRows.Categories(Connection));
    }

    [Fact]
    public void Save_OrdinaryCategoryNamedCombined_CreatesSeparateCombinedCategory()
    {
        var ordinary = SmartRows.InsertCategory(Connection, "Combined");
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var id = Rows().Save([cat]);

        var categoryId = Saved(id).CategoryId!.Value;
        Assert.Equal(
            [new CategoryRow(ordinary, "Combined", false, false), new CategoryRow(categoryId, "Combined", true, true)],
            SmartRows.Categories(Connection));
    }

    [Fact]
    public void Save_OrdinaryCategoryWithLowerIdAndCombinedCategory_PutsVocabularyIntoCombinedCategory()
    {
        SmartRows.InsertCategory(Connection, "animals");
        var combined = SmartRows.InsertCombinedCategory(Connection);
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var id = Rows().Save([cat]);

        Assert.Equal(combined, Saved(id).CategoryId);
    }

    [Fact]
    public void Save_OrdinaryCategoryWithLowerIdAndCombinedCategory_LeavesCategoriesUnchanged()
    {
        var ordinary = SmartRows.InsertCategory(Connection, "animals");
        var combined = SmartRows.InsertCombinedCategory(Connection);
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        Rows().Save([cat]);

        Assert.Equal(
            [new CategoryRow(ordinary, "animals", false, false), new CategoryRow(combined, "Combined", true, true)],
            SmartRows.Categories(Connection));
    }

    [Fact]
    public void Save_OnlyOrdinaryCategoryWithLowerId_PutsVocabularyIntoNewCombinedCategory()
    {
        var ordinary = SmartRows.InsertCategory(Connection, "animals");
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var id = Rows().Save([cat]);

        var categoryId = Saved(id).CategoryId!.Value;
        Assert.Equal(
            [new CategoryRow(ordinary, "animals", false, false), new CategoryRow(categoryId, "Combined", true, true)],
            SmartRows.Categories(Connection));
    }

    [Fact]
    public void Save_ExercisesInSelectionOrder_InsertsCombinedExercisesWithPositionsFromOne()
    {
        var food = SmartRows.InsertFood(Connection);
        var seasons = SmartRows.InsertSeasons(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(Connection, food, 2, "dog", "chien");
        var summer = SmartRows.InsertExercise(Connection, seasons, 1, "summer", "été");

        var id = Rows().Save([summer, dog, cat])!.Value;

        Assert.Equal(
            [new CombinedExerciseRow(id, summer, 1), new CombinedExerciseRow(id, dog, 2), new CombinedExerciseRow(id, cat, 3)],
            SmartRows.CombinedExercises(Connection));
    }

    [Fact]
    public void Save_ThreeQuartersFromOneVocabulary_NamesAfterIt()
    {
        var food = SmartRows.InsertFood(Connection);
        var seasons = SmartRows.InsertSeasons(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(Connection, food, 2, "dog", "chien");
        var apple = SmartRows.InsertExercise(Connection, food, 3, "an apple", "une pomme");
        var summer = SmartRows.InsertExercise(Connection, seasons, 1, "summer", "été");

        var id = Rows().Save([summer, cat, dog, apple]);

        Assert.Equal("food Combined 1", Saved(id).Name);
    }

    [Fact]
    public void Save_TwoThirdsFromOneVocabulary_NamesAfterBothByShare()
    {
        var food = SmartRows.InsertFood(Connection);
        var seasons = SmartRows.InsertSeasons(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        var summer = SmartRows.InsertExercise(Connection, seasons, 1, "summer", "été");
        var winter = SmartRows.InsertExercise(Connection, seasons, 2, "winter", "hiver");

        var id = Rows().Save([cat, summer, winter]);

        Assert.Equal("seasons and food Combined 1", Saved(id).Name);
    }

    [Fact]
    public void Save_RenamedSourceVocabulary_UsesItsCurrentName()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        SqliteFile.Execute(Connection, "UPDATE Vocabulary SET Name = 'animals' WHERE Id = $id", ("$id", food));

        var id = Rows().Save([cat]);

        Assert.Equal("animals Combined 1", Saved(id).Name);
    }

    [Fact]
    public void Save_SourceVocabularyArchived_StillCountsItsExercises()
    {
        var food = SmartRows.InsertFood(Connection, isArchived: true);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var id = Rows().Save([cat]);

        Assert.Equal("food Combined 1", Saved(id).Name);
    }

    [Fact]
    public void Save_ExistingCombinedVocabulariesIncludingArchived_NumbersAfterLargest()
    {
        SmartRows.InsertCombinedVocabulary(Connection, "food Combined 1");
        SmartRows.InsertCombinedVocabulary(Connection, "food Combined 3", isArchived: true);
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var id = Rows().Save([cat]);

        Assert.Equal("food Combined 4", Saved(id).Name);
    }

    [Fact]
    public void Save_SyncedVocabularyNamedLikeCombined_IsIgnoredForNumber()
    {
        SmartRows.InsertSyncedVocabulary(Connection, "1a2b3c4d", "food Combined 5");
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var id = Rows().Save([cat]);

        Assert.Equal("food Combined 1", Saved(id).Name);
    }

    [Fact]
    public void Save_CalledTwice_NumbersSecondAfterFirst()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        Rows().Save([cat]);
        Rows().Save([cat]);

        var vocabularies = SmartRows.Vocabularies(Connection);
        Assert.Equal(["food", "food Combined 1", "food Combined 2"], vocabularies.Select(vocabulary => vocabulary.Name));
        Assert.Single(SmartRows.Categories(Connection));
    }

    [Fact]
    public void Save_DatabaseLockedByAnotherConnection_ReturnsNull()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        long? id;
        using (DatabaseLock.Hold(Connection))
        {
            id = Rows().Save([cat]);
        }

        Assert.Null(id);
    }

    [Fact]
    public void Save_DatabaseLockedByAnotherConnection_WritesNothing()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        using (DatabaseLock.Hold(Connection))
        {
            Rows().Save([cat]);
        }

        Assert.Single(SmartRows.Vocabularies(Connection));
        Assert.Empty(SmartRows.Categories(Connection));
        Assert.Empty(SmartRows.CombinedExercises(Connection));
    }

    [Fact]
    public void Save_InsertOfCombinedExerciseFails_ReturnsNull()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        SmartRows.FailCombinedExerciseInserts(Connection);

        var id = Rows().Save([cat]);

        Assert.Null(id);
    }

    [Fact]
    public void Save_InsertOfCombinedExerciseFails_LeavesNoVocabularyAndNoCategory()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        SmartRows.FailCombinedExerciseInserts(Connection);

        Rows().Save([cat]);

        Assert.Single(SmartRows.Vocabularies(Connection));
        Assert.Empty(SmartRows.Categories(Connection));
    }

    private SqliteConnection Connection => _store.Connection;

    private CombinedRows Rows() => new(Connection);

    private VocabularyRow Saved(long? id) => SmartRows.Vocabularies(Connection).Single(vocabulary => vocabulary.Id == id);
}
