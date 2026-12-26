namespace VocabDrill;

internal static class StoredExerciseType
{
    internal static string Name(ExerciseType type) => type.ToString();

    internal static ExerciseType Parse(string name) =>
        Enum.GetValues<ExerciseType>().FirstOrDefault(type => Name(type) == name, ExerciseType.Translation);
}
