using System.Globalization;

namespace VocabDrill;

internal static class StatisticsModule
{
    internal static string FormatPracticeTime(long seconds) =>
        $"{Quantity(seconds / 60, "minute")}, {Quantity(seconds % 60, "second")}";

    internal static string FormatTotalTime(long seconds)
    {
        var hours = seconds / 3600;
        var minutes = Quantity(seconds % 3600 / 60, "minute");
        return hours == 0 ? minutes : $"{Quantity(hours, "hour")}, {minutes}";
    }

    internal static StatisticsLoad Load(string appFolder, TimeProvider timeProvider) =>
        throw new NotImplementedException();

    internal static long TotalPracticeSeconds(IEnumerable<StatisticsRecord> records) =>
        records.Sum(record => record.TotalPracticeSeconds);

    private static string Quantity(long count, string unit) =>
        string.Create(CultureInfo.InvariantCulture, $"{count} {unit}{(count == 1 ? "" : "s")}");
}
