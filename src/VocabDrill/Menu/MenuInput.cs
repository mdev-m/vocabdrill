using System.Globalization;

namespace VocabDrill;

internal static class MenuInput
{
    private static readonly string[] StatisticsCommands = ["-s", "-statistics"];

    internal static int? ParseNumber(string text, int max) =>
        text.Length > 0
        && text[0] != '0'
        && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
        && value <= max
            ? value
            : null;

    internal static int? ParseNumberOrDefault(string input, int defaultNumber, int max)
    {
        var trimmed = input.Trim();
        return trimmed.Length == 0 ? defaultNumber : ParseNumber(trimmed, max);
    }

    internal static bool IsStatisticsCommand(string text) =>
        StatisticsCommands.Any(command => TextComparison.Matches(command, text));

    internal static T? ByNumber<T>(IReadOnlyList<T> items, Func<T, int> numberOf, string text)
        where T : class =>
        ParseNumber(text, items.Count) is { } number ? items.First(item => numberOf(item) == number) : null;

    internal static NameMatch<T> Match<T>(IEnumerable<T> items, Func<T, string> nameOf, Func<T, int> numberOf, string text)
    {
        List<T> matches = [.. items.Where(item => TextComparison.Matches(nameOf(item), text))];
        return matches.Count switch
        {
            0 => new NameMatch<T>.None(),
            1 => new NameMatch<T>.One(matches[0]),
            _ => new NameMatch<T>.Several([.. matches.Select(numberOf).Order()]),
        };
    }
}
