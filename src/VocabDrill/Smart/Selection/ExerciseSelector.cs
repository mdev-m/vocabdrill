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
            _ => [.. Known(shuffled, successRateForSuccess).OrderBy(candidate => candidate.LastPracticed)],
        };

    private static IReadOnlyList<SelectionCandidate> Known(SelectionCandidate[] shuffled, int successRateForSuccess) =>
        [.. shuffled.Where(candidate => SuccessRates.IsSuccess(candidate.SuccessRate, successRateForSuccess))];

    private static bool IsPracticed(SelectionCandidate candidate) => candidate.SuccessRate > 0d;

    private sealed class Selection(int wordCount)
    {
        private readonly List<PracticeItem> _items = [];
        private readonly List<string> _translationKeys = [];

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
            var key = TextComparison.ComparisonKey(item.Exercise.Translation);
            if (_items.Any(taken => taken.Id == item.Id) || _translationKeys.Exists(taken => TextComparison.KeysMatch(taken, key)))
            {
                return false;
            }

            _items.Add(item);
            _translationKeys.Add(key);
            return true;
        }
    }
}
