using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace VocabDrill;

internal static class StatisticsModule
{
    private const string DataFolderName = ".vocabdrill";
    private const string StatisticsFileName = "statistics.json";
    private const string TemporaryFileName = ".statistics.json.vocabdrill-tmp";
    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    internal static string FormatPracticeTime(long seconds) =>
        $"{Quantity(seconds / 60, "minute")}, {Quantity(seconds % 60, "second")}";

    internal static string FormatTotalTime(long seconds)
    {
        var hours = seconds / 3600;
        var minutes = Quantity(seconds % 3600 / 60, "minute");
        return hours == 0 ? minutes : $"{Quantity(hours, "hour")}, {minutes}";
    }

    internal static IReadOnlyList<StatisticsRecord> Load(string appFolder, TimeProvider timeProvider)
    {
        var dataFolder = Path.Combine(appFolder, DataFolderName);
        var path = Path.Combine(dataFolder, StatisticsFileName);
        switch (Read(path))
        {
            case StoredStatistics.Found found:
                return found.Records;
            case StoredStatistics.Invalid:
                MoveToBackup(dataFolder, path, timeProvider);
                return [];
            default:
                return [];
        }
    }

    internal static void RecordPractice(string appFolder, string fileId, long seconds, bool completed)
    {
        var dataFolder = Path.Combine(appFolder, DataFolderName);
        var path = Path.Combine(dataFolder, StatisticsFileName);
        try
        {
            Directory.CreateDirectory(dataFolder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return;
        }

        List<StatisticsRecord> records;
        switch (Read(path))
        {
            case StoredStatistics.Found found:
                records = found.Records;
                break;
            case StoredStatistics.Missing:
                records = [];
                break;
            default:
                return;
        }

        AddPractice(records, fileId, seconds, completed ? 1 : 0);
        Write(dataFolder, path, records);
    }

    internal static long TotalPracticeSeconds(IEnumerable<StatisticsRecord> records) =>
        records.Sum(record => record.TotalPracticeSeconds);

    private static StoredStatistics Read(string path)
    {
        if (!ContentFile.TryReadBytes(path, File.ReadAllBytes, out var bytes, out var failure))
        {
            return failure is FileNotFoundException
                ? new StoredStatistics.Missing()
                : new StoredStatistics.Unreadable();
        }

        return TryParse(WithoutBom(bytes), out var records)
            ? new StoredStatistics.Found(records)
            : new StoredStatistics.Invalid();
    }

    private static ReadOnlyMemory<byte> WithoutBom(byte[] bytes) =>
        bytes.AsSpan().StartsWith(Utf8Bom) ? bytes.AsMemory(Utf8Bom.Length) : bytes;

    private static void MoveToBackup(string dataFolder, string path, TimeProvider timeProvider)
    {
        var backupName = string.Create(
            CultureInfo.InvariantCulture,
            $"statistics.corrupted-{timeProvider.GetLocalNow():yyyy-MM-dd-HHmmss}.json");
        try
        {
            File.Move(path, Path.Combine(dataFolder, backupName), overwrite: false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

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

    private static void Write(string dataFolder, string path, List<StatisticsRecord> records)
    {
        var temporaryPath = Path.Combine(dataFolder, TemporaryFileName);
        var created = false;
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write))
            {
                created = true;
                WriteRecords(stream, records);
            }

            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (created)
            {
                TryDelete(temporaryPath);
            }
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

    private static bool TryParse(ReadOnlyMemory<byte> bytes, [NotNullWhen(true)] out List<StatisticsRecord>? records)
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
        if (element.ValueKind != JsonValueKind.Object
            || !TryGetFileId(element, out var fileId)
            || !TryGetNonNegativeInt32(element, "FileCompletions", out var fileCompletions)
            || !TryGetNonNegativeInt64(element, "TotalPracticeSeconds", out var totalPracticeSeconds))
        {
            return false;
        }

        record = new StatisticsRecord(fileId, fileCompletions, totalPracticeSeconds);
        return true;
    }

    private static bool TryGetFileId(JsonElement element, [NotNullWhen(true)] out string? fileId)
    {
        fileId = null;
        if (!element.TryGetProperty("FileId", out var property) || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        string text;
        try
        {
            text = property.GetString()!;
        }
        catch (InvalidOperationException)
        {
            return false;
        }

        if (!FileIdentity.IsId(text))
        {
            return false;
        }

        fileId = text;
        return true;
    }

    private static bool TryGetNonNegativeInt32(JsonElement element, string name, out int value)
    {
        value = 0;
        return element.TryGetProperty(name, out var property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt32(out value)
            && value >= 0;
    }

    private static bool TryGetNonNegativeInt64(JsonElement element, string name, out long value)
    {
        value = 0;
        return element.TryGetProperty(name, out var property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt64(out value)
            && value >= 0;
    }

    private static string Quantity(long count, string unit) =>
        string.Create(CultureInfo.InvariantCulture, $"{count} {unit}{(count == 1 ? "" : "s")}");

    private abstract record StoredStatistics
    {
        internal sealed record Missing : StoredStatistics;

        internal sealed record Found(List<StatisticsRecord> Records) : StoredStatistics;

        internal sealed record Unreadable : StoredStatistics;

        internal sealed record Invalid : StoredStatistics;
    }
}
