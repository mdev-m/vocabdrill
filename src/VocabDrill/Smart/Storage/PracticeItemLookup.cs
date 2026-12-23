namespace VocabDrill;

internal static class PracticeItemLookup
{
    internal static Dictionary<Exercise, T> ByExercise<T>(IEnumerable<PracticeItem> items, Func<PracticeItem, T> value) =>
        items.ToDictionary<PracticeItem, Exercise, T>(item => item.Exercise, value, ReferenceEqualityComparer.Instance);
}
