using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace VocabDrill;

internal static class StatisticsModule
{
    private const string StatisticsFileName = "statistics.json";
    private const string TemporaryFileName = ".statistics.json.vocabdrill-tmp";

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

    internal static SaveResult RecordPractice(string appFolder, string fileId, long seconds, bool completed)
    {
        var path = Path.Combine(appFolder, StatisticsFileName);
        List<StatisticsRecord>? records = [];
        if (ContentFile.TryReadBytes(path, File.ReadAllBytes, out var bytes, out var failure))
        {
            if (!TryParse(bytes, out records))
            {
                return new SaveResult.Failed(FailureReason.GeneralError);
            }
        }
        else if (failure is not FileNotFoundException)
        {
            return new SaveResult.Failed(ToFailureReason(failure));
        }

        AddPractice(records, fileId, seconds, completed ? 1 : 0);
        return Write(appFolder, path, records);
    }

    internal static long TotalPracticeSeconds(IEnumerable<StatisticsRecord> records) =>
        records.Sum(record => record.TotalPracticeSeconds);

    private static void AddPractice(List<StatisticsRecord> records, string fileId, long seconds, int completions)
    {
        var index = records.FindIndex(record => record.FileId == fileId);
        if (index < 0)
        {
            records.Add(new StatisticsRecord(fileId, completions, seconds));
            return;
        }

        var existing = records[index];
        records[index] = existing with
        {
            FileCompletions = existing.FileCompletions + completions,
            TotalPracticeSeconds = existing.TotalPracticeSeconds + seconds,
        };
    }

    private static SaveResult Write(string appFolder, string path, List<StatisticsRecord> records)
    {
        var temporaryPath = Path.Combine(appFolder, TemporaryFileName);
        var created = false;
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write))
            {
                created = true;
                WriteRecords(stream, records);
            }

            File.Move(temporaryPath, path, overwrite: true);
            return new SaveResult.Saved();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (created)
            {
                TryDelete(temporaryPath);
            }

            return new SaveResult.Failed(ToFailureReason(exception));
        }
    }

    private static void WriteRecords(Stream stream, List<StatisticsRecord> records)
    {
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        writer.WriteStartArray();
        foreach (var record in records)
        {
            writer.WriteStartObject();
            writer.WriteString("FileId", record.FileId);
            writer.WriteNumber("FileCompletions", record.FileCompletions);
            writer.WriteNumber("TotalPracticeSeconds", record.TotalPracticeSeconds);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static FailureReason ToFailureReason(Exception exception) =>
        exception is UnauthorizedAccessException ? FailureReason.PermissionDenied : FailureReason.GeneralError;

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
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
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
