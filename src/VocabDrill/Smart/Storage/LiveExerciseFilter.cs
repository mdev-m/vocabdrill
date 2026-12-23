namespace VocabDrill;

internal static class LiveExerciseFilter
{
    internal const string JoinOwner = "JOIN Vocabulary Owner ON Owner.Id = Exercise.VocabularyId";

    internal const string Condition = "Exercise.IsRemoved = 0 AND Owner.IsMissing = 0";
}
