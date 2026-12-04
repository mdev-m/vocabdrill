using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace VocabDrill;

internal static class StatisticsModule
{
    private const string StatisticsFileName = "statistics.json";
    private const string DateFormat = "yyyy-MM-dd";
    private const string LastPracticeDateField = "LastPracticeDate";
    private const string DayPracticeSecondsField = "DayPracticeSeconds";
    private const string WeekPracticeSecondsField = "WeekPracticeSeconds";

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
        var dataFolder = Path.Combine(appFolder, AppPaths.DataFolder);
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

    internal static void RecordPractice(string appFolder, string fileId, long seconds, bool completed, DateOnly today)
    {
        var dataFolder = Path.Combine(appFolder, AppPaths.DataFolder);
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

        AddPractice(records, fileId, seconds, completed ? 1 : 0, today);
        Write(path, records);
    }

    internal static long TotalPracticeSeconds(IEnumerable<StatisticsRecord> records) =>
        records.Sum(record => record.TotalPracticeSeconds);

    internal static PracticeTotals Totals(IEnumerable<StatisticsRecord> records, DateOnly today)
    {
        var list = records.ToList();
        var weekStart = WeekStart(today);
        return new PracticeTotals(
            list.Sum(record => record.Recent is { } recent && recent.Date == today ? recent.DaySeconds : 0),
            list.Sum(record => record.Recent is { } recent && WeekStart(recent.Date) == weekStart ? recent.WeekSeconds : 0),
            TotalPracticeSeconds(list));
    }

    private static StoredStatistics Read(string path)
    {
        if (!ContentFile.TryReadBytes(path, File.ReadAllBytes, out var bytes, out var failure))
        {
            return failure is FileNotFoundException
                ? new StoredStatistics.Missing()
                : new StoredStatistics.Unreadable();
        }

        return TryParse(ContentFile.WithoutBom(bytes), out var records)
            ? new StoredStatistics.Found(records)
            : new StoredStatistics.Invalid();
    }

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

    private static void AddPractice(List<StatisticsRecord> records, string fileId, long seconds, int completions, DateOnly today)
    {
        var index = records.FindIndex(record => record.FileId == fileId);
        if (index < 0)
        {
            records.Add(new StatisticsRecord(fileId, completions, seconds, new RecentPractice(today, seconds, seconds)));
            return;
        }

        var existing = records[index];
        records[index] = existing with
        {
            FileCompletions = existing.FileCompletions + completions,
            TotalPracticeSeconds = existing.TotalPracticeSeconds + seconds,
            Recent = AddRecentPractice(existing.Recent, seconds, today),
        };
    }

    private static RecentPractice AddRecentPractice(RecentPractice? recent, long seconds, DateOnly today)
    {
        var daySeconds = recent is not null && recent.Date == today ? recent.DaySeconds : 0;
        var weekSeconds = recent is not null && WeekStart(recent.Date) == WeekStart(today) ? recent.WeekSeconds : 0;
        return new RecentPractice(today, daySeconds + seconds, weekSeconds + seconds);
    }

    private static DateOnly WeekStart(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7));

    private static void Write(string path, List<StatisticsRecord> records)
    {
        using var content = new MemoryStream();
        WriteRecords(content, records);
        AtomicFile.TryReplace(path, content.ToArray(), KeptMetadata.None);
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
            if (record.Recent is { } recent)
            {
                writer.WriteString(LastPracticeDateField, recent.Date.ToString(DateFormat, CultureInfo.InvariantCulture));
                writer.WriteNumber(DayPracticeSecondsField, recent.DaySeconds);
                writer.WriteNumber(WeekPracticeSecondsField, recent.WeekSeconds);
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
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
            || !JsonFields.TryGetInt32InRange(element, "FileCompletions", 0, int.MaxValue, out var fileCompletions)
            || !JsonFields.TryGetInt64InRange(element, "TotalPracticeSeconds", 0, long.MaxValue, out var totalPracticeSeconds)
            || !TryGetRecentPractice(element, out var recent))
        {
            return false;
        }

        record = new StatisticsRecord(fileId, fileCompletions, totalPracticeSeconds, recent);
        return true;
    }

    private static bool TryGetRecentPractice(JsonElement element, out RecentPractice? recent)
    {
        recent = null;
        if (!element.TryGetProperty(LastPracticeDateField, out _)
            && !element.TryGetProperty(DayPracticeSecondsField, out _)
            && !element.TryGetProperty(WeekPracticeSecondsField, out _))
        {
            return true;
        }

        if (!JsonFields.TryGetString(element, LastPracticeDateField, out var dateText)
            || !DateOnly.TryParseExact(dateText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || !JsonFields.TryGetInt64InRange(element, DayPracticeSecondsField, 0, long.MaxValue, out var daySeconds)
            || !JsonFields.TryGetInt64InRange(element, WeekPracticeSecondsField, 0, long.MaxValue, out var weekSeconds))
        {
            return false;
        }

        recent = new RecentPractice(date, daySeconds, weekSeconds);
        return true;
    }

    private static bool TryGetFileId(JsonElement element, [NotNullWhen(true)] out string? fileId)
    {
        if (JsonFields.TryGetString(element, "FileId", out fileId) && FileIdentity.IsId(fileId))
        {
            return true;
        }

        fileId = null;
        return false;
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
