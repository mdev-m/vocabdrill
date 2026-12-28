using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class VocabularySummaryRowsTests : IDisposable
{
    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryDatabase _store = new(Clock);

    public void Dispose() => _store.Dispose();

    [Fact]
    public void Load_NoVocabularies_ReturnsEmpty()
    {
        var summaries = Load();

        Assert.Empty(summaries);
    }

    [Fact]
    public void Load_VocabularyWithoutExercises_ReturnsZeroWordsRateZeroRepetitionsZeroAndNoDate()
    {
        var food = SmartRows.InsertFood(_store.Connection);

        var summary = Load()[food];

        Assert.Equal(new VocabularySummary(0, 0d, 0, null), summary);
    }

    [Fact]
    public void Load_TwoLiveExercises_CountsTwoWords()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        Exercise(food, 1, "cat", "chat");
        Exercise(food, 2, "summer", "été");

        var summary = Load()[food];

        Assert.Equal(2, summary.Words);
    }

    [Fact]
    public void Load_RemovedExercise_IsNotCountedInWords()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        Exercise(food, 1, "cat", "chat");
        Exercise(food, 2, "summer", "été", isRemoved: true);

        var summary = Load()[food];

        Assert.Equal(1, summary.Words);
    }

    [Fact]
    public void Load_LiveExercisesWithoutAttempts_ReturnsRateZeroRepetitionsZeroAndNoDate()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        Exercise(food, 1, "cat", "chat");

        var summary = Load()[food];

        Assert.Equal(new VocabularySummary(1, 0d, 0, null), summary);
    }

    [Fact]
    public void Load_ThreeExercisesWithRatesOneHalfAndZero_ReturnsMeanOneHalf()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 3, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "dog", "chien"), "2026-12-20", 1, 1);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 3, "summer", "été"), "2026-12-20", 0, 5);

        var summary = Load()[food];

        Assert.Equal(0.5, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_OneDateWithCorrect5AndWrong1_ReturnsFiveSixths()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 5, 1);

        var summary = Load()[food];

        Assert.Equal(5d / 6, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_LiveExerciseWithoutAttempts_CountsAsZeroInMean()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        Exercise(food, 2, "summer", "été");

        var summary = Load()[food];

        Assert.Equal(0.5, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_TwoDatesOfOneExercise_DividesCorrectByAllAttempts()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 1, 0);
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-21", 1, 3);

        var summary = Load()[food];

        Assert.Equal(0.4, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_31DatesWithWrongOldest_CountsOnly30NewestDates()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-10-31", 0, 50);
        for (var day = 1; day <= 30; day++)
        {
            SmartRows.InsertDay(_store.Connection, cat, $"2026-11-{day:00}", 1, 0);
        }

        var summary = Load()[food];

        Assert.Equal(1d, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_30DatesWithWrongOldest_CountsOldestDate()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-10-31", 0, 1);
        for (var day = 1; day <= 29; day++)
        {
            SmartRows.InsertDay(_store.Connection, cat, $"2026-11-{day:00}", 1, 0);
        }

        var summary = Load()[food];

        Assert.Equal(29d / 30, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_RemovedExerciseWithWrongAttempts_IsNotCountedInRate()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "summer", "été", isRemoved: true), "2026-12-20", 0, 1);

        var summary = Load()[food];

        Assert.Equal(1d, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_ExercisesPracticedOnSeveralDates_ReturnsNewestDate()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-11-30", 1, 0);
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 1, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "summer", "été"), "2026-12-22", 0, 1);

        var summary = Load()[food];

        Assert.Equal(new DateOnly(2026, 12, 22), summary.LastPracticed);
    }

    [Fact]
    public void Load_RemovedExercisePracticedLater_IsNotUsedForLastPracticed()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "summer", "été", isRemoved: true), "2026-12-22", 1, 0);

        var summary = Load()[food];

        Assert.Equal(new DateOnly(2026, 12, 20), summary.LastPracticed);
    }

    [Fact]
    public void Load_OnlyRemovedExercisePracticed_ReturnsNoDate()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "summer", "été", isRemoved: true), "2026-12-22", 1, 0);

        var summary = Load()[food];

        Assert.Null(summary.LastPracticed);
    }

    [Fact]
    public void Load_MissingVocabulary_CountsNoWords()
    {
        var food = SmartRows.InsertSyncedVocabulary(_store.Connection, "7f3a9c2e", "food", isMissing: true);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);

        var summary = Load()[food];

        Assert.Equal(new VocabularySummary(0, 0d, 0, null), summary);
    }

    [Fact]
    public void Load_TwoVocabularies_KeepsTheirExercisesApart()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var verbs = SmartRows.InsertSyncedVocabulary(_store.Connection, "c1d2e3f4", "verbs");
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(verbs, 1, "to eat", "manger"), "2026-12-22", 0, 1);
        Exercise(verbs, 2, "to drink", "boire");

        var summaries = Load();

        Assert.Equal(
            [new VocabularySummary(1, 1d, 1, new DateOnly(2026, 12, 20)), new VocabularySummary(2, 0d, 0, new DateOnly(2026, 12, 22))],
            [summaries[food], summaries[verbs]]);
    }

    [Fact]
    public void Load_CombinedVocabulary_CountsReferencedExercises()
    {
        var food = SmartRows.InsertFood(_store.Connection);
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
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 1, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "dog", "chien"), "2026-12-20", 0, 1);
        var summer = Exercise(food, 3, "summer", "été");
        var combined = Combined(cat, summer);

        var summary = Load()[combined];

        Assert.Equal(0.5, summary.SuccessRate, 12);
    }

    [Fact]
    public void Load_CombinedVocabulary_ReturnsNewestDateOfReferencedExercises()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 1, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "dog", "chien"), "2026-12-22", 1, 0);
        var combined = Combined(cat);

        var summary = Load()[combined];

        Assert.Equal(new DateOnly(2026, 12, 20), summary.LastPracticed);
    }

    [Fact]
    public void Load_CombinedVocabularyWithRemovedExercise_SkipsRemovedExercise()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 1, 0);
        var summer = Exercise(food, 2, "summer", "été", isRemoved: true);
        SmartRows.InsertDay(_store.Connection, summer, "2026-12-22", 0, 1);
        var combined = Combined(cat, summer);

        var summary = Load()[combined];

        Assert.Equal(new VocabularySummary(1, 1d, 1, new DateOnly(2026, 12, 20)), summary);
    }

    [Fact]
    public void Load_CombinedVocabularyWithExerciseOfMissingVocabulary_SkipsThatExercise()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var verbs = SmartRows.InsertSyncedVocabulary(_store.Connection, "c1d2e3f4", "verbs", isMissing: true);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 1, 0);
        var toEat = Exercise(verbs, 1, "to eat", "manger");
        SmartRows.InsertDay(_store.Connection, toEat, "2026-12-22", 0, 1);
        var combined = Combined(cat, toEat);

        var summary = Load()[combined];

        Assert.Equal(new VocabularySummary(1, 1d, 1, new DateOnly(2026, 12, 20)), summary);
    }

    [Fact]
    public void Load_CombinedVocabularyWithExerciseOfArchivedVocabulary_CountsThatExercise()
    {
        var verbs = SmartRows.InsertSyncedVocabulary(_store.Connection, "c1d2e3f4", "verbs", isArchived: true);
        var toEat = Exercise(verbs, 1, "to eat", "manger");
        SmartRows.InsertDay(_store.Connection, toEat, "2026-12-22", 0, 1);
        var combined = Combined(toEat);

        var summary = Load()[combined];

        Assert.Equal(new VocabularySummary(1, 0d, 0, new DateOnly(2026, 12, 22)), summary);
    }

    [Fact]
    public void Load_CombinedVocabularyWithoutLiveExercises_ReturnsZeroWordsRateZeroRepetitionsZeroAndNoDate()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var summer = Exercise(food, 1, "summer", "été", isRemoved: true);
        SmartRows.InsertDay(_store.Connection, summer, "2026-12-22", 1, 0);
        var combined = Combined(summer);

        var summary = Load()[combined];

        Assert.Equal(new VocabularySummary(0, 0d, 0, null), summary);
    }

    [Fact]
    public void Load_ExerciseReferencedByCombinedVocabulary_StaysCountedOnceInItsVocabulary()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        Exercise(food, 2, "summer", "été");
        Combined(cat);

        var summary = Load()[food];

        Assert.Equal(2, summary.Words);
    }

    [Fact]
    public void Load_ArchivedVocabulary_ReturnsItsSummary()
    {
        var food = SmartRows.InsertSyncedVocabulary(_store.Connection, "7f3a9c2e", "food", isArchived: true);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 1, 0);
        Exercise(food, 2, "summer", "été");

        var summary = Load()[food];

        Assert.Equal(new VocabularySummary(2, 0.5, 0, new DateOnly(2026, 12, 20)), summary);
    }

    [Fact]
    public void Load_ExerciseReferencedByTwoCombinedVocabularies_CountsInBoth()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 1, 0);
        var summer = Exercise(food, 2, "summer", "été");
        var first = Combined("food Combined 1", cat, summer);
        var second = Combined("food Combined 2", cat);

        var summaries = Load();

        Assert.Equal(
            [new VocabularySummary(2, 0.5, 0, new DateOnly(2026, 12, 20)), new VocabularySummary(1, 1d, 1, new DateOnly(2026, 12, 20))],
            [summaries[first], summaries[second]]);
    }

    [Theory]
    [InlineData(new long[] { 2, 3, 2 }, new long[] { 0, 0, 0 }, 2)]
    [InlineData(new long[] { 4, 4, 4 }, new long[] { 0, 0, 0 }, 4)]
    [InlineData(new long[] { 3, 3, 3 }, new long[] { 0, 0, 0 }, 3)]
    [InlineData(new long[] { 4, 4, 4 }, new long[] { 1, 1, 1 }, 4)]
    [InlineData(new long[] { 5, 5, 4 }, new long[] { 3, 1, 0 }, 4)]
    public void Load_ThreeExercisesWithAttempts_ReturnsSmallestCorrectCountAsRepetitions(long[] correct, long[] wrong, int expected)
    {
        var food = SmartRows.InsertFood(_store.Connection);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", correct[0], wrong[0]);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "dog", "chien"), "2026-12-20", correct[1], wrong[1]);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 3, "summer", "été"), "2026-12-20", correct[2], wrong[2]);

        var summary = Load()[food];

        Assert.Equal(expected, summary.Repetitions);
    }

    [Fact]
    public void Load_NewExerciseAmongPracticedOnes_ReturnsRepetitionsZero()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 5, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "dog", "chien"), "2026-12-20", 5, 0);
        Exercise(food, 3, "summer", "été");

        var summary = Load()[food];

        Assert.Equal(0, summary.Repetitions);
    }

    [Fact]
    public void Load_ExercisePracticedOn31Dates_CountsCorrectAttemptsOfAllDatesInRepetitions()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-10-31", 5, 0);
        for (var day = 1; day <= 30; day++)
        {
            SmartRows.InsertDay(_store.Connection, cat, $"2026-11-{day:00}", 1, 0);
        }

        var summary = Load()[food];

        Assert.Equal(35, summary.Repetitions);
    }

    [Fact]
    public void Load_ExerciseWithWrongAttempts_CountsOnlyCorrectAttemptsInRepetitions()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 3, 9);
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-21", 1, 2);

        var summary = Load()[food];

        Assert.Equal(4, summary.Repetitions);
    }

    [Fact]
    public void Load_RemovedExerciseWithFewerCorrectAttempts_IsIgnoredInRepetitions()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 1, "cat", "chat"), "2026-12-20", 4, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "summer", "été", isRemoved: true), "2026-12-20", 1, 0);

        var summary = Load()[food];

        Assert.Equal(4, summary.Repetitions);
    }

    [Fact]
    public void Load_CombinedVocabularyWithAllExercisesOfItsSource_ReturnsSameRepetitionsForBoth()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        var summer = Exercise(food, 2, "summer", "été");
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 5, 0);
        SmartRows.InsertDay(_store.Connection, summer, "2026-12-20", 2, 0);
        var combined = Combined(cat, summer);

        var summaries = Load();

        Assert.Equal([2, 2], [summaries[food].Repetitions, summaries[combined].Repetitions]);
    }

    [Fact]
    public void Load_CombinedVocabularyWithPartOfItsSource_TakesRepetitionsOnlyFromReferencedExercises()
    {
        var food = SmartRows.InsertFood(_store.Connection);
        var cat = Exercise(food, 1, "cat", "chat");
        SmartRows.InsertDay(_store.Connection, cat, "2026-12-20", 5, 0);
        SmartRows.InsertDay(_store.Connection, Exercise(food, 2, "summer", "été"), "2026-12-20", 2, 0);
        var combined = Combined(cat);

        var summary = Load()[combined];

        Assert.Equal(5, summary.Repetitions);
    }

    private IReadOnlyDictionary<long, VocabularySummary> Load() => new VocabularySummaryRows(_store.Connection).Load();

    private long Exercise(long vocabularyId, long position, string original, string translation, bool isRemoved = false) =>
        SmartRows.InsertExercise(_store.Connection, vocabularyId, position, original, translation, isRemoved);

    private long Combined(params long[] exerciseIds) => Combined("food Combined 1", exerciseIds);

    private long Combined(string name, params long[] exerciseIds)
    {
        var combined = SmartRows.InsertCombinedVocabulary(_store.Connection, name);
        for (var index = 0; index < exerciseIds.Length; index++)
        {
            SmartRows.InsertCombinedExercise(_store.Connection, combined, exerciseIds[index], index + 1);
        }

        return combined;
    }
}
