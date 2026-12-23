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

    internal static bool IsStatisticsCommand(string text) =>
        StatisticsCommands.Any(command => TextComparison.Matches(command, text));

    internal static List<T> Named<T>(IEnumerable<T> items, Func<T, string> name, string text) =>
        [.. items.Where(item => TextComparison.Matches(name(item), text))];
}
