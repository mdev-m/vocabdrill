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
        var shuffled = Shuffled(pool, random);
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
        Random random)
    {
        var shuffled = Shuffled(pool, random);
        IReadOnlyList<SelectionCandidate>[] groups =
            [.. vocabularyIds.Select(id => (IReadOnlyList<SelectionCandidate>)[.. shuffled.Where(candidate => candidate.VocabularyId == id)])];
        var selection = new Selection(wordCount);
        selection.FillByQuotas(groups, LargestRemainder.SplitEvenly(wordCount, groups.Length));
        return [.. vocabularyIds.SelectMany(id => selection.Taken.Where(candidate => candidate.VocabularyId == id)).Select(candidate => candidate.Item)];
    }

    internal static IReadOnlyList<PracticeItem> SelectFromCategories(
        IReadOnlyList<SelectionCandidate> pool,
        IReadOnlyList<long> categoryIds,
        SelectionCriterion criterion,
        int wordCount,
        int successRateForSuccess,
        Random random) => throw new NotImplementedException();

    private static SelectionCandidate[] Shuffled(IReadOnlyList<SelectionCandidate> pool, Random random)
    {
        var shuffled = pool.ToArray();
        random.Shuffle(shuffled);
        return shuffled;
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
        selection.FillByQuotas(groups, LargestRemainder.Split(selection.WordCount, RecommendedPercents));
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
        private readonly List<SelectionCandidate> _taken = [];
        private readonly HashSet<string> _translationKeys = new(TextComparison.KeyComparer);

        internal int WordCount => wordCount;

        internal IReadOnlyList<SelectionCandidate> Taken => _taken;

        internal IReadOnlyList<PracticeItem> Items => [.. _taken.Select(candidate => candidate.Item)];

        internal void FillByQuotas(IReadOnlyList<SelectionCandidate>[] groups, IReadOnlyList<int> quotas)
        {
            for (var index = 0; index < groups.Length; index++)
            {
                Fill(groups[index], quotas[index]);
            }

            foreach (var group in groups)
            {
                Fill(group, wordCount);
            }
        }

        internal void Fill(IReadOnlyList<SelectionCandidate> group, int limit)
        {
            var taken = 0;
            foreach (var candidate in group)
            {
                if (taken == limit || _taken.Count == wordCount)
                {
                    return;
                }

                if (TryTake(candidate))
                {
                    taken++;
                }
            }
        }

        private bool TryTake(SelectionCandidate candidate)
        {
            if (!_translationKeys.Add(TextComparison.ComparisonKey(candidate.Item.Exercise.Translation)))
            {
                return false;
            }

            _taken.Add(candidate);
            return true;
        }
    }
}
