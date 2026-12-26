namespace VocabDrill;

internal static class PracticeTypes
{
    internal static IReadOnlyList<ExerciseType> Visible(IReadOnlyList<SelectionCandidate> pool) =>
        [.. pool.Select(candidate => candidate.Item.Exercise.Type).Distinct().Order()];
}
