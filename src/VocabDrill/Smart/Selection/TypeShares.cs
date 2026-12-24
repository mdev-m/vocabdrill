using System.Globalization;

namespace VocabDrill;

internal static class TypeShares
{
    private const int Whole = 100;
    private const string Separators = ",;/&";

    internal static IReadOnlyList<int>? Parse(string input, int typeCount)
    {
        var pairs = Tokenize(input, typeCount);
        return pairs is null ? null : Percents(pairs, typeCount);
    }

    internal static IReadOnlyList<int> Words(int total, IReadOnlyList<int> percents) =>
        LargestRemainder.Split(total, percents);

    private static List<(int Type, int? Percent)>? Tokenize(string input, int typeCount)
    {
        var pairs = new List<(int Type, int? Percent)>();
        var position = 0;
        while (true)
        {
            var type = ReadNumber(input, ref position);
            if (type is null || type < 1 || type > typeCount)
            {
                return null;
            }

            ListScanner.SkipSpaces(input, ref position);
            int? percent = null;
            if (position < input.Length && input[position] == '-')
            {
                position++;
                percent = ReadNumber(input, ref position);
                if (percent is null || percent < 1 || percent > Whole)
                {
                    return null;
                }
            }

            pairs.Add((type.Value, percent));
            switch (ListScanner.NextItem(input, ref position, Separators))
            {
                case ListStep.Invalid:
                    return null;
                case ListStep.End:
                    return LastPairOnlyMayBeAlone(pairs);
            }
        }
    }

    private static List<(int Type, int? Percent)>? LastPairOnlyMayBeAlone(List<(int Type, int? Percent)> pairs) =>
        pairs.Take(pairs.Count - 1).Any(pair => pair.Percent is null) ? null : pairs;

    private static int[] Percents(List<(int Type, int? Percent)> pairs, int typeCount)
    {
        var shares = new int[typeCount];
        var used = 0;
        foreach (var (type, percent) in pairs)
        {
            var share = Math.Min(percent ?? Whole, Whole - used);
            shares[type - 1] += share;
            used += share;
        }

        shares[pairs[^1].Type - 1] += Whole - used;
        return shares;
    }

    private static int? ReadNumber(string input, ref int position) =>
        int.TryParse(ListScanner.ReadDigits(input, ref position), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}
