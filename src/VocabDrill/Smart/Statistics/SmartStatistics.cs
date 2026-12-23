using System.Globalization;

namespace VocabDrill;

internal static class SmartStatistics
{
    private const string SessionDays = """
        SELECT substr(SavedAt, 1, 10), SUM(PracticeSeconds) FROM Session GROUP BY substr(SavedAt, 1, 10)
        """;

    internal static PracticeTotals Totals(SmartDatabase database, IReadOnlyList<StatisticsRecord> records, DateOnly today)
    {
        var sessions = SqliteCommands.Query(
            database.Connection,
            SessionDays,
            null,
            reader => new DayPractice(
                DateOnly.ParseExact(reader.GetString(0), IsoDate.Format, CultureInfo.InvariantCulture),
                reader.GetInt64(1)));
        return StatisticsModule.Totals(
            StatisticsModule.Days(records).Concat(sessions),
            checked(StatisticsModule.TotalSeconds(records) + sessions.Sum(day => day.Seconds)),
            today);
    }

    internal static IReadOnlyList<DayPractice> PracticeDays(SmartDatabase database, IReadOnlyList<StatisticsRecord> records) =>
        throw new NotImplementedException();
}
