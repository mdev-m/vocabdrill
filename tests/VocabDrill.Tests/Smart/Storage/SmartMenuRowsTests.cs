using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SmartMenuRowsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryFolder _folder = new();

    private readonly SmartDatabase _database;

    public SmartMenuRowsTests()
    {
        _database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, Clock)).Database;
    }

    public void Dispose()
    {
        _database.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void ToggleCollapsed_ExpandedCategory_CollapsesIt()
    {
        var french = SmartRows.InsertCategory(_database.Connection, "French");

        Rows().ToggleCollapsed(french);

        Assert.Equal([new CategoryRow(french, "French", false, true)], SmartRows.Categories(_database.Connection));
    }

    [Fact]
    public void ToggleCollapsed_CollapsedCategory_ExpandsIt()
    {
        var french = SmartRows.InsertCategory(_database.Connection, "French", isCollapsed: true);

        Rows().ToggleCollapsed(french);

        Assert.Equal([new CategoryRow(french, "French", false, false)], SmartRows.Categories(_database.Connection));
    }

    [Fact]
    public void ToggleCollapsed_CombinedCategory_ExpandsIt()
    {
        var combined = SmartRows.InsertCombinedCategory(_database.Connection);

        Rows().ToggleCollapsed(combined);

        Assert.Equal([new CategoryRow(combined, "Combined", true, false)], SmartRows.Categories(_database.Connection));
    }

    [Fact]
    public void ToggleCollapsed_TwiceOnOneCategory_RestoresIt()
    {
        var french = SmartRows.InsertCategory(_database.Connection, "French");

        Rows().ToggleCollapsed(french);
        Rows().ToggleCollapsed(french);

        Assert.Equal([new CategoryRow(french, "French", false, false)], SmartRows.Categories(_database.Connection));
    }

    [Fact]
    public void ToggleCollapsed_OneOfTwoCategories_LeavesTheOtherUnchanged()
    {
        var french = SmartRows.InsertCategory(_database.Connection, "French");
        var nature = SmartRows.InsertCategory(_database.Connection, "Nature");

        Rows().ToggleCollapsed(nature);

        Assert.Equal(
            [new CategoryRow(french, "French", false, false), new CategoryRow(nature, "Nature", false, true)],
            SmartRows.Categories(_database.Connection));
    }

    [Fact]
    public void Archive_CombinedVocabulary_SetsIsArchived()
    {
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "food Combined 1");

        Rows().Archive(combined);

        Assert.True(Assert.Single(SmartRows.Vocabularies(_database.Connection)).IsArchived);
    }

    [Fact]
    public void Archive_CombinedVocabulary_KeepsItsOtherFields()
    {
        var category = SmartRows.InsertCombinedCategory(_database.Connection);
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "food Combined 1", category);

        Rows().Archive(combined);

        Assert.Equal(
            [new VocabularyRow(combined, string.Empty, "food Combined 1", category, true, true, false, string.Empty, string.Empty, 0, 0, false)],
            SmartRows.Vocabularies(_database.Connection));
    }

    [Fact]
    public void Archive_OneOfTwoCombinedVocabularies_LeavesTheOtherNotArchived()
    {
        var first = SmartRows.InsertCombinedVocabulary(_database.Connection, "food Combined 1");
        var second = SmartRows.InsertCombinedVocabulary(_database.Connection, "food Combined 2");

        Rows().Archive(second);

        Assert.Equal(
            [(first, false), (second, true)],
            SmartRows.Vocabularies(_database.Connection).Select(vocabulary => (vocabulary.Id, vocabulary.IsArchived)));
    }

    [Fact]
    public void Archive_CombinedVocabulary_KeepsItsCombinedExercises()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var bread = SmartRows.InsertExercise(_database.Connection, food, 1, "bread", "pain");
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "food Combined 1");
        SmartRows.InsertCombinedExercise(_database.Connection, combined, bread, 1);

        Rows().Archive(combined);

        Assert.Equal(1L, SqliteFile.Scalar(_database.Connection, "SELECT COUNT(*) FROM CombinedExercise"));
    }

    [Fact]
    public void ToggleCollapsed_DatabaseLockedByAnotherConnection_DoesNotThrowAndLeavesCategoryUnchanged()
    {
        var french = SmartRows.InsertCategory(_database.Connection, "French");

        using (DatabaseLock.Hold(_database.Connection))
        {
            Rows().ToggleCollapsed(french);
        }

        Assert.Equal([new CategoryRow(french, "French", false, false)], SmartRows.Categories(_database.Connection));
    }

    [Fact]
    public void Archive_DatabaseLockedByAnotherConnection_DoesNotThrowAndLeavesVocabularyNotArchived()
    {
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "food Combined 1");

        using (DatabaseLock.Hold(_database.Connection))
        {
            Rows().Archive(combined);
        }

        Assert.False(Assert.Single(SmartRows.Vocabularies(_database.Connection)).IsArchived);
    }

    private SmartMenuRows Rows() => new(_database.Connection);
}
