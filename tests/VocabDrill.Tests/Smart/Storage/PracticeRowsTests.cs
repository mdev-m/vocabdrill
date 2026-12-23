using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class PracticeRowsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryFolder _folder = new();

    private readonly SmartDatabase _database;

    public PracticeRowsTests()
    {
        _database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, Clock)).Database;
    }

    public void Dispose()
    {
        _database.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void Load_SyncedVocabulary_ReturnsLiveExercisesInPositionOrder()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var summer = SmartRows.InsertExercise(_database.Connection, food, 2, "summer", "été");
        var cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");

        var items = Rows().Load(food).Items;

        Assert.Equal([cat, summer], items.Select(item => item.Id));
        Assert.Equal(["cat", "summer"], items.Select(item => item.Exercise.Original));
    }

    [Fact]
    public void Load_SyncedVocabulary_SkipsRemovedExercises()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        SmartRows.InsertExercise(_database.Connection, food, 1, "dog", "chien", isRemoved: true);
        var cat = SmartRows.InsertExercise(_database.Connection, food, 2, "cat", "chat");

        var items = Rows().Load(food).Items;

        Assert.Equal([cat], items.Select(item => item.Id));
    }

    [Fact]
    public void Load_SyncedVocabulary_SkipsExercisesOfOtherVocabularies()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var seasons = SmartRows.InsertSyncedVocabulary(_database.Connection, "0b1c2d3e", "seasons");
        SmartRows.InsertExercise(_database.Connection, seasons, 1, "summer", "été");
        var cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");

        var items = Rows().Load(food).Items;

        Assert.Equal([cat], items.Select(item => item.Id));
    }

    [Fact]
    public void Load_SyncedVocabularyReferredToByCombinedVocabulary_ReturnsEachOwnExerciseOnce()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(_database.Connection, food, 2, "dog", "chien");
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "Combined 1");
        SmartRows.InsertCombinedExercise(_database.Connection, combined, dog, 1);
        SmartRows.InsertCombinedExercise(_database.Connection, combined, cat, 2);

        var items = Rows().Load(food).Items;

        Assert.Equal([cat, dog], items.Select(item => item.Id));
    }

    [Fact]
    public void Load_MissingSyncedVocabulary_ReturnsNoExercises()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food", isMissing: true);
        SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");

        var items = Rows().Load(food).Items;

        Assert.Empty(items);
    }

    [Fact]
    public void Load_Exercise_ReturnsOriginalTranslationTipAndRecording()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        SmartRows.InsertExercise(
            _database.Connection,
            food,
            1,
            "a window",
            "une fenêtre",
            tip: "Window in a house\n\nLa fenêtre est ouverte.",
            recording: "content/French/house/window.wav");

        var exercise = Assert.Single(Rows().Load(food).Items).Exercise;

        Assert.Equal("a window", exercise.Original);
        Assert.Equal("une fenêtre", exercise.Translation);
        Assert.Equal("Window in a house\n\nLa fenêtre est ouverte.", exercise.Tip);
        Assert.Equal("content/French/house/window.wav", exercise.Recording);
    }

    [Fact]
    public void Load_ExerciseWithDecomposedAccent_ReturnsTextAsStored()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        SmartRows.InsertExercise(_database.Connection, food, 1, "summer", "e\u0301te\u0301");

        var exercise = Assert.Single(Rows().Load(food).Items).Exercise;

        Assert.Equal("e\u0301te\u0301", exercise.Translation);
    }

    [Fact]
    public void Load_ExerciseSpokenOnOriginalSide_ReturnsSpokenSideOriginal()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat", spokenSide: "original");

        var item = Assert.Single(Rows().Load(food).Items);

        Assert.Equal(SpokenSide.Original, item.SpokenSide);
    }

    [Fact]
    public void Load_ExerciseSpokenOnTranslationSide_ReturnsSpokenSideTranslation()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat", spokenSide: "translation");

        var item = Assert.Single(Rows().Load(food).Items);

        Assert.Equal(SpokenSide.Translation, item.SpokenSide);
    }

    [Fact]
    public void Load_SyncedVocabulary_ReturnsItsNotes()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        SmartRows.SetNotes(_database.Connection, food, "Les noms des animaux\n\nUn chat, une chatte.");
        SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");

        var notes = Rows().Load(food).Notes;

        Assert.Equal("Les noms des animaux\n\nUn chat, une chatte.", notes);
    }

    [Fact]
    public void Load_CombinedVocabulary_ReturnsExercisesInItsOwnPositionOrder()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var seasons = SmartRows.InsertSyncedVocabulary(_database.Connection, "0b1c2d3e", "seasons");
        var cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(_database.Connection, food, 2, "dog", "chien");
        var summer = SmartRows.InsertExercise(_database.Connection, seasons, 1, "summer", "été");
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "Combined 1");
        SmartRows.InsertCombinedExercise(_database.Connection, combined, cat, 3);
        SmartRows.InsertCombinedExercise(_database.Connection, combined, summer, 1);
        SmartRows.InsertCombinedExercise(_database.Connection, combined, dog, 2);

        var items = Rows().Load(combined).Items;

        Assert.Equal([summer, dog, cat], items.Select(item => item.Id));
        Assert.Equal(["summer", "dog", "cat"], items.Select(item => item.Exercise.Original));
    }

    [Fact]
    public void Load_CombinedVocabulary_SkipsMembersOfOtherCombinedVocabularies()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var seasons = SmartRows.InsertSyncedVocabulary(_database.Connection, "0b1c2d3e", "seasons");
        var cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(_database.Connection, food, 2, "dog", "chien");
        var summer = SmartRows.InsertExercise(_database.Connection, seasons, 1, "summer", "été");
        var first = SmartRows.InsertCombinedVocabulary(_database.Connection, "Combined 1");
        var second = SmartRows.InsertCombinedVocabulary(_database.Connection, "Combined 2");
        SmartRows.InsertCombinedExercise(_database.Connection, first, cat, 1);
        SmartRows.InsertCombinedExercise(_database.Connection, second, dog, 1);
        SmartRows.InsertCombinedExercise(_database.Connection, second, summer, 2);

        var items = Rows().Load(first).Items;

        Assert.Equal([cat], items.Select(item => item.Id));
    }

    [Fact]
    public void Load_CombinedVocabulary_SkipsRemovedExercises()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(_database.Connection, food, 2, "dog", "chien", isRemoved: true);
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "food Combined 1");
        SmartRows.InsertCombinedExercise(_database.Connection, combined, dog, 1);
        SmartRows.InsertCombinedExercise(_database.Connection, combined, cat, 2);

        var items = Rows().Load(combined).Items;

        Assert.Equal([cat], items.Select(item => item.Id));
    }

    [Fact]
    public void Load_CombinedVocabulary_SkipsExercisesOfMissingVocabularies()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var seasons = SmartRows.InsertSyncedVocabulary(_database.Connection, "0b1c2d3e", "seasons", isMissing: true);
        var cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");
        var summer = SmartRows.InsertExercise(_database.Connection, seasons, 1, "summer", "été");
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "Combined 1");
        SmartRows.InsertCombinedExercise(_database.Connection, combined, summer, 1);
        SmartRows.InsertCombinedExercise(_database.Connection, combined, cat, 2);

        var items = Rows().Load(combined).Items;

        Assert.Equal([cat], items.Select(item => item.Id));
    }

    [Fact]
    public void Load_CombinedVocabulary_KeepsExercisesOfArchivedVocabularies()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var seasons = SmartRows.InsertSyncedVocabulary(_database.Connection, "0b1c2d3e", "seasons", isArchived: true);
        var cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");
        var summer = SmartRows.InsertExercise(_database.Connection, seasons, 1, "summer", "été");
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "Combined 1");
        SmartRows.InsertCombinedExercise(_database.Connection, combined, summer, 1);
        SmartRows.InsertCombinedExercise(_database.Connection, combined, cat, 2);

        var items = Rows().Load(combined).Items;

        Assert.Equal([summer, cat], items.Select(item => item.Id));
    }

    [Fact]
    public void Load_CombinedVocabulary_ReturnsTipRecordingAndSpokenSideOfEachExercise()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        var seasons = SmartRows.InsertSyncedVocabulary(_database.Connection, "0b1c2d3e", "seasons");
        var cat = SmartRows.InsertExercise(
            _database.Connection, food, 1, "cat", "chat", tip: "Un chat noir", recording: "content/French/food/cat.wav", spokenSide: "original");
        var summer = SmartRows.InsertExercise(_database.Connection, seasons, 1, "summer", "été");
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "Combined 1");
        SmartRows.InsertCombinedExercise(_database.Connection, combined, cat, 1);
        SmartRows.InsertCombinedExercise(_database.Connection, combined, summer, 2);

        var items = Rows().Load(combined).Items;

        Assert.Equal(["Un chat noir", ""], items.Select(item => item.Exercise.Tip));
        Assert.Equal(["content/French/food/cat.wav", ""], items.Select(item => item.Exercise.Recording));
        Assert.Equal([SpokenSide.Original, SpokenSide.Translation], items.Select(item => item.SpokenSide));
    }

    [Fact]
    public void Load_CombinedVocabulary_ReturnsEmptyNotes()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");
        SmartRows.SetNotes(_database.Connection, food, "Les noms des animaux");
        var cat = SmartRows.InsertExercise(_database.Connection, food, 1, "cat", "chat");
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, "food Combined 1");
        SmartRows.InsertCombinedExercise(_database.Connection, combined, cat, 1);

        var notes = Rows().Load(combined).Notes;

        Assert.Equal(string.Empty, notes);
    }

    private PracticeRows Rows() => new(_database.Connection);
}
