namespace VocabDrill;

internal static class ExerciseMatcher
{
    internal static long?[] Match(IReadOnlyList<StoredExercise> stored, IReadOnlyList<Exercise> lines)
    {
        var storedKeys = stored.Select(exercise => KeyOf(exercise.Id, exercise.Original, exercise.Translation)).ToList();
        var lineKeys = lines.Select(line => KeyOf(0, line.Original, line.Translation)).ToList();
        var matches = new long?[lines.Count];
        var matched = new HashSet<long>();
        MatchStep(storedKeys, lineKeys, matches, matched, (exercise, line) =>
            TextComparison.KeysMatch(exercise.Original, line.Original) && TextComparison.KeysMatch(exercise.Translation, line.Translation));
        MatchStep(storedKeys, lineKeys, matches, matched, (exercise, line) => TextComparison.KeysMatch(exercise.Original, line.Original));
        MatchStep(storedKeys, lineKeys, matches, matched, (exercise, line) => TextComparison.KeysMatch(exercise.Translation, line.Translation));
        return matches;
    }

    private static void MatchStep(
        List<ExerciseKey> stored,
        List<ExerciseKey> lines,
        long?[] matches,
        HashSet<long> matched,
        Func<ExerciseKey, ExerciseKey, bool> isMatch)
    {
        for (var index = 0; index < lines.Count; index++)
        {
            if (matches[index] is not null)
            {
                continue;
            }

            var candidate = stored.FirstOrDefault(exercise => !matched.Contains(exercise.Id) && isMatch(exercise, lines[index]));
            if (candidate is not null)
            {
                matches[index] = candidate.Id;
                matched.Add(candidate.Id);
            }
        }
    }

    private static ExerciseKey KeyOf(long id, string original, string translation) =>
        new(id, TextComparison.ComparisonKey(original), TextComparison.ComparisonKey(translation));

    private sealed record ExerciseKey(long Id, string Original, string Translation);
}
