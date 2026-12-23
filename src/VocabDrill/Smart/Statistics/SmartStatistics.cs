using System.Globalization;

namespace VocabDrill;

internal static class SmartStatistics
{
    private const string SessionDays = """
        SELECT substr(SavedAt, 1, 10), SUM(PracticeSeconds) FROM Session GROUP BY substr(SavedAt, 1, 10)
        """;

    internal static PracticeLog Log(SmartDatabase database, IReadOnlyList<StatisticsRecord> records)
    {
        var files = StatisticsModule.Log(records);
        var sessions = SessionPractice(database);
        return new(
            [.. files.Days, .. sessions],
            checked(files.TotalSeconds + sessions.Sum(day => day.Seconds)));
    }

    internal static PracticeTotals Totals(SmartDatabase database, IReadOnlyList<StatisticsRecord> records, DateOnly today) =>
        Log(database, records).Totals(today);

    internal static IReadOnlyList<DayPractice> PracticeDays(SmartDatabase database, IReadOnlyList<StatisticsRecord> records) =>
        Log(database, records).PracticeDays();

    private static List<DayPractice> SessionPractice(SmartDatabase database) =>
        SqliteCommands.Query(
            database.Connection,
            SessionDays,
            null,
            reader => new DayPractice(
                DateOnly.ParseExact(reader.GetString(0), IsoDate.Format, CultureInfo.InvariantCulture),
                reader.GetInt64(1)));
}
