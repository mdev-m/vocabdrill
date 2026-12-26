namespace VocabDrill;

internal static class SelectionCriteria
{
    private static readonly IReadOnlyList<SelectionCriterion> All = Enum.GetValues<SelectionCriterion>();

    private static readonly IReadOnlyList<SelectionCriterion> WithoutSuccessRate =
    [
        SelectionCriterion.LeastPracticed,
        SelectionCriterion.NotPracticedForLong,
        SelectionCriterion.NewOnly,
        SelectionCriterion.ChosenVocabularies,
    ];

    internal static IReadOnlyList<SelectionCriterion> For(ExerciseType? type) =>
        type == ExerciseType.Pronunciation ? WithoutSuccessRate : All;
}
