using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace VocabDrill;

internal static class StatisticsModule
{
    private const string StatisticsFileName = "statistics.json";

    internal static string FormatPracticeTime(long seconds) =>
        $"{Quantity(seconds / 60, "minute")}, {Quantity(seconds % 60, "second")}";

    internal static string FormatTotalTime(long seconds)
    {
        var hours = seconds / 3600;
        var minutes = Quantity(seconds % 3600 / 60, "minute");
        return hours == 0 ? minutes : $"{Quantity(hours, "hour")}, {minutes}";
    }

    internal static StatisticsLoad Load(string appFolder, TimeProvider timeProvider)
    {
        var path = Path.Combine(appFolder, StatisticsFileName);
        if (!ContentFile.TryReadBytes(path, File.ReadAllBytes, out var bytes, out _))
        {
            return new StatisticsLoad.Loaded([]);
        }

        if (TryParse(bytes, out var records))
        {
            return new StatisticsLoad.Loaded(records);
        }

        var backupName = string.Create(
            CultureInfo.InvariantCulture,
            $"statistics.corrupted-{timeProvider.GetLocalNow():yyyy-MM-dd-HHmmss}.json");
        try
        {
            File.Move(path, Path.Combine(appFolder, backupName), overwrite: false);
            return new StatisticsLoad.Reset(backupName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new StatisticsLoad.Loaded([]);
        }
    }

    internal static SaveResult RecordPractice(string appFolder, string fileId, long seconds, bool completed) =>
        throw new NotImplementedException();

    internal static long TotalPracticeSeconds(IEnumerable<StatisticsRecord> records) =>
        records.Sum(record => record.TotalPracticeSeconds);

    private static bool TryParse(byte[] bytes, [NotNullWhen(true)] out List<StatisticsRecord>? records)
    {
        records = null;
        try
        {
            using var document = JsonDocument.Parse(bytes);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            var parsed = new List<StatisticsRecord>();
            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (!TryParseRecord(element, out var record))
                {
                    return false;
                }

                parsed.Add(record);
            }

            if (parsed.DistinctBy(record => record.FileId).Count() != parsed.Count)
            {
                return false;
            }

            records = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryParseRecord(JsonElement element, [NotNullWhen(true)] out StatisticsRecord? record)
    {
        record = null;
        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty("FileId", out var fileId)
            && fileId.ValueKind == JsonValueKind.String
            && FileIdentity.IsId(fileId.GetString()!)
            && element.TryGetProperty("FileCompletions", out var completions)
            && completions.ValueKind == JsonValueKind.Number
            && completions.TryGetInt32(out var fileCompletions)
            && fileCompletions >= 0
            && element.TryGetProperty("TotalPracticeSeconds", out var seconds)
            && seconds.ValueKind == JsonValueKind.Number
            && seconds.TryGetInt64(out var totalPracticeSeconds)
            && totalPracticeSeconds >= 0)
        {
            record = new StatisticsRecord(fileId.GetString()!, fileCompletions, totalPracticeSeconds);
        }

        return record is not null;
    }

    private static string Quantity(long count, string unit) =>
        string.Create(CultureInfo.InvariantCulture, $"{count} {unit}{(count == 1 ? "" : "s")}");
}
