using System.Globalization;
using System.Text.Json;

namespace VocabDrill.Tests.Support;

internal static class SavedStatistics
{
    public static string PathIn(string appFolder) => Path.Combine(appFolder, AppPaths.DataFolder, "statistics.json");

    public static IReadOnlyList<StatisticsRecord> Read(string appFolder) =>
        ReadJson(appFolder, root => root.EnumerateArray()
            .Select(element => new StatisticsRecord(
                element.GetProperty("FileId").GetString()!,
                element.GetProperty("FileCompletions").GetInt32(),
                element.GetProperty("TotalPracticeSeconds").GetInt64(),
                element.TryGetProperty("LastPracticeDate", out var date)
                    ? new RecentPractice(
                        DateOnly.ParseExact(date.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                        element.GetProperty("DayPracticeSeconds").GetInt64(),
                        element.GetProperty("WeekPracticeSeconds").GetInt64())
                    : null))
            .ToList());

    public static List<(string Date, long Seconds)>? ReadDays(string appFolder, string fileId) =>
        ReadJson(appFolder, root => root.EnumerateArray()
            .Single(element => element.GetProperty("FileId").GetString() == fileId)
            .TryGetProperty("Days", out var days)
                ? days.EnumerateObject().Select(day => (day.Name, day.Value.GetInt64())).ToList()
                : null);

    public static T ReadJson<T>(string appFolder, Func<JsonElement, T> read)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(PathIn(appFolder)));
        return read(document.RootElement);
    }
}
