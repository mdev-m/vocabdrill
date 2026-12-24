namespace VocabDrill;

internal static class CombinedNames
{
    internal static string Name(IReadOnlyList<CombinedSource> sources, IReadOnlyList<string> existingNames) =>
        throw new NotImplementedException();
}

internal sealed record CombinedSource(string Name, int ExerciseCount);
