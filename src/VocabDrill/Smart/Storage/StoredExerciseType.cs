namespace VocabDrill;

internal static class StoredExerciseType
{
    private const string Mixed = "Combined";

    internal static string Name(ExerciseType type) => type.ToString();

    internal static string SessionName(IEnumerable<ExerciseType> types) =>
        types.Distinct().ToList() is [var type] ? Name(type) : Mixed;

    internal static ExerciseType Parse(string name) =>
        Enum.GetValues<ExerciseType>().FirstOrDefault(type => Name(type) == name, ExerciseType.Translation);
}
