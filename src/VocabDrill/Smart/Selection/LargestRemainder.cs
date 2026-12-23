namespace VocabDrill;

internal static class LargestRemainder
{
    private const int Whole = 100;

    internal static IReadOnlyList<int> Split(int total, IReadOnlyList<int> percents)
    {
        var counts = percents.Select(percent => total * percent / Whole).ToArray();
        var left = total - counts.Sum();
        var byRemainder = Enumerable.Range(0, percents.Count)
            .OrderByDescending(index => total * percents[index] % Whole)
            .Take(left);
        foreach (var index in byRemainder)
        {
            counts[index]++;
        }

        return counts;
    }
}
