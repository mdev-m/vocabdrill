namespace VocabDrill;

internal static class ExerciseSelector
{
    private static readonly int[] RecommendedPercents = [40, 30, 20, 10];

    private static readonly int[] WholePercent = [100];

    internal static IReadOnlyList<PracticeItem> Select(
        IReadOnlyList<SelectionCandidate> pool,
        SelectionCriterion criterion,
        int wordCount,
        int successRateForSuccess,
        Random random) =>
        SelectEvenly([ByCriterion(Shuffled(pool, random), criterion, successRateForSuccess)], wordCount);

    internal static IReadOnlyList<PracticeItem> SelectFromVocabularies(
        IReadOnlyList<SelectionCandidate> pool,
        IReadOnlyList<long> vocabularyIds,
        int wordCount,
        Random random)
    {
        var shuffled = Shuffled(pool, random);
        return SelectEvenly(
            [.. vocabularyIds.Select(id => new Source([[.. shuffled.Where(candidate => candidate.VocabularyId == id)]], WholePercent))],
            wordCount);
    }

    internal static IReadOnlyList<PracticeItem> SelectFromCategories(
        IReadOnlyList<SelectionCandidate> pool,
        IReadOnlyList<long> categoryIds,
        SelectionCriterion criterion,
        int wordCount,
        int successRateForSuccess,
        Random random)
    {
        var shuffled = Shuffled(pool, random);
        return SelectEvenly(
            [.. categoryIds.Select(id => ByCriterion([.. shuffled.Where(candidate => candidate.CategoryId == id)], criterion, successRateForSuccess))],
            wordCount);
    }

    private static IReadOnlyList<PracticeItem> SelectEvenly(IReadOnlyList<Source> sources, int wordCount)
    {
        var selection = new Selection(wordCount);
        var quotas = LargestRemainder.SplitEvenly(wordCount, sources.Count);
        for (var group = 0; group < sources.Count; group++)
        {
            selection.FillQuota(group, sources[group], quotas[group]);
        }

        for (var group = 0; group < sources.Count; group++)
        {
            selection.FillRest(group, sources[group]);
        }

        return selection.ItemsByGroup;
    }

    private static SelectionCandidate[] Shuffled(IReadOnlyList<SelectionCandidate> pool, Random random)
    {
        var shuffled = pool.ToArray();
        random.Shuffle(shuffled);
        return shuffled;
    }

    private static Source ByCriterion(SelectionCandidate[] shuffled, SelectionCriterion criterion, int successRateForSuccess) =>
        criterion == SelectionCriterion.Recommended
            ? new Source(
                [
                    Ordered(shuffled, SelectionCriterion.Weakest, successRateForSuccess),
                    Ordered(shuffled, SelectionCriterion.NotPracticedForLong, successRateForSuccess),
                    Ordered(shuffled, SelectionCriterion.NewOnly, successRateForSuccess),
                    Known(shuffled, successRateForSuccess),
                ],
                RecommendedPercents)
            : new Source([Ordered(shuffled, criterion, successRateForSuccess)], WholePercent);

    private static IReadOnlyList<SelectionCandidate> Ordered(
        SelectionCandidate[] shuffled,
        SelectionCriterion criterion,
        int successRateForSuccess) => criterion switch
        {
            SelectionCriterion.Weakest => [.. shuffled.Where(IsPracticed).OrderBy(candidate => candidate.SuccessRate)],
            SelectionCriterion.LeastPracticed => [.. shuffled.Where(IsPracticed).OrderBy(candidate => candidate.Attempts)],
            SelectionCriterion.NotPracticedForLong => [.. shuffled.Where(IsPracticed).OrderBy(candidate => candidate.LastPracticed)],
            SelectionCriterion.NewOnly => [.. shuffled.Where(candidate => !IsPracticed(candidate))],
            SelectionCriterion.ReviewKnown => [.. Known(shuffled, successRateForSuccess).OrderBy(candidate => candidate.LastPracticed)],
            _ => throw new ArgumentOutOfRangeException(nameof(criterion), criterion, null),
        };

    private static IReadOnlyList<SelectionCandidate> Known(SelectionCandidate[] shuffled, int successRateForSuccess) =>
        [.. shuffled.Where(candidate => SuccessRates.IsSuccess(candidate.SuccessRate, successRateForSuccess))];

    private static bool IsPracticed(SelectionCandidate candidate) => candidate.SuccessRate > 0d;

    private sealed record Source(IReadOnlyList<IReadOnlyList<SelectionCandidate>> Parts, IReadOnlyList<int> Percents);

    private sealed class Selection(int wordCount)
    {
        private readonly List<(int Group, SelectionCandidate Candidate)> _taken = [];
        private readonly HashSet<string> _translationKeys = new(TextComparison.KeyComparer);

        internal IReadOnlyList<PracticeItem> ItemsByGroup =>
            [.. _taken.OrderBy(taken => taken.Group).Select(taken => taken.Candidate.Item)];

        internal void FillQuota(int group, Source source, int quota)
        {
            var partQuotas = LargestRemainder.Split(quota, source.Percents);
            var taken = 0;
            for (var index = 0; index < source.Parts.Count; index++)
            {
                taken += Fill(group, source.Parts[index], partQuotas[index]);
            }

            foreach (var part in source.Parts)
            {
                taken += Fill(group, part, quota - taken);
            }
        }

        internal void FillRest(int group, Source source)
        {
            foreach (var part in source.Parts)
            {
                Fill(group, part, wordCount);
            }
        }

        private int Fill(int group, IReadOnlyList<SelectionCandidate> part, int limit)
        {
            var taken = 0;
            foreach (var candidate in part)
            {
                if (taken == limit || _taken.Count == wordCount)
                {
                    break;
                }

                if (TryTake(group, candidate))
                {
                    taken++;
                }
            }

            return taken;
        }

        private bool TryTake(int group, SelectionCandidate candidate)
        {
            if (!_translationKeys.Add(TextComparison.ComparisonKey(candidate.Item.Exercise.Translation)))
            {
                return false;
            }

            _taken.Add((group, candidate));
            return true;
        }
    }
}
