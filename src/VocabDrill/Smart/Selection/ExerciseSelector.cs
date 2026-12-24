namespace VocabDrill;

internal static class ExerciseSelector
{
    private static readonly int[] RecommendedPercents = [40, 30, 20, 10];

    internal static IReadOnlyList<PracticeItem> Select(
        IReadOnlyList<SelectionCandidate> pool,
        SelectionCriterion criterion,
        int wordCount,
        int successRateForSuccess,
        Random random)
    {
        var shuffled = pool.ToArray();
        random.Shuffle(shuffled);
        var selection = new Selection(wordCount);
        if (criterion == SelectionCriterion.Recommended)
        {
            FillRecommended(selection, shuffled, successRateForSuccess);
        }
        else
        {
            selection.Fill(Ordered(shuffled, criterion, successRateForSuccess), wordCount);
        }

        return selection.Items;
    }

    internal static IReadOnlyList<PracticeItem> SelectFromVocabularies(
        IReadOnlyList<SelectionCandidate> pool,
        IReadOnlyList<long> vocabularyIds,
        int wordCount,
        Random random) =>
        throw new NotImplementedException();

    private static void FillRecommended(Selection selection, SelectionCandidate[] shuffled, int successRateForSuccess)
    {
        IReadOnlyList<SelectionCandidate>[] groups =
        [
            Ordered(shuffled, SelectionCriterion.Weakest, successRateForSuccess),
            Ordered(shuffled, SelectionCriterion.NotPracticedForLong, successRateForSuccess),
            Ordered(shuffled, SelectionCriterion.NewOnly, successRateForSuccess),
            Known(shuffled, successRateForSuccess),
        ];
        var quotas = LargestRemainder.Split(selection.WordCount, RecommendedPercents);
        for (var index = 0; index < groups.Length; index++)
        {
            selection.Fill(groups[index], quotas[index]);
        }

        foreach (var group in groups)
        {
            selection.Fill(group, selection.WordCount);
        }
    }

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

    private sealed class Selection(int wordCount)
    {
        private readonly List<PracticeItem> _items = [];
        private readonly HashSet<string> _translationKeys = new(TextComparison.KeyComparer);

        internal int WordCount => wordCount;

        internal IReadOnlyList<PracticeItem> Items => _items;

        internal void Fill(IReadOnlyList<SelectionCandidate> group, int limit)
        {
            var taken = 0;
            foreach (var candidate in group)
            {
                if (taken == limit || _items.Count == wordCount)
                {
                    return;
                }

                if (TryTake(candidate.Item))
                {
                    taken++;
                }
            }
        }

        private bool TryTake(PracticeItem item)
        {
            if (!_translationKeys.Add(TextComparison.ComparisonKey(item.Exercise.Translation)))
            {
                return false;
            }

            _items.Add(item);
            return true;
        }
    }
}
