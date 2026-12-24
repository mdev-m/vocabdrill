using System.Globalization;

namespace VocabDrill;

internal static class CombinedNames
{
    internal const string Combined = "Combined";
    private const int OneSourceMinimumPercent = 75;
    private const int TwoSourcesMinimumPercent = 25;
    private const int Hundred = 100;

    internal static string Name(IReadOnlyList<CombinedSource> sources, IReadOnlyList<string> existingNames)
    {
        var stem = Stem(sources);
        return $"{stem} {NextNumber(stem, existingNames)}";
    }

    private static string Stem(IReadOnlyList<CombinedSource> sources)
    {
        var ordered = sources
            .OrderByDescending(source => source.ExerciseCount)
            .ThenBy(source => source.Name, NameOrder.Instance)
            .ToList();
        var total = sources.Sum(source => source.ExerciseCount);
        var largestPercent = ordered[0].ExerciseCount * Hundred;
        if (largestPercent >= OneSourceMinimumPercent * total)
        {
            return $"{ordered[0].Name} {Combined}";
        }

        if (largestPercent < TwoSourcesMinimumPercent * total)
        {
            return Combined;
        }

        return $"{ordered[0].Name} and {ordered[1].Name} {Combined}";
    }

    private static int NextNumber(string stem, IReadOnlyList<string> existingNames)
    {
        var stemKey = TextComparison.ComparisonKey(stem);
        var largest = 0;
        foreach (var existing in existingNames)
        {
            var key = TextComparison.ComparisonKey(existing);
            var space = key.LastIndexOf(' ');
            if (space > 0
                && TextComparison.KeysMatch(stemKey, key[..space])
                && int.TryParse(key[(space + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                largest = Math.Max(largest, number);
            }
        }

        return largest + 1;
    }
}

internal sealed record CombinedSource(string Name, int ExerciseCount);
