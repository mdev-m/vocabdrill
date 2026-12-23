namespace VocabDrill;

internal static class ExerciseMatcher
{
    internal static long?[] Match(IReadOnlyList<StoredExercise> stored, IReadOnlyList<Exercise> lines)
    {
        var matches = new long?[lines.Count];
        var matched = new HashSet<long>();
        MatchStep(stored, lines, matches, matched, (exercise, line) =>
            TextComparison.Matches(exercise.Original, line.Original) && TextComparison.Matches(exercise.Translation, line.Translation));
        MatchStep(stored, lines, matches, matched, (exercise, line) => TextComparison.Matches(exercise.Original, line.Original));
        MatchStep(stored, lines, matches, matched, (exercise, line) => TextComparison.Matches(exercise.Translation, line.Translation));
        return matches;
    }

    private static void MatchStep(
        IReadOnlyList<StoredExercise> stored,
        IReadOnlyList<Exercise> lines,
        long?[] matches,
        HashSet<long> matched,
        Func<StoredExercise, Exercise, bool> isMatch)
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
}
