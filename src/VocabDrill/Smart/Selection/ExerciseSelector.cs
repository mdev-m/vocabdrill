namespace VocabDrill;

internal static class ExerciseSelector
{
    internal static IReadOnlyList<PracticeItem> Select(
        IReadOnlyList<SelectionCandidate> pool,
        SelectionCriterion criterion,
        int wordCount,
        int successRateForSuccess,
        Random random) =>
        throw new NotImplementedException();
}
