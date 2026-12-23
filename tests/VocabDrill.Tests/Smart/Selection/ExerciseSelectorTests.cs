namespace VocabDrill.Tests;

public sealed class ExerciseSelectorTests
{
    private const int SuccessRateForSuccess = 80;
    private const int Seeds = 64;

    private static readonly (string Original, string Translation)[] Words =
    [
        ("cat", "chat"),
        ("dog", "chien"),
        ("house", "maison"),
        ("tree", "arbre"),
        ("book", "livre"),
        ("water", "eau"),
        ("bread", "pain"),
        ("apple", "pomme"),
        ("car", "voiture"),
        ("door", "porte"),
        ("window", "fenêtre"),
        ("chair", "chaise"),
        ("school", "école"),
        ("summer", "été"),
        ("winter", "hiver"),
        ("sun", "soleil"),
        ("moon", "lune"),
        ("sea", "mer"),
        ("bird", "oiseau"),
        ("horse", "cheval"),
        ("cheese", "fromage"),
        ("river", "rivière"),
        ("garden", "jardin"),
    ];

    [Fact]
    public void Select_EmptyPool_ReturnsEmpty()
    {
        var selected = Select(SelectionCriterion.Weakest, 20);

        Assert.Empty(selected);
    }

    [Fact]
    public void Select_Weakest_OrdersPracticedByRateAscending()
    {
        var selected = Select(
            SelectionCriterion.Weakest,
            20,
            Practiced(1, 0.6, Date(1, 1), attempts: 1),
            Practiced(2, 0.2, Date(12, 20), attempts: 9),
            Practiced(3, 0.9, Date(2, 1), attempts: 2),
            Practiced(4, 0.4, Date(6, 1), attempts: 5));

        Assert.Equal([2L, 4L, 1L, 3L], Ids(selected));
    }

    [Fact]
    public void Select_Weakest_ExcludesNewExercises()
    {
        var selected = Select(
            SelectionCriterion.Weakest,
            20,
            New(1),
            Candidate(2, Words[1].Translation, 0d, 3, Date(12, 1)),
            Practiced(3, 0.5, Date(12, 2)));

        Assert.Equal([3L], Ids(selected));
    }

    [Fact]
    public void Select_Weakest_StopsAtWordCount()
    {
        var selected = Select(
            SelectionCriterion.Weakest,
            2,
            Practiced(1, 0.6, Date(12, 1)),
            Practiced(2, 0.2, Date(12, 1)),
            Practiced(3, 0.9, Date(12, 1)),
            Practiced(4, 0.4, Date(12, 1)));

        Assert.Equal([2L, 4L], Ids(selected));
    }

    [Fact]
    public void Select_LeastPracticed_OrdersPracticedByAttemptsAscending()
    {
        var selected = Select(
            SelectionCriterion.LeastPracticed,
            20,
            Practiced(1, 0.2, Date(1, 1), attempts: 7),
            Practiced(2, 0.9, Date(12, 20), attempts: 2),
            Practiced(3, 0.1, Date(2, 1), attempts: 12),
            Practiced(4, 0.6, Date(6, 1), attempts: 5));

        Assert.Equal([2L, 4L, 1L, 3L], Ids(selected));
    }

    [Fact]
    public void Select_LeastPracticed_ExcludesNewExercises()
    {
        var selected = Select(
            SelectionCriterion.LeastPracticed,
            20,
            New(1),
            Candidate(2, Words[1].Translation, 0d, 1, Date(12, 1)),
            Practiced(3, 0.5, Date(12, 2), attempts: 9));

        Assert.Equal([3L], Ids(selected));
    }

    [Fact]
    public void Select_NotPracticedForLong_OrdersPracticedByLastPracticeDateAscending()
    {
        var selected = Select(
            SelectionCriterion.NotPracticedForLong,
            20,
            Practiced(1, 0.2, Date(12, 5), attempts: 1),
            Practiced(2, 0.9, Date(3, 1), attempts: 9),
            Practiced(3, 0.1, Date(12, 20), attempts: 2),
            Practiced(4, 0.6, Date(6, 10), attempts: 5));

        Assert.Equal([2L, 4L, 1L, 3L], Ids(selected));
    }

    [Fact]
    public void Select_NotPracticedForLong_ExcludesNewExercises()
    {
        var selected = Select(
            SelectionCriterion.NotPracticedForLong,
            20,
            New(1),
            Candidate(2, Words[1].Translation, 0d, 3, Date(1, 1)),
            Practiced(3, 0.5, Date(12, 1)));

        Assert.Equal([3L], Ids(selected));
    }

    [Fact]
    public void Select_NewOnly_ReturnsOnlyNewExercises()
    {
        var selected = Select(
            SelectionCriterion.NewOnly,
            20,
            New(1),
            Practiced(2, 0.5, Date(12, 1)),
            New(3),
            Practiced(4, 0.9, Date(12, 1)),
            New(5));

        Assert.Equal([1L, 3L, 5L], Ids(selected).Order());
    }

    [Fact]
    public void Select_NewOnly_ExerciseWithOnlyWrongAttempts_IsNew()
    {
        var selected = Select(
            SelectionCriterion.NewOnly,
            20,
            Candidate(1, Words[0].Translation, 0d, 3, Date(12, 1)));

        Assert.Equal([1L], Ids(selected));
    }

    [Fact]
    public void Select_NewOnly_OrdersAtRandom()
    {
        SelectionCandidate[] pool = [New(1), New(2), New(3)];

        var firsts = Enumerable.Range(0, Seeds)
            .Select(seed => ExerciseSelector.Select(pool, SelectionCriterion.NewOnly, 20, SuccessRateForSuccess, new Random(seed))[0].Id)
            .Distinct()
            .Order();

        Assert.Equal([1L, 2L, 3L], firsts);
    }

    [Fact]
    public void Select_ReviewKnown_OrdersKnownByLastPracticeDateAscending()
    {
        var selected = Select(
            SelectionCriterion.ReviewKnown,
            20,
            Practiced(1, 0.9, Date(12, 10), attempts: 1),
            Practiced(2, 1.0, Date(2, 1), attempts: 9),
            Practiced(3, 0.85, Date(7, 1), attempts: 5),
            Practiced(4, 0.5, Date(1, 1), attempts: 2),
            New(5));

        Assert.Equal([2L, 3L, 1L], Ids(selected));
    }

    [Theory]
    [InlineData(0.79, false)]
    [InlineData(0.7999999999999999, true)]
    [InlineData(0.8, true)]
    [InlineData(1.0, true)]
    public void Select_ReviewKnown_RateAgainstThreshold80_IsKnownWhenWholePercentReachesIt(double rate, bool known)
    {
        var selected = Select(SelectionCriterion.ReviewKnown, 20, Practiced(1, rate, Date(12, 1)));

        Assert.Equal(known, selected.Count == 1);
    }

    [Theory]
    [InlineData(70, true)]
    [InlineData(71, false)]
    public void Select_ReviewKnown_Rate70_IsKnownByGivenSuccessRateForSuccess(int successRateForSuccess, bool known)
    {
        SelectionCandidate[] pool = [Practiced(1, 0.7, Date(12, 1))];

        var selected = ExerciseSelector.Select(pool, SelectionCriterion.ReviewKnown, 20, successRateForSuccess, new Random(0));

        Assert.Equal(known, selected.Count == 1);
    }

    [Fact]
    public void Select_ReviewKnownWithSuccessRateForSuccess0_TakesEveryExerciseNeverPracticedFirstThenByLastPracticeDate()
    {
        SelectionCandidate[] pool =
        [
            Practiced(1, 0.5, Date(6, 1)),
            Candidate(2, Words[1].Translation, 0d, 3, Date(3, 1)),
            New(3),
            Practiced(4, 0.9, Date(1, 1)),
        ];

        var selected = ExerciseSelector.Select(pool, SelectionCriterion.ReviewKnown, 20, 0, new Random(0));

        Assert.Equal([3L, 4L, 2L, 1L], Ids(selected));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    public void Select_TiedKeys_OrdersTiesAtRandomAfterUntiedOnes(int criterion)
    {
        SelectionCandidate[] pool =
        [
            Practiced(1, 0.9, Date(12, 1), attempts: 5),
            Practiced(2, 0.9, Date(12, 1), attempts: 5),
            Practiced(3, 0.85, Date(1, 1), attempts: 1),
        ];

        var orders = Enumerable.Range(0, Seeds)
            .Select(seed => string.Join(",", Ids(ExerciseSelector.Select(pool, (SelectionCriterion)criterion, 20, SuccessRateForSuccess, new Random(seed)))))
            .Distinct()
            .Order(StringComparer.Ordinal);

        Assert.Equal(["3,1,2", "3,2,1"], orders);
    }

    [Theory]
    [InlineData("chat", "chat")]
    [InlineData("chat", "CHAT")]
    [InlineData("chat", "  Chat ")]
    [InlineData("pomme de terre", "pomme  de\tterre")]
    [InlineData("été", "e\u0301te\u0301")]
    [InlineData("été", "ÉTÉ")]
    public void Select_TranslationEqualToTakenOne_IsSkipped(string taken, string equal)
    {
        var selected = Select(
            SelectionCriterion.Weakest,
            2,
            Candidate(1, taken, 0.2, 4, Date(12, 1)),
            Candidate(2, equal, 0.4, 4, Date(12, 1)),
            Practiced(3, 0.6, Date(12, 1)));

        Assert.Equal([1L, 3L], Ids(selected));
    }

    [Fact]
    public void Select_DifferentTranslation_IsTaken()
    {
        var selected = Select(
            SelectionCriterion.Weakest,
            2,
            Candidate(1, "chat", 0.2, 4, Date(12, 1)),
            Candidate(2, "un chat", 0.4, 4, Date(12, 1)),
            Practiced(3, 0.6, Date(12, 1)));

        Assert.Equal([1L, 2L], Ids(selected));
    }

    [Fact]
    public void Select_PoolSmallerThanWordCount_TakesAll()
    {
        var selected = Select(
            SelectionCriterion.Weakest,
            20,
            Practiced(1, 0.2, Date(12, 1)),
            Practiced(2, 0.4, Date(12, 1)),
            Practiced(3, 0.6, Date(12, 1)));

        Assert.Equal([1L, 2L, 3L], Ids(selected));
    }

    [Fact]
    public void Select_PoolSmallerThanWordCountWithDuplicate_TakesAllButDuplicate()
    {
        var selected = Select(
            SelectionCriterion.Weakest,
            20,
            Candidate(1, "chat", 0.2, 4, Date(12, 1)),
            Candidate(2, "Chat", 0.4, 4, Date(12, 1)),
            Practiced(3, 0.6, Date(12, 1)));

        Assert.Equal([1L, 3L], Ids(selected));
    }

    [Fact]
    public void Select_TiedExercisesWithEqualTranslations_TakesOneOfThemAtRandom()
    {
        SelectionCandidate[] pool =
        [
            Candidate(1, "chat", 0.5, 4, Date(12, 1)),
            Candidate(2, "chat", 0.5, 4, Date(12, 1)),
        ];

        var takens = Enumerable.Range(0, Seeds)
            .Select(seed => string.Join(",", Ids(ExerciseSelector.Select(pool, SelectionCriterion.Weakest, 20, SuccessRateForSuccess, new Random(seed)))))
            .Distinct()
            .Order(StringComparer.Ordinal);

        Assert.Equal(["1", "2"], takens);
    }

    [Fact]
    public void Select_RecommendedWithWordCount20AndTwoNew_Takes10Weakest6NotPracticedForLong2New2Known()
    {
        var selected = Ids(Select(SelectionCriterion.Recommended, 20, RecommendedPool()));

        Assert.Equal(20, selected.Length);
        Assert.Equal([1L, 2L, 3L, 4L, 5L, 6L, 7L, 8L], selected[..8]);
        Assert.Equal([11L, 12L, 13L, 14L, 15L, 16L], selected[8..14]);
        Assert.Equal([17L, 18L], selected[14..16].Order());
        Assert.Equal(2, selected[16..18].Distinct().Count());
        Assert.All(selected[16..18], id => Assert.InRange(id, 19L, 21L));
        Assert.Equal([9L, 10L], selected[18..]);
    }

    [Fact]
    public void Select_RecommendedKnownGroup_TakesKnownAtRandom()
    {
        var pool = RecommendedPool();

        var knownPairs = Enumerable.Range(0, Seeds)
            .Select(seed => string.Join(",", Ids(ExerciseSelector.Select(pool, SelectionCriterion.Recommended, 20, SuccessRateForSuccess, new Random(seed)))[16..18].Order()))
            .Distinct()
            .Order(StringComparer.Ordinal);

        Assert.Equal(["19,20", "19,21", "20,21"], knownPairs);
    }

    [Fact]
    public void Select_RecommendedWithSuccessRateForSuccess0_KnownGroupTakesNewExercises()
    {
        SelectionCandidate[] pool =
        [
            Practiced(1, 0.1, Date(12, 20)),
            Practiced(2, 0.2, Date(12, 20)),
            Practiced(3, 0.3, Date(12, 20)),
            Practiced(4, 0.4, Date(12, 20)),
            Practiced(5, 0.5, Date(1, 1)),
            Practiced(6, 0.6, Date(1, 2)),
            Practiced(7, 0.7, Date(1, 3)),
            Practiced(8, 0.8, Date(12, 21)),
            New(9),
            New(10),
            New(11),
        ];

        var lasts = Enumerable.Range(0, Seeds)
            .Select(seed => ExerciseSelector.Select(pool, SelectionCriterion.Recommended, 10, 0, new Random(seed))[9].Id)
            .Distinct()
            .Order();

        Assert.Equal([8L, 9L, 10L, 11L], lasts);
    }

    [Fact]
    public void Select_RecommendedExerciseTakenByEarlierGroup_IsSkipped()
    {
        var selected = Select(
            SelectionCriterion.Recommended,
            3,
            Practiced(1, 0.1, Date(1, 1)),
            Practiced(2, 0.2, Date(1, 2)),
            Practiced(3, 0.3, Date(12, 1)),
            New(4));

        Assert.Equal([1L, 2L, 4L], Ids(selected));
    }

    [Fact]
    public void Select_RecommendedTranslationEqualToTakenOne_IsSkipped()
    {
        var selected = Select(
            SelectionCriterion.Recommended,
            3,
            Candidate(1, "chat", 0.1, 4, Date(1, 1)),
            Practiced(2, 0.2, Date(1, 2)),
            Candidate(3, " Chat", 0d, 0, null),
            New(4));

        Assert.Equal([1L, 2L, 4L], Ids(selected));
    }

    [Fact]
    public void Select_RecommendedKnownQuota_TakesOnlyKnownExercises()
    {
        var selected = Ids(Select(
            SelectionCriterion.Recommended,
            10,
            Practiced(1, 0.1, Date(12, 20)),
            Practiced(2, 0.2, Date(12, 20)),
            Practiced(3, 0.3, Date(12, 20)),
            Practiced(4, 0.4, Date(12, 20)),
            Practiced(5, 0.5, Date(1, 1)),
            Practiced(6, 0.55, Date(1, 2)),
            Practiced(7, 0.6, Date(1, 3)),
            New(8),
            New(9),
            Practiced(10, 0.79, Date(12, 22)),
            Practiced(11, 0.8, Date(12, 21))));

        Assert.Equal([1L, 2L, 3L, 4L, 5L, 6L, 7L], selected[..7]);
        Assert.Equal([8L, 9L], selected[7..9].Order());
        Assert.Equal([11L], selected[9..]);
    }

    [Fact]
    public void Select_RecommendedPracticedRunOut_FillsRemainingPlacesFromNew()
    {
        var selected = Ids(Select(
            SelectionCriterion.Recommended,
            10,
            Practiced(1, 0.2, Date(1, 1)),
            Practiced(2, 0.4, Date(1, 2)),
            New(3),
            New(4),
            New(5),
            New(6),
            New(7),
            New(8)));

        Assert.Equal([1L, 2L], selected[..2]);
        Assert.Equal([3L, 4L, 5L, 6L, 7L, 8L], selected[2..].Order());
    }

    [Fact]
    public void Select_RecommendedPoolSmallerThanWordCount_TakesAll()
    {
        var selected = Select(
            SelectionCriterion.Recommended,
            20,
            Practiced(1, 0.3, Date(12, 1)),
            Practiced(2, 0.9, Date(12, 2)),
            New(3));

        Assert.Equal([1L, 2L, 3L], Ids(selected));
    }

    private static SelectionCandidate[] RecommendedPool() =>
    [
        Practiced(1, 0.10, Date(12, 22)),
        Practiced(2, 0.11, Date(12, 22)),
        Practiced(3, 0.12, Date(12, 22)),
        Practiced(4, 0.13, Date(12, 22)),
        Practiced(5, 0.14, Date(12, 22)),
        Practiced(6, 0.15, Date(12, 22)),
        Practiced(7, 0.16, Date(12, 22)),
        Practiced(8, 0.17, Date(12, 22)),
        Practiced(9, 0.18, Date(12, 22)),
        Practiced(10, 0.19, Date(12, 22)),
        Practiced(11, 0.50, Date(1, 1)),
        Practiced(12, 0.51, Date(1, 2)),
        Practiced(13, 0.52, Date(1, 3)),
        Practiced(14, 0.53, Date(1, 4)),
        Practiced(15, 0.54, Date(1, 5)),
        Practiced(16, 0.55, Date(1, 6)),
        New(17),
        New(18),
        Practiced(19, 0.9, Date(12, 15)),
        Practiced(20, 0.9, Date(12, 16)),
        Practiced(21, 0.9, Date(12, 17)),
    ];

    private static IReadOnlyList<PracticeItem> Select(SelectionCriterion criterion, int wordCount, params SelectionCandidate[] pool) =>
        ExerciseSelector.Select(pool, criterion, wordCount, SuccessRateForSuccess, new Random(0));

    private static SelectionCandidate Practiced(long id, double rate, DateOnly lastPracticed, int attempts = 4) =>
        Candidate(id, Words[id - 1].Translation, rate, attempts, lastPracticed);

    private static SelectionCandidate New(long id) => Candidate(id, Words[id - 1].Translation, 0d, 0, null);

    private static SelectionCandidate Candidate(long id, string translation, double rate, int attempts, DateOnly? lastPracticed) =>
        new(new PracticeItem(id, new Exercise(Words[id - 1].Original, translation), SpokenSide.Translation), rate, attempts, lastPracticed);

    private static DateOnly Date(int month, int day) => new(2026, month, day);

    private static long[] Ids(IReadOnlyList<PracticeItem> items) => items.Select(item => item.Id).ToArray();
}
