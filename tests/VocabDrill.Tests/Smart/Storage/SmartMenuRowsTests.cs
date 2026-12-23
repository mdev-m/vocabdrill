using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SmartMenuRowsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryDatabase _store = new(Clock);

    public void Dispose() => _store.Dispose();

    [Fact]
    public void ToggleCollapsed_ExpandedCategory_CollapsesIt()
    {
        var french = SmartRows.InsertCategory(_store.Connection, "French");

        Rows().ToggleCollapsed(french);

        Assert.Equal([new CategoryRow(french, "French", false, true)], SmartRows.Categories(_store.Connection));
    }

    [Fact]
    public void ToggleCollapsed_CollapsedCategory_ExpandsIt()
    {
        var french = SmartRows.InsertCategory(_store.Connection, "French", isCollapsed: true);

        Rows().ToggleCollapsed(french);

        Assert.Equal([new CategoryRow(french, "French", false, false)], SmartRows.Categories(_store.Connection));
    }

    [Fact]
    public void ToggleCollapsed_CombinedCategory_ExpandsIt()
    {
        var combined = SmartRows.InsertCombinedCategory(_store.Connection);

        Rows().ToggleCollapsed(combined);

        Assert.Equal([new CategoryRow(combined, "Combined", true, false)], SmartRows.Categories(_store.Connection));
    }

    [Fact]
    public void ToggleCollapsed_TwiceOnOneCategory_RestoresIt()
    {
        var french = SmartRows.InsertCategory(_store.Connection, "French");

        Rows().ToggleCollapsed(french);
        Rows().ToggleCollapsed(french);

        Assert.Equal([new CategoryRow(french, "French", false, false)], SmartRows.Categories(_store.Connection));
    }

    [Fact]
    public void ToggleCollapsed_OneOfTwoCategories_LeavesTheOtherUnchanged()
    {
        var french = SmartRows.InsertCategory(_store.Connection, "French");
        var nature = SmartRows.InsertCategory(_store.Connection, "Nature");

        Rows().ToggleCollapsed(nature);

        Assert.Equal(
            [new CategoryRow(french, "French", false, false), new CategoryRow(nature, "Nature", false, true)],
            SmartRows.Categories(_store.Connection));
    }

    [Fact]
    public void Archive_CombinedVocabulary_SetsIsArchived()
    {
        var combined = SmartRows.InsertCombinedVocabulary(_store.Connection, "food Combined 1");

        Rows().Archive(combined);

        Assert.True(Assert.Single(SmartRows.Vocabularies(_store.Connection)).IsArchived);
    }

    [Fact]
    public void Archive_CombinedVocabulary_KeepsItsOtherFields()
    {
        var category = SmartRows.InsertCombinedCategory(_store.Connection);
        var combined = SmartRows.InsertCombinedVocabulary(_store.Connection, "food Combined 1", category);

        Rows().Archive(combined);

        Assert.Equal(
            [new VocabularyRow(combined, string.Empty, "food Combined 1", category, true, true, false, string.Empty, string.Empty, 0, 0, false)],
            SmartRows.Vocabularies(_store.Connection));
    }

    [Fact]
    public void Archive_OneOfTwoCombinedVocabularies_LeavesTheOtherNotArchived()
    {
        var first = SmartRows.InsertCombinedVocabulary(_store.Connection, "food Combined 1");
        var second = SmartRows.InsertCombinedVocabulary(_store.Connection, "food Combined 2");

        Rows().Archive(second);

        Assert.Equal(
            [(first, false), (second, true)],
            SmartRows.Vocabularies(_store.Connection).Select(vocabulary => (vocabulary.Id, vocabulary.IsArchived)));
    }

    [Fact]
    public void Archive_CombinedVocabulary_KeepsItsCombinedExercises()
    {
        var food = SmartRows.InsertSyncedVocabulary(_store.Connection, "7f3a9c2e", "food");
        var bread = SmartRows.InsertExercise(_store.Connection, food, 1, "bread", "pain");
        var combined = SmartRows.InsertCombinedVocabulary(_store.Connection, "food Combined 1");
        SmartRows.InsertCombinedExercise(_store.Connection, combined, bread, 1);

        Rows().Archive(combined);

        Assert.Equal(1L, SqliteFile.Scalar(_store.Connection, "SELECT COUNT(*) FROM CombinedExercise"));
    }

    [Fact]
    public void ToggleCollapsed_DatabaseLockedByAnotherConnection_DoesNotThrowAndLeavesCategoryUnchanged()
    {
        var french = SmartRows.InsertCategory(_store.Connection, "French");

        using (DatabaseLock.Hold(_store.Connection))
        {
            Rows().ToggleCollapsed(french);
        }

        Assert.Equal([new CategoryRow(french, "French", false, false)], SmartRows.Categories(_store.Connection));
    }

    [Fact]
    public void Archive_DatabaseLockedByAnotherConnection_DoesNotThrowAndLeavesVocabularyNotArchived()
    {
        var combined = SmartRows.InsertCombinedVocabulary(_store.Connection, "food Combined 1");

        using (DatabaseLock.Hold(_store.Connection))
        {
            Rows().Archive(combined);
        }

        Assert.False(Assert.Single(SmartRows.Vocabularies(_store.Connection)).IsArchived);
    }

    private SmartMenuRows Rows() => new(_store.Connection);
}
