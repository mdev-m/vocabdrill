namespace VocabDrill;

internal static class SelectionCriteria
{
    private static readonly IReadOnlyList<SelectionCriterion> All = Enum.GetValues<SelectionCriterion>();

    private static readonly IReadOnlyList<SelectionCriterion> WithoutSuccessRate =
    [
        SelectionCriterion.NewOnly,
        SelectionCriterion.LeastPracticed,
        SelectionCriterion.NotPracticedForLong,
        SelectionCriterion.ChosenVocabularies,
    ];

    internal static IReadOnlyList<SelectionCriterion> For(ExerciseType? type) =>
        type == ExerciseType.Pronunciation ? WithoutSuccessRate : All;
}
