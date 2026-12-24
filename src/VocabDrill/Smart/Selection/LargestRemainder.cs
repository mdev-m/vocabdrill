namespace VocabDrill;

internal static class LargestRemainder
{
    private const int Whole = 100;

    internal static IReadOnlyList<int> Split(int total, IReadOnlyList<int> percents) => Split(total, percents, Whole);

    internal static IReadOnlyList<int> SplitEvenly(int total, int parts) => Split(total, [.. Enumerable.Repeat(1, parts)], parts);

    private static int[] Split(int total, IReadOnlyList<int> weights, int whole)
    {
        var counts = weights.Select(weight => total * weight / whole).ToArray();
        var left = total - counts.Sum();
        var byRemainder = Enumerable.Range(0, weights.Count)
            .OrderByDescending(index => total * weights[index] % whole)
            .Take(left);
        foreach (var index in byRemainder)
        {
            counts[index]++;
        }

        return counts;
    }
}
