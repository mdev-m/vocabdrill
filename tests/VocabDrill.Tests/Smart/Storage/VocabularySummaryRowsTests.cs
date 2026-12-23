using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class VocabularySummaryRowsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryFolder _folder = new();

    private readonly SmartDatabase _database;

    public VocabularySummaryRowsTests()
    {
        _database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, Clock)).Database;
    }

    public void Dispose()
    {
        _database.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void Load_NoVocabularies_ReturnsEmpty()
    {
        var summaries = Load();

        Assert.Empty(summaries);
    }

    [Fact]
    public void Load_VocabularyWithoutExercises_ReturnsZeroWordsRateZeroAndNoDate()
    {
        var food = Food();

        var summary = Load()[food];

        Assert.Equal(new VocabularySummary(0, 0d, null), summary);
    }

    [Fact]
    public void Load_TwoLiveExercises_CountsTwoWords()
    {
        var food = Food();
        Exercise(food, 1, "cat", "chat");
        Exercise(food, 2, "summer", "été");

        var summary = Load()[food];

        Assert.Equal(2, summary.Words);
    }

    [Fact]
    public void Load_RemovedExercise_IsNotCountedInWords()
    {
        var food = Food();
        Exercise(food, 1, "cat", "chat");
        Exercise(food, 2, "summer", "été", isRemoved: true);

        var summary = Load()[food];

        Assert.Equal(1, summary.Words);
    }

    [Fact]
    public void Load_LiveExercisesWithoutAttempts_ReturnsRateZeroAndNoDate()
    {
        var food = Food();
        Exercise(food, 1, "cat", "chat");

        var summary = Load()[food];

        Assert.Equal(new VocabularySummary(1, 0d, null), summary);
    }

    [Fact]
    public void Load_ThreeExercisesWithRatesOneHalfAndZero_ReturnsMeanOneHalf()
    {
        var food = Food();
        Day(Exercise(food, 1, "cat", "chat"), "2026-12-20", 3, 0);
        Day(Exercise(food, 2, "dog", "chien"), "2026-12-20", 1, 1);
        Day(Exercise(food, 3, "summer", "été"), "2026-12-20", 0, 5);

        var summary = Load()[food];

        Assert.Equal(0.5, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_OneDateWithCorrect5AndWrong1_ReturnsFiveSixths()
    {
        var food = Food();
        Day(Exercise(food, 1, "cat", "chat"), "2026-12-20", 5, 1);

        var summary = Load()[food];

        Assert.Equal(5d / 6, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_LiveExerciseWithoutAttempts_CountsAsZeroInMean()
    {
        var food = Food();
        Day(Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        Exercise(food, 2, "summer", "été");

        var summary = Load()[food];

        Assert.Equal(0.5, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_TwoDatesOfOneExercise_DividesCorrectByAllAttempts()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Day(cat, "2026-12-20", 1, 0);
        Day(cat, "2026-12-21", 1, 3);

        var summary = Load()[food];

        Assert.Equal(0.4, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_31DatesWithWrongOldest_CountsOnly30NewestDates()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Day(cat, "2026-10-31", 0, 50);
        for (var day = 1; day <= 30; day++)
        {
            Day(cat, $"2026-11-{day:00}", 1, 0);
        }

        var summary = Load()[food];

        Assert.Equal(1d, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_30DatesWithWrongOldest_CountsOldestDate()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Day(cat, "2026-10-31", 0, 1);
        for (var day = 1; day <= 29; day++)
        {
            Day(cat, $"2026-11-{day:00}", 1, 0);
        }

        var summary = Load()[food];

        Assert.Equal(29d / 30, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_RemovedExerciseWithWrongAttempts_IsNotCountedInRate()
    {
        var food = Food();
        Day(Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        Day(Exercise(food, 2, "summer", "été", isRemoved: true), "2026-12-20", 0, 1);

        var summary = Load()[food];

        Assert.Equal(1d, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_ExercisesPracticedOnSeveralDates_ReturnsNewestDate()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Day(cat, "2026-11-30", 1, 0);
        Day(cat, "2026-12-20", 1, 0);
        Day(Exercise(food, 2, "summer", "été"), "2026-12-22", 0, 1);

        var summary = Load()[food];

        Assert.Equal(new DateOnly(2026, 12, 22), summary.LastPracticed);
    }

    [Fact]
    public void Load_RemovedExercisePracticedLater_IsNotUsedForLastPracticed()
    {
        var food = Food();
        Day(Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        Day(Exercise(food, 2, "summer", "été", isRemoved: true), "2026-12-22", 1, 0);

        var summary = Load()[food];

        Assert.Equal(new DateOnly(2026, 12, 20), summary.LastPracticed);
    }

    [Fact]
    public void Load_OnlyRemovedExercisePracticed_ReturnsNoDate()
    {
        var food = Food();
        Exercise(food, 1, "cat", "chat");
        Day(Exercise(food, 2, "summer", "été", isRemoved: true), "2026-12-22", 1, 0);

        var summary = Load()[food];

        Assert.Null(summary.LastPracticed);
    }

    [Fact]
    public void Load_MissingVocabulary_CountsNoWords()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food", isMissing: true);
        Day(Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);

        var summary = Load()[food];

        Assert.Equal(new VocabularySummary(0, 0d, null), summary);
    }

    [Fact]
    public void Load_TwoVocabularies_KeepsTheirExercisesApart()
    {
        var food = Food();
        var verbs = SmartRows.InsertSyncedVocabulary(_database.Connection, "c1d2e3f4", "verbs");
        Day(Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        Day(Exercise(verbs, 1, "to eat", "manger"), "2026-12-22", 0, 1);
        Exercise(verbs, 2, "to drink", "boire");

        var summaries = Load();

        Assert.Equal(
            [new VocabularySummary(1, 1d, new DateOnly(2026, 12, 20)), new VocabularySummary(2, 0d, new DateOnly(2026, 12, 22))],
            [summaries[food], summaries[verbs]]);
    }

    [Fact]
    public void Load_CombinedVocabulary_CountsReferencedExercises()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Exercise(food, 2, "dog", "chien");
        var summer = Exercise(food, 3, "summer", "été");
        var combined = Combined(cat, summer);

        var summary = Load()[combined];

        Assert.Equal(2, summary.Words);
    }

    [Fact]
    public void Load_CombinedVocabulary_RatesOnlyReferencedExercises()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Day(cat, "2026-12-20", 1, 0);
        Day(Exercise(food, 2, "dog", "chien"), "2026-12-20", 0, 1);
        var summer = Exercise(food, 3, "summer", "été");
        var combined = Combined(cat, summer);

        var summary = Load()[combined];

        Assert.Equal(0.5, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_CombinedVocabulary_ReturnsNewestDateOfReferencedExercises()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Day(cat, "2026-12-20", 1, 0);
        Day(Exercise(food, 2, "dog", "chien"), "2026-12-22", 1, 0);
        var combined = Combined(cat);

        var summary = Load()[combined];

        Assert.Equal(new DateOnly(2026, 12, 20), summary.LastPracticed);
    }

    [Fact]
    public void Load_CombinedVocabularyWithRemovedExercise_SkipsRemovedExercise()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Day(cat, "2026-12-20", 1, 0);
        var summer = Exercise(food, 2, "summer", "été", isRemoved: true);
        Day(summer, "2026-12-22", 0, 1);
        var combined = Combined(cat, summer);

        var summary = Load()[combined];

        Assert.Equal(new VocabularySummary(1, 1d, new DateOnly(2026, 12, 20)), summary);
    }

    [Fact]
    public void Load_CombinedVocabularyWithExerciseOfMissingVocabulary_SkipsThatExercise()
    {
        var food = Food();
        var verbs = SmartRows.InsertSyncedVocabulary(_database.Connection, "c1d2e3f4", "verbs", isMissing: true);
        var cat = Exercise(food, 1, "cat", "chat");
        Day(cat, "2026-12-20", 1, 0);
        var toEat = Exercise(verbs, 1, "to eat", "manger");
        Day(toEat, "2026-12-22", 0, 1);
        var combined = Combined(cat, toEat);

        var summary = Load()[combined];

        Assert.Equal(new VocabularySummary(1, 1d, new DateOnly(2026, 12, 20)), summary);
    }

    [Fact]
    public void Load_CombinedVocabularyWithExerciseOfArchivedVocabulary_CountsThatExercise()
    {
        var verbs = SmartRows.InsertSyncedVocabulary(_database.Connection, "c1d2e3f4", "verbs", isArchived: true);
        var toEat = Exercise(verbs, 1, "to eat", "manger");
        Day(toEat, "2026-12-22", 0, 1);
        var combined = Combined(toEat);

        var summary = Load()[combined];

        Assert.Equal(new VocabularySummary(1, 0d, new DateOnly(2026, 12, 22)), summary);
    }

    [Fact]
    public void Load_CombinedVocabularyWithoutLiveExercises_ReturnsZeroWordsRateZeroAndNoDate()
    {
        var food = Food();
        var summer = Exercise(food, 1, "summer", "été", isRemoved: true);
        Day(summer, "2026-12-22", 1, 0);
        var combined = Combined(summer);

        var summary = Load()[combined];

        Assert.Equal(new VocabularySummary(0, 0d, null), summary);
    }

    [Fact]
    public void Load_ExerciseReferencedByCombinedVocabulary_StaysCountedOnceInItsVocabulary()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Exercise(food, 2, "summer", "été");
        Combined(cat);

        var summary = Load()[food];

        Assert.Equal(2, summary.Words);
    }

    [Fact]
    public void Load_ArchivedVocabulary_ReturnsItsSummary()
    {
        var food = SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food", isArchived: true);
        Day(Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        Exercise(food, 2, "summer", "été");

        var summary = Load()[food];

        Assert.Equal(new VocabularySummary(2, 0.5, new DateOnly(2026, 12, 20)), summary);
    }

    [Fact]
    public void Load_ExerciseReferencedByTwoCombinedVocabularies_CountsInBoth()
    {
        var food = Food();
        var cat = Exercise(food, 1, "cat", "chat");
        Day(cat, "2026-12-20", 1, 0);
        var summer = Exercise(food, 2, "summer", "été");
        var first = Combined("food Combined 1", cat, summer);
        var second = Combined("food Combined 2", cat);

        var summaries = Load();

        Assert.Equal(
            [new VocabularySummary(2, 0.5, new DateOnly(2026, 12, 20)), new VocabularySummary(1, 1d, new DateOnly(2026, 12, 20))],
            [summaries[first], summaries[second]]);
    }

    private IReadOnlyDictionary<long, VocabularySummary> Load() => new VocabularySummaryRows(_database.Connection).Load();

    private long Food() => SmartRows.InsertSyncedVocabulary(_database.Connection, "7f3a9c2e", "food");

    private long Exercise(long vocabularyId, long position, string original, string translation, bool isRemoved = false) =>
        SmartRows.InsertExercise(_database.Connection, vocabularyId, position, original, translation, isRemoved);

    private void Day(long exerciseId, string date, long correct, long wrong) =>
        SmartRows.InsertExerciseDay(_database.Connection, new ExerciseDayRow(exerciseId, date, correct, wrong));

    private long Combined(params long[] exerciseIds) => Combined("food Combined 1", exerciseIds);

    private long Combined(string name, params long[] exerciseIds)
    {
        var combined = SmartRows.InsertCombinedVocabulary(_database.Connection, name);
        for (var index = 0; index < exerciseIds.Length; index++)
        {
            SmartRows.InsertCombinedExercise(_database.Connection, combined, exerciseIds[index], index + 1);
        }

        return combined;
    }
}
