using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace VocabDrill;

internal static class StatisticsModule
{
    private const string StatisticsFileName = "statistics.json";
    private const string DateFormat = "yyyy-MM-dd";
    private const string FileIdField = "FileId";
    private const string FileCompletionsField = "FileCompletions";
    private const string TotalPracticeSecondsField = "TotalPracticeSeconds";
    private const string LastPracticeDateField = "LastPracticeDate";
    private const string DayPracticeSecondsField = "DayPracticeSeconds";
    private const string WeekPracticeSecondsField = "WeekPracticeSeconds";
    private const string DaysField = "Days";
    private static readonly string[] RecentPracticeFields = [LastPracticeDateField, DayPracticeSecondsField, WeekPracticeSecondsField];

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

    internal static PracticeTotals Totals(IReadOnlyList<StatisticsRecord> records, DateOnly today) =>
        new(
            records.Sum(record => record.Recent?.DaySecondsOn(today) ?? 0),
            records.Sum(record => record.Recent?.WeekSecondsIn(today) ?? 0),
            records.Sum(record => record.TotalPracticeSeconds));

    internal static IReadOnlyList<DayPractice> PracticeDays(IReadOnlyList<StatisticsRecord> records) =>
        [.. records
            .SelectMany(record => record.PracticeDays())
            .GroupBy(day => day.Key, day => day.Value)
            .Select(group => new DayPractice(group.Key, group.Sum()))
            .Where(day => day.Seconds > 0)
            .OrderByDescending(day => day.Date)];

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
            records.Add(new StatisticsRecord(fileId, completions, seconds, new RecentPractice(today, seconds, seconds), AddDayPractice(ReadOnlyDictionary<DateOnly, long>.Empty, seconds, today)));
            return;
        }

        var existing = records[index];
        records[index] = existing with
        {
            FileCompletions = existing.FileCompletions + completions,
            TotalPracticeSeconds = existing.TotalPracticeSeconds + seconds,
            Recent = AddRecentPractice(existing.Recent, seconds, today),
            Days = AddDayPractice(existing.PracticeDays(), seconds, today),
        };
    }

    private static RecentPractice AddRecentPractice(RecentPractice? recent, long seconds, DateOnly today) =>
        new(today, (recent?.DaySecondsOn(today) ?? 0) + seconds, (recent?.WeekSecondsIn(today) ?? 0) + seconds);

    private static Dictionary<DateOnly, long> AddDayPractice(IReadOnlyDictionary<DateOnly, long> days, long seconds, DateOnly today)
    {
        var updated = new Dictionary<DateOnly, long>(days);
        updated[today] = updated.GetValueOrDefault(today) + seconds;
        return updated;
    }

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
            writer.WriteString(FileIdField, record.FileId);
            writer.WriteNumber(FileCompletionsField, record.FileCompletions);
            writer.WriteNumber(TotalPracticeSecondsField, record.TotalPracticeSeconds);
            if (record.Recent is { } recent)
            {
                writer.WriteString(LastPracticeDateField, FormatDate(recent.Date));
                writer.WriteNumber(DayPracticeSecondsField, recent.DaySeconds);
                writer.WriteNumber(WeekPracticeSecondsField, recent.WeekSeconds);
            }

            if (record.Days is { } days)
            {
                WriteDays(writer, days);
            }

            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteDays(Utf8JsonWriter writer, IReadOnlyDictionary<DateOnly, long> days)
    {
        writer.WriteStartObject(DaysField);
        foreach (var day in days.OrderBy(day => day.Key))
        {
            writer.WriteNumber(FormatDate(day.Key), day.Value);
        }

        writer.WriteEndObject();
    }

    internal static string FormatDate(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static bool TryParseDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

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
            || !JsonFields.TryGetInt32InRange(element, FileCompletionsField, 0, int.MaxValue, out var fileCompletions)
            || !JsonFields.TryGetInt64InRange(element, TotalPracticeSecondsField, 0, long.MaxValue, out var totalPracticeSeconds)
            || !TryGetRecentPractice(element, out var recent)
            || !TryGetDays(element, out var days))
        {
            return false;
        }

        record = new StatisticsRecord(fileId, fileCompletions, totalPracticeSeconds, recent, days);
        return true;
    }

    private static bool TryGetRecentPractice(JsonElement element, out RecentPractice? recent)
    {
        recent = null;
        if (!RecentPracticeFields.Any(field => element.TryGetProperty(field, out _)))
        {
            return true;
        }

        if (!JsonFields.TryGetString(element, LastPracticeDateField, out var dateText)
            || !TryParseDate(dateText, out var date)
            || !JsonFields.TryGetInt64InRange(element, DayPracticeSecondsField, 0, long.MaxValue, out var daySeconds)
            || !JsonFields.TryGetInt64InRange(element, WeekPracticeSecondsField, 0, long.MaxValue, out var weekSeconds))
        {
            return false;
        }

        recent = new RecentPractice(date, daySeconds, weekSeconds);
        return true;
    }

    private static bool TryGetDays(JsonElement element, out IReadOnlyDictionary<DateOnly, long>? days)
    {
        days = null;
        if (!element.TryGetProperty(DaysField, out var property))
        {
            return true;
        }

        if (property.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var parsed = new Dictionary<DateOnly, long>();
        foreach (var day in property.EnumerateObject())
        {
            if (!TryParseDate(day.Name, out var date)
                || !JsonFields.TryGetInt64InRange(day.Value, 0, long.MaxValue, out var seconds)
                || !parsed.TryAdd(date, seconds))
            {
                return false;
            }
        }

        days = parsed;
        return true;
    }

    private static bool TryGetFileId(JsonElement element, [NotNullWhen(true)] out string? fileId)
    {
        if (JsonFields.TryGetString(element, FileIdField, out fileId) && FileIdentity.IsId(fileId))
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
