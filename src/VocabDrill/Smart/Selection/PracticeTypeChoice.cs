namespace VocabDrill;

internal delegate IReadOnlyList<PracticeItem> CandidateSelector(IReadOnlyList<SelectionCandidate> pool, int words);

internal sealed record PracticeTypeChoice(IReadOnlyList<ExerciseType> Types, IReadOnlyList<int> Percents)
{
    private const int WholePercent = 100;

    internal ExerciseType? SingleType => Types is [var type] ? type : null;

    internal static PracticeTypeChoice Single(ExerciseType type) => new([type], [WholePercent]);

    internal IReadOnlyList<PracticeItem> Select(IReadOnlyList<SelectionCandidate> pool, int words, CandidateSelector select)
    {
        var wordsByType = TypeShares.Words(words, Percents);
        return
        [
            .. Types.SelectMany((type, index) =>
                select([.. pool.Where(candidate => candidate.Item.Exercise.Type == type)], wordsByType[index])),
        ];
    }
}
