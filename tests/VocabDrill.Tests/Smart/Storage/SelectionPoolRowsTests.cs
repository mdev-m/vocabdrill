using Microsoft.Data.Sqlite;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SelectionPoolRowsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryDatabase _store = new(Clock);

    public void Dispose() => _store.Dispose();

    [Fact]
    public void Load_NoExercises_ReturnsEmpty()
    {
        SmartRows.InsertFood(Connection);

        var pool = Load();

        Assert.Empty(pool);
    }

    [Fact]
    public void Load_LiveExercisesOfTwoSyncedVocabularies_ReturnsOneCandidatePerExerciseInIdOrder()
    {
        var food = SmartRows.InsertFood(Connection);
        var seasons = SmartRows.InsertSeasons(Connection);
        var summer = SmartRows.InsertExercise(Connection, seasons, 1, "summer", "été");
        var dog = SmartRows.InsertExercise(Connection, food, 2, "dog", "chien");
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var pool = Load();

        Assert.Equal([summer, dog, cat], pool.Select(candidate => candidate.Item.Id));
    }

    [Fact]
    public void Load_ExercisesOfTwoSyncedVocabularies_ReturnsTheirVocabularyIds()
    {
        var food = SmartRows.InsertFood(Connection);
        var seasons = SmartRows.InsertSeasons(Connection);
        SmartRows.InsertExercise(Connection, seasons, 1, "summer", "été");
        SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var pool = Load();

        Assert.Equal([seasons, food], pool.Select(candidate => candidate.VocabularyId));
    }

    [Fact]
    public void Load_ExercisesOfVocabularyInCategoryAndOfVocabularyWithoutCategory_ReturnsCategoryIdOrNull()
    {
        var french = SmartRows.InsertCategory(Connection, "French");
        var food = SmartRows.InsertSyncedVocabularyAt(Connection, "7f3a9c2e", "French/food.txt", french);
        var animals = SmartRows.InsertSyncedVocabularyAt(Connection, "0b1c2d3e", "animals.txt", null);
        SmartRows.InsertExercise(Connection, food, 1, "bread", "pain");
        SmartRows.InsertExercise(Connection, animals, 1, "cat", "chat");

        var pool = Load();

        Assert.Equal([french, (long?)null], pool.Select(candidate => candidate.CategoryId));
    }

    [Fact]
    public void Load_ExerciseOfCollapsedCategoryReferredToByCombinedVocabularyInCombinedCategory_ReturnsCategoryIdOfItsSyncedVocabulary()
    {
        var french = SmartRows.InsertCategory(Connection, "French", isCollapsed: true);
        var food = SmartRows.InsertSyncedVocabularyAt(Connection, "7f3a9c2e", "French/food.txt", french);
        var bread = SmartRows.InsertExercise(Connection, food, 1, "bread", "pain");
        var combined = SmartRows.InsertCombinedVocabulary(Connection, "food Combined 1", SmartRows.InsertCombinedCategory(Connection));
        SmartRows.InsertCombinedExercise(Connection, combined, bread, 1);

        var candidate = Assert.Single(Load());

        Assert.Equal(french, candidate.CategoryId);
    }

    [Fact]
    public void Load_ExerciseReferredToByCombinedVocabulary_ReturnsIdOfItsSyncedVocabulary()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        var combined = SmartRows.InsertCombinedVocabulary(Connection, "Combined 1");
        SmartRows.InsertCombinedExercise(Connection, combined, cat, 1);

        var candidate = Assert.Single(Load());

        Assert.Equal(food, candidate.VocabularyId);
    }

    [Fact]
    public void Load_RemovedExercise_IsExcluded()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.InsertExercise(Connection, food, 1, "dog", "chien", isRemoved: true);
        var cat = SmartRows.InsertExercise(Connection, food, 2, "cat", "chat");

        var pool = Load();

        Assert.Equal([cat], pool.Select(candidate => candidate.Item.Id));
    }

    [Fact]
    public void Load_ExerciseOfMissingVocabulary_IsExcluded()
    {
        var food = SmartRows.InsertFood(Connection);
        var seasons = SmartRows.InsertSeasons(Connection, isMissing: true);
        SmartRows.InsertExercise(Connection, seasons, 1, "summer", "été");
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var pool = Load();

        Assert.Equal([cat], pool.Select(candidate => candidate.Item.Id));
    }

    [Fact]
    public void Load_ExerciseOfArchivedVocabulary_IsExcluded()
    {
        var food = SmartRows.InsertFood(Connection);
        var seasons = SmartRows.InsertSeasons(Connection, isArchived: true);
        SmartRows.InsertExercise(Connection, seasons, 1, "summer", "été");
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var pool = Load();

        Assert.Equal([cat], pool.Select(candidate => candidate.Item.Id));
    }

    [Fact]
    public void Load_ExerciseOfOtherType_IsExcluded()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.InsertExercise(Connection, food, 1, "dog", "chien", exerciseType: "Writing");
        var cat = SmartRows.InsertExercise(Connection, food, 2, "cat", "chat");

        var pool = Load();

        Assert.Equal([cat], pool.Select(candidate => candidate.Item.Id));
    }

    [Fact]
    public void Load_OtherTypeRequested_ReturnsOnlyExercisesOfThatType()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(Connection, food, 2, "dog", "chien", exerciseType: "Writing");

        var pool = Rows().Load("Writing");

        Assert.Equal([dog], pool.Select(candidate => candidate.Item.Id));
    }

    [Fact]
    public void Load_ExerciseReferredToByCombinedVocabularies_AppearsOnce()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(Connection, food, 2, "dog", "chien");
        var first = SmartRows.InsertCombinedVocabulary(Connection, "Combined 1");
        var second = SmartRows.InsertCombinedVocabulary(Connection, "Combined 2");
        SmartRows.InsertCombinedExercise(Connection, first, dog, 1);
        SmartRows.InsertCombinedExercise(Connection, first, cat, 2);
        SmartRows.InsertCombinedExercise(Connection, second, cat, 1);

        var pool = Load();

        Assert.Equal([cat, dog], pool.Select(candidate => candidate.Item.Id));
    }

    [Fact]
    public void Load_ExerciseOfArchivedVocabularyReferredToByCombinedVocabulary_IsExcluded()
    {
        var food = SmartRows.InsertFood(Connection);
        var seasons = SmartRows.InsertSeasons(Connection, isArchived: true);
        var summer = SmartRows.InsertExercise(Connection, seasons, 1, "summer", "été");
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        var combined = SmartRows.InsertCombinedVocabulary(Connection, "Combined 1");
        SmartRows.InsertCombinedExercise(Connection, combined, summer, 1);

        var pool = Load();

        Assert.Equal([cat], pool.Select(candidate => candidate.Item.Id));
    }

    [Fact]
    public void Load_Exercise_ReturnsOriginalTranslationTipAndRecording()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.InsertExercise(
            Connection,
            food,
            1,
            "a window",
            "une fenêtre",
            tip: "Window in a house\n\nLa fenêtre est ouverte.",
            recording: "content/French/house/window.wav");

        var exercise = Assert.Single(Load()).Item.Exercise;

        Assert.Equal("a window", exercise.Original);
        Assert.Equal("une fenêtre", exercise.Translation);
        Assert.Equal("Window in a house\n\nLa fenêtre est ouverte.", exercise.Tip);
        Assert.Equal("content/French/house/window.wav", exercise.Recording);
    }

    [Fact]
    public void Load_ExerciseSpokenOnOriginalSide_ReturnsSpokenSideOriginal()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.InsertExercise(Connection, food, 1, "cat", "chat", spokenSide: "original");

        var item = Assert.Single(Load()).Item;

        Assert.Equal(SpokenSide.Original, item.SpokenSide);
    }

    [Fact]
    public void Load_ExerciseSpokenOnTranslationSide_ReturnsSpokenSideTranslation()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.InsertExercise(Connection, food, 1, "cat", "chat", spokenSide: "translation");

        var item = Assert.Single(Load()).Item;

        Assert.Equal(SpokenSide.Translation, item.SpokenSide);
    }

    [Fact]
    public void Load_NeverPracticedExercise_ReturnsRateZeroNoAttemptsAndNoLastDate()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");

        var candidate = Assert.Single(Load());

        Assert.Equal(0d, candidate.SuccessRate);
        Assert.Equal(0, candidate.Attempts);
        Assert.Null(candidate.LastPracticed);
    }

    [Fact]
    public void Load_OneDateFiveCorrectOneWrong_ReturnsRateFiveSixths()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.InsertDay(Connection, SmartRows.InsertExercise(Connection, food, 1, "cat", "chat"), "2026-12-20", 5, 1);

        var candidate = Assert.Single(Load());

        Assert.Equal(5d / 6, candidate.SuccessRate, 12);
    }

    [Fact]
    public void Load_OneDateOnlyWrong_ReturnsRateZeroWithAttempts()
    {
        var food = SmartRows.InsertFood(Connection);
        SmartRows.InsertDay(Connection, SmartRows.InsertExercise(Connection, food, 1, "cat", "chat"), "2026-12-20", 0, 5);

        var candidate = Assert.Single(Load());

        Assert.Equal(0d, candidate.SuccessRate);
        Assert.Equal(5, candidate.Attempts);
    }

    [Fact]
    public void Load_ThirtyOneDates_RateUsesOnlyThirtyNewestDates()
    {
        var food = SmartRows.InsertFood(Connection);
        ThirtyOneDates(SmartRows.InsertExercise(Connection, food, 1, "cat", "chat"));

        var candidate = Assert.Single(Load());

        Assert.Equal(1d, candidate.SuccessRate);
    }

    [Fact]
    public void Load_ThirtyOneDates_AttemptsCountAllDates()
    {
        var food = SmartRows.InsertFood(Connection);
        ThirtyOneDates(SmartRows.InsertExercise(Connection, food, 1, "cat", "chat"));

        var candidate = Assert.Single(Load());

        Assert.Equal(80, candidate.Attempts);
    }

    [Fact]
    public void Load_SeveralDates_SumsCorrectAndWrongIntoAttempts()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        SmartRows.InsertDay(Connection, cat, "2026-12-01", 2, 1);
        SmartRows.InsertDay(Connection, cat, "2026-12-15", 3, 4);

        var candidate = Assert.Single(Load());

        Assert.Equal(10, candidate.Attempts);
    }

    [Fact]
    public void Load_SeveralDates_ReturnsNewestDateAsLastPracticed()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        SmartRows.InsertDay(Connection, cat, "2026-12-15", 1, 0);
        SmartRows.InsertDay(Connection, cat, "2026-12-21", 0, 1);
        SmartRows.InsertDay(Connection, cat, "2026-11-30", 1, 1);

        var candidate = Assert.Single(Load());

        Assert.Equal(new DateOnly(2026, 12, 21), candidate.LastPracticed);
    }

    [Fact]
    public void Load_TwoExercises_KeepsEachHistoryApart()
    {
        var food = SmartRows.InsertFood(Connection);
        var cat = SmartRows.InsertExercise(Connection, food, 1, "cat", "chat");
        var dog = SmartRows.InsertExercise(Connection, food, 2, "dog", "chien");
        SmartRows.InsertExercise(Connection, food, 3, "summer", "été");
        SmartRows.InsertDay(Connection, cat, "2026-12-10", 3, 1);
        SmartRows.InsertDay(Connection, dog, "2026-12-20", 1, 1);
        SmartRows.InsertDay(Connection, dog, "2026-12-21", 0, 2);

        var pool = Load();

        Assert.Equal([0.75, 0.25, 0d], pool.Select(candidate => candidate.SuccessRate));
        Assert.Equal([4, 4, 0], pool.Select(candidate => candidate.Attempts));
        Assert.Equal(
            [new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 21), (DateOnly?)null],
            pool.Select(candidate => candidate.LastPracticed));
    }

    [Fact]
    public void Load_DaysOfRemovedExercise_AreNotReturned()
    {
        var food = SmartRows.InsertFood(Connection);
        var dog = SmartRows.InsertExercise(Connection, food, 1, "dog", "chien", isRemoved: true);
        var cat = SmartRows.InsertExercise(Connection, food, 2, "cat", "chat");
        SmartRows.InsertDay(Connection, dog, "2026-12-20", 4, 0);

        var candidate = Assert.Single(Load());

        Assert.Equal(cat, candidate.Item.Id);
        Assert.Equal(0, candidate.Attempts);
    }

    private SqliteConnection Connection => _store.Connection;

    private SelectionPoolRows Rows() => new(Connection);

    private IReadOnlyList<SelectionCandidate> Load() => Rows().Load("Translation");

    private void ThirtyOneDates(long exerciseId)
    {
        var newest = new DateOnly(2026, 12, 20);
        for (var day = 0; day < 30; day++)
        {
            SmartRows.InsertDay(Connection, exerciseId, newest.AddDays(-day), 1, 0);
        }

        SmartRows.InsertDay(Connection, exerciseId, newest.AddDays(-30), 0, 50);
    }
}
