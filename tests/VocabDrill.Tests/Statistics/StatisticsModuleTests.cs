using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class StatisticsModuleTests : IDisposable
{
    private const string StatisticsFileName = "statistics.json";

    private const string DataFolderName = ".vocabdrill";

    private const string BackupFileName = "statistics.corrupted-2026-11-28-143005.json";

    private const string TemporaryFileName = ".statistics.json.vocabdrill-tmp";

    private const string RecordsWithUnknownFields =
        """
        [
          { "FileId": "0b4d1e85", "Name": "animaux", "FileCompletions": 1, "TotalPracticeSeconds": 61 },
          {
            "FileId": "7f3a9c2e",
            "LastPractice": { "Day": "lundi" },
            "FileCompletions": 3,
            "TotalPracticeSeconds": 1840,
            "Tags": [ "été", "chat" ]
          }
        ]
        """;

    private static readonly DateOnly Friday = new(2026, 12, 4);

    private static readonly string[] FieldsWithoutRecentPractice = ["FileCompletions", "FileId", "TotalPracticeSeconds"];

    private static readonly string[] FieldsWithRecentPractice =
    [
        "DayPracticeSeconds",
        "Days",
        "FileCompletions",
        "FileId",
        "LastPracticeDate",
        "TotalPracticeSeconds",
        "WeekPracticeSeconds",
    ];

    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 11, 28, 13, 30, 5, TimeSpan.Zero),
        LocalZone(TimeSpan.FromHours(1)));

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Theory]
    [InlineData(5, "0 minutes, 5 seconds")]
    [InlineData(61, "1 minute, 1 second")]
    [InlineData(845, "14 minutes, 5 seconds")]
    [InlineData(5730, "95 minutes, 30 seconds")]
    [InlineData(91200, "1520 minutes, 0 seconds")]
    public void FormatPracticeTime_ExampleSeconds_ReturnsMinutesAndSeconds(long seconds, string expected)
    {
        var result = StatisticsModule.FormatPracticeTime(seconds);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, "0 minutes, 0 seconds")]
    [InlineData(1, "0 minutes, 1 second")]
    [InlineData(2, "0 minutes, 2 seconds")]
    [InlineData(59, "0 minutes, 59 seconds")]
    [InlineData(60, "1 minute, 0 seconds")]
    [InlineData(119, "1 minute, 59 seconds")]
    [InlineData(120, "2 minutes, 0 seconds")]
    [InlineData(121, "2 minutes, 1 second")]
    [InlineData(3599, "59 minutes, 59 seconds")]
    [InlineData(3600, "60 minutes, 0 seconds")]
    [InlineData(3661, "61 minutes, 1 second")]
    public void FormatPracticeTime_BoundarySeconds_ReturnsSingularOrPluralUnits(long seconds, string expected)
    {
        var result = StatisticsModule.FormatPracticeTime(seconds);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(5, "0 minutes")]
    [InlineData(61, "1 minute")]
    [InlineData(845, "14 minutes")]
    [InlineData(5730, "1 hour, 35 minutes")]
    [InlineData(91200, "25 hours, 20 minutes")]
    public void FormatTotalTime_ExampleSeconds_ReturnsHoursAndMinutes(long seconds, string expected)
    {
        var result = StatisticsModule.FormatTotalTime(seconds);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, "0 minutes")]
    [InlineData(59, "0 minutes")]
    [InlineData(60, "1 minute")]
    [InlineData(119, "1 minute")]
    [InlineData(120, "2 minutes")]
    [InlineData(3599, "59 minutes")]
    [InlineData(3600, "1 hour, 0 minutes")]
    [InlineData(3660, "1 hour, 1 minute")]
    [InlineData(3720, "1 hour, 2 minutes")]
    [InlineData(7199, "1 hour, 59 minutes")]
    [InlineData(7200, "2 hours, 0 minutes")]
    [InlineData(7260, "2 hours, 1 minute")]
    public void FormatTotalTime_BoundarySeconds_ReturnsSingularOrPluralUnits(long seconds, string expected)
    {
        var result = StatisticsModule.FormatTotalTime(seconds);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void FormatTotalTime_MoreThanIntMaxValueSeconds_ReturnsUntruncatedHours()
    {
        var result = StatisticsModule.FormatTotalTime(7_730_941_260);

        Assert.Equal("2147483 hours, 41 minutes", result);
    }

    [Fact]
    public void Totals_SeveralRecordsWithoutRecentPractice_ReturnsSumOfAllRecordsAsTotal()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 3, 1840),
            new("0b4d1e85", 0, 0),
            new("c1d2e3f4", 1, 845),
        ];

        var result = StatisticsModule.Totals(records, Friday);

        Assert.Equal(new PracticeTotals(0, 0, 2685), result);
    }

    [Fact]
    public void Totals_TotalSumAboveIntMaxValue_ReturnsExactTotal()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 1, 2_147_483_647),
            new("0b4d1e85", 1, 2_147_483_647),
        ];

        var result = StatisticsModule.Totals(records, Friday);

        Assert.Equal(new PracticeTotals(0, 0, 4_294_967_294), result);
    }

    [Fact]
    public void Totals_ExampleRecords_ReturnsTodayWeekAndTotalSeconds()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 2, 3720, new RecentPractice(new DateOnly(2026, 12, 4), 600, 1800)),
            new("0b4d1e85", 1, 300, new RecentPractice(new DateOnly(2026, 11, 30), 300, 300)),
            new("c1d2e3f4", 1, 900, new RecentPractice(new DateOnly(2026, 11, 29), 900, 900)),
            new("deadbeef", 0, 61),
        ];

        var result = StatisticsModule.Totals(records, Friday);

        Assert.Equal(new PracticeTotals(600, 2100, 4981), result);
    }

    [Theory]
    [InlineData("2026-12-04", "2026-12-04", 600, 1800, 600, 1800)]
    [InlineData("2026-12-04", "2026-11-30", 300, 300, 0, 300)]
    [InlineData("2026-12-04", "2026-11-29", 900, 900, 0, 0)]
    [InlineData("2026-12-04", "2026-12-06", 200, 700, 0, 700)]
    [InlineData("2026-12-04", "2026-12-05", 200, 700, 0, 700)]
    [InlineData("2026-12-04", "2026-12-07", 200, 700, 0, 0)]
    [InlineData("2026-12-04", "2025-12-04", 200, 700, 0, 0)]
    [InlineData("2026-12-04", "2027-12-04", 200, 700, 0, 0)]
    [InlineData("2026-12-06", "2026-11-30", 300, 300, 0, 300)]
    [InlineData("2026-12-06", "2026-12-06", 200, 700, 200, 700)]
    [InlineData("2026-12-07", "2026-12-06", 200, 700, 0, 0)]
    [InlineData("2026-11-30", "2026-11-29", 900, 900, 0, 0)]
    [InlineData("2027-01-03", "2026-12-28", 300, 300, 0, 300)]
    [InlineData("2027-01-04", "2027-01-03", 300, 300, 0, 0)]
    public void Totals_OneRecordWithRecentPractice_ReturnsTodayAndWeekSecondsOfItsPeriod(
        string today,
        string lastPracticeDate,
        long daySeconds,
        long weekSeconds,
        long expectedToday,
        long expectedWeek)
    {
        StatisticsRecord[] records = [new("7f3a9c2e", 1, 5730, new RecentPractice(Date(lastPracticeDate), daySeconds, weekSeconds))];

        var result = StatisticsModule.Totals(records, Date(today));

        Assert.Equal(new PracticeTotals(expectedToday, expectedWeek, 5730), result);
    }

    [Fact]
    public void Totals_RecordWithoutRecentPractice_ReturnsZeroTodayAndWeek()
    {
        StatisticsRecord[] records = [new("7f3a9c2e", 3, 1840)];

        var result = StatisticsModule.Totals(records, Friday);

        Assert.Equal(new PracticeTotals(0, 0, 1840), result);
    }

    [Fact]
    public void Totals_NoRecords_ReturnsZeroForAllPeriods()
    {
        var result = StatisticsModule.Totals([], Friday);

        Assert.Equal(new PracticeTotals(0, 0, 0), result);
    }

    [Fact]
    public void PracticeDays_ExampleRecords_SumsSecondsPerDateNewestFirstWithoutZeroDates()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 1, 900, Days: new Dictionary<DateOnly, long> { [Date("2026-12-02")] = 30, [Friday] = 600 }),
            new("0b4d1e85", 2, 7200, Days: new Dictionary<DateOnly, long> { [Date("2026-11-29")] = 0, [Friday] = 1200 }),
        ];

        var result = StatisticsModule.PracticeDays(records);

        Assert.Equal([new DayPractice(Friday, 1800), new DayPractice(Date("2026-12-02"), 30)], result);
    }

    [Fact]
    public void PracticeDays_RecordWithoutDays_UsesLastPracticeDateWithDaySeconds()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 1, 1840, new RecentPractice(Date("2026-12-02"), 600, 1800)),
            new("0b4d1e85", 1, 300, Days: new Dictionary<DateOnly, long> { [Date("2026-12-02")] = 45, [Friday] = 300 }),
        ];

        var result = StatisticsModule.PracticeDays(records);

        Assert.Equal([new DayPractice(Friday, 300), new DayPractice(Date("2026-12-02"), 645)], result);
    }

    [Fact]
    public void PracticeDays_RecordWithoutDaysOrRecentPractice_AddsNoDate()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 3, 1840),
            new("0b4d1e85", 1, 300, Days: new Dictionary<DateOnly, long> { [Friday] = 300 }),
        ];

        var result = StatisticsModule.PracticeDays(records);

        Assert.Equal([new DayPractice(Friday, 300)], result);
    }

    [Fact]
    public void PracticeDays_RecordWithRecentPracticeOfZeroSeconds_AddsNoDate()
    {
        StatisticsRecord[] records = [new("7f3a9c2e", 0, 0, new RecentPractice(Friday, 0, 0))];

        var result = StatisticsModule.PracticeDays(records);

        Assert.Empty(result);
    }

    [Fact]
    public void PracticeDays_NoRecords_ReturnsNoDates()
    {
        var result = StatisticsModule.PracticeDays([]);

        Assert.Empty(result);
    }

    [Fact]
    public void PracticeDays_DatesAcrossYearsInAnyOrder_ReturnsNewestFirst()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 1, 180, Days: new Dictionary<DateOnly, long>
            {
                [Date("2026-01-01")] = 60,
                [Date("2025-12-31")] = 60,
                [Date("2026-11-30")] = 60,
            }),
            new("0b4d1e85", 1, 60, Days: new Dictionary<DateOnly, long> { [Date("2026-02-10")] = 60 }),
        ];

        var result = StatisticsModule.PracticeDays(records);

        Assert.Equal(
            [Date("2026-11-30"), Date("2026-02-10"), Date("2026-01-01"), Date("2025-12-31")],
            result.Select(day => day.Date));
    }

    [Fact]
    public void PracticeDays_DaySumAboveIntMaxValue_ReturnsExactSum()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 1, 2_147_483_647, Days: new Dictionary<DateOnly, long> { [Friday] = 2_147_483_647 }),
            new("0b4d1e85", 1, 2_147_483_647, Days: new Dictionary<DateOnly, long> { [Friday] = 2_147_483_647 }),
        ];

        var result = StatisticsModule.PracticeDays(records);

        Assert.Equal([new DayPractice(Friday, 4_294_967_294)], result);
    }

    [Fact]
    public void Totals_DaySumsAboveIntMaxValue_ReturnsExactSums()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 1, 2_147_483_647, new RecentPractice(Friday, 2_147_483_647, 2_147_483_647)),
            new("0b4d1e85", 1, 2_147_483_647, new RecentPractice(Friday, 2_147_483_647, 2_147_483_647)),
        ];

        var result = StatisticsModule.Totals(records, Friday);

        Assert.Equal(new PracticeTotals(4_294_967_294, 4_294_967_294, 4_294_967_294), result);
    }

    [Fact]
    public void Load_MissingDataFolder_ReturnsNoRecords()
    {
        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Fact]
    public void Load_MissingDataFolder_CreatesNothing()
    {
        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(Directory.GetFileSystemEntries(_folder.Path));
    }

    [Fact]
    public void Load_DataFolderIsRegularFile_ReturnsNoRecords()
    {
        _folder.CreateFile("summer\tété", DataFolderName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Fact]
    public void Load_MissingFile_ReturnsNoRecords()
    {
        _folder.CreateFolder(DataFolderName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Fact]
    public void Load_MissingFile_CreatesNoFile()
    {
        _folder.CreateFolder(DataFolderName);

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(Directory.GetFileSystemEntries(DataFolder));
    }

    [Fact]
    public void Load_ValidFile_ReturnsRecordsInFileOrder()
    {
        _folder.CreateFile(
            """
            [
              { "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 },
              { "FileId": "0b4d1e85", "FileCompletions": 0, "TotalPracticeSeconds": 0 },
              { "FileId": "c1d2e3f4", "FileCompletions": 12, "TotalPracticeSeconds": 845 }
            ]
            """,
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal(
            [
                new StatisticsRecord("7f3a9c2e", 3, 1840),
                new StatisticsRecord("0b4d1e85", 0, 0),
                new StatisticsRecord("c1d2e3f4", 12, 845),
            ],
            result);
    }

    [Fact]
    public void Load_ValidFile_LeavesFileUnchanged()
    {
        const string content = """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""";
        var path = _folder.CreateFile(content, DataEntry(StatisticsFileName));

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(path));
    }

    [Fact]
    public void Load_ValidFileWithBom_ReturnsRecords()
    {
        _folder.CreateFileWithBom(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 3, 1840)], result);
    }

    [Fact]
    public void Load_EmptyArray_ReturnsNoRecords()
    {
        _folder.CreateFile("[]", DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Fact]
    public void Load_RecordWithUnknownFields_ReturnsRecordIgnoringThem()
    {
        _folder.CreateFile(
            """
            [
              {
                "Name": "animaux",
                "FileId": "7f3a9c2e",
                "LastPractice": { "Day": "lundi" },
                "FileCompletions": 3,
                "TotalPracticeSeconds": 1840,
                "Tags": [ "été", "chat" ]
              }
            ]
            """,
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 3, 1840)], result);
    }

    [Fact]
    public void Load_AfterRecordedPractices_ReturnsRecordedRecords()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);
        StatisticsModule.RecordPractice(_folder.Path, "0b4d1e85", 61, completed: false, Friday);
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 5, completed: false, Friday);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal(
            [
                new StatisticsRecord("7f3a9c2e", 1, 850, new RecentPractice(Friday, 850, 850)),
                new StatisticsRecord("0b4d1e85", 0, 61, new RecentPractice(Friday, 61, 61)),
            ],
            result.Select(record => record with { Days = null }));
    }

    [Fact]
    public void Load_AfterRecordedPractices_ReturnsRecordedPracticeDays()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, new DateOnly(2026, 12, 2));
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 5, completed: false, Friday);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([(new DateOnly(2026, 12, 2), 845L), (Friday, 5L)], PracticeDaysOf(Assert.Single(result)));
    }

    [Fact]
    public void Load_InvalidFileWithBackupNameTaken_ReturnsNoRecords()
    {
        _folder.CreateFile("not json", DataEntry(StatisticsFileName));
        _folder.CreateFile("[", DataEntry(BackupFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Fact]
    public void Load_InvalidFileWithBackupNameTaken_LeavesInvalidFileUnchanged()
    {
        var path = _folder.CreateFile("not json", DataEntry(StatisticsFileName));
        _folder.CreateFile("[", DataEntry(BackupFileName));

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal("not json"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Fact]
    public void Load_InvalidFileWithBackupNameTaken_LeavesExistingBackupUnchanged()
    {
        _folder.CreateFile("not json", DataEntry(StatisticsFileName));
        var backup = _folder.CreateFile("[", DataEntry(BackupFileName));

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal("["u8.ToArray(), File.ReadAllBytes(backup));
    }

    [Fact]
    public void Load_TotalPracticeSecondsAboveIntMaxValue_ReturnsExactValue()
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 2147483647, "TotalPracticeSeconds": 7730941260 }]""",
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 2_147_483_647, 7_730_941_260)], result);
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void Load_InvalidFile_ReturnsNoRecords(string content)
    {
        _folder.CreateFile(content, DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void Load_InvalidFile_RenamesFileToBackupInDataFolderWithIdenticalBytes(string content)
    {
        var original = _folder.CreateFile(content, DataEntry(StatisticsFileName));
        var originalBytes = File.ReadAllBytes(original);

        StatisticsModule.Load(_folder.Path, Clock);

        var backup = Path.Combine(DataFolder, BackupFileName);
        Assert.Equal([backup], Directory.GetFileSystemEntries(DataFolder));
        Assert.Equal(originalBytes, File.ReadAllBytes(backup));
    }

    [Theory]
    [MemberData(nameof(InvalidByteContents))]
    public void Load_InvalidUtf8InFileId_ReturnsNoRecords(byte[] content)
    {
        _folder.CreateFile(content, DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Theory]
    [MemberData(nameof(InvalidByteContents))]
    public void Load_InvalidUtf8InFileId_RenamesFileToBackupInDataFolderWithIdenticalBytes(byte[] content)
    {
        _folder.CreateFile(content, DataEntry(StatisticsFileName));

        StatisticsModule.Load(_folder.Path, Clock);

        var backup = Path.Combine(DataFolder, BackupFileName);
        Assert.Equal([backup], Directory.GetFileSystemEntries(DataFolder));
        Assert.Equal(content, File.ReadAllBytes(backup));
    }

    [Fact]
    public void Load_InvalidFileNearMidnight_NamesBackupWithLocalDateAndTime()
    {
        _folder.CreateFile("not json", DataEntry(StatisticsFileName));
        var clock = new FixedTimeProvider(
            new DateTimeOffset(2026, 3, 4, 22, 5, 7, TimeSpan.Zero),
            LocalZone(TimeSpan.FromHours(11)));

        StatisticsModule.Load(_folder.Path, clock);

        Assert.Equal(
            [Path.Combine(DataFolder, "statistics.corrupted-2026-03-05-090507.json")],
            Directory.GetFileSystemEntries(DataFolder));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_UnreadableFile_ReturnsNoRecords()
    {
        _folder.CreateUnreadableFile("[]", DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_UnreadableFile_LeavesFileInPlaceWithoutBackup()
    {
        var path = _folder.CreateUnreadableFile("[]", DataEntry(StatisticsFileName));

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
    }

    [Fact]
    public void Load_SymbolicLinkLoop_ReturnsNoRecords()
    {
        CreateSymbolicLinkLoop();

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Fact]
    public void Load_SymbolicLinkLoop_LeavesLinkInPlaceWithoutBackup()
    {
        var path = CreateSymbolicLinkLoop();

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_InvalidFileInReadOnlyDataFolder_ReturnsNoRecords()
    {
        _folder.CreateFile("not json", DataEntry(StatisticsFileName));
        _folder.MakeFolderReadOnly(DataFolder);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_InvalidFileInReadOnlyDataFolder_LeavesFileUnchangedWithoutBackup()
    {
        var path = _folder.CreateFile("not json", DataEntry(StatisticsFileName));
        _folder.MakeFolderReadOnly(DataFolder);

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
        Assert.Equal("not json"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void RecordPractice_MissingDataFolder_CreatesFileWithOneRecord(bool completed, int expectedCompletions)
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed, Friday);

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", expectedCompletions, 845, new RecentPractice(Friday, 845, 845))],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_MissingDataFolder_CreatesDataFolderWithOnlyStatisticsFile()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        AssertAppFolderHoldsOnlyStatisticsFile();
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void RecordPractice_MissingFile_CreatesFileWithOneRecord(bool completed, int expectedCompletions)
    {
        _folder.CreateFolder(DataFolderName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed, Friday);

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", expectedCompletions, 845, new RecentPractice(Friday, 845, 845))],
            SavedStatistics.Read(_folder.Path));
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 3)]
    public void RecordPractice_ExistingRecord_StoresAccumulatedRecord(bool completed, int expectedCompletions)
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed, Friday);

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", expectedCompletions, 2685, new RecentPractice(Friday, 845, 845))],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_ValidFileWithBom_StoresAccumulatedRecord()
    {
        _folder.CreateFileWithBom(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", 4, 2685, new RecentPractice(Friday, 845, 845))],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_ExistingRecordAmongOthers_KeepsOtherRecordsUnchangedAndInOrder()
    {
        _folder.CreateFile(
            """
            [
              { "FileId": "0b4d1e85", "FileCompletions": 1, "TotalPracticeSeconds": 61 },
              { "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 },
              { "FileId": "c1d2e3f4", "FileCompletions": 0, "TotalPracticeSeconds": 0 }
            ]
            """,
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 5, completed: true, Friday);

        Assert.Equal(
            [
                new StatisticsRecord("0b4d1e85", 1, 61),
                new StatisticsRecord("7f3a9c2e", 4, 1845, new RecentPractice(Friday, 5, 5)),
                new StatisticsRecord("c1d2e3f4", 0, 0),
            ],
            SavedStatistics.Read(_folder.Path));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void RecordPractice_FileIdAbsent_AppendsRecordAfterExistingOnes(bool completed, int expectedCompletions)
    {
        _folder.CreateFile(
            """
            [
              { "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 },
              { "FileId": "c1d2e3f4", "FileCompletions": 12, "TotalPracticeSeconds": 5730 }
            ]
            """,
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "0b4d1e85", 61, completed, Friday);

        Assert.Equal(
            [
                new StatisticsRecord("7f3a9c2e", 3, 1840),
                new StatisticsRecord("c1d2e3f4", 12, 5730),
                new StatisticsRecord("0b4d1e85", expectedCompletions, 61, new RecentPractice(Friday, 61, 61)),
            ],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_EmptyArray_AppendsRecord()
    {
        _folder.CreateFile("[]", DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "0b4d1e85", 61, completed: false, Friday);

        Assert.Equal(
            [new StatisticsRecord("0b4d1e85", 0, 61, new RecentPractice(Friday, 61, 61))],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_RecordsWithUnknownFields_WritesOnlyKnownFields()
    {
        _folder.CreateFile(RecordsWithUnknownFields, DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal([FieldsWithoutRecentPractice, FieldsWithRecentPractice], ReadSavedFieldNames(_folder.Path));
    }

    [Fact]
    public void RecordPractice_RecordsWithUnknownFields_StoresKnownValues()
    {
        _folder.CreateFile(RecordsWithUnknownFields, DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal(
            [
                new StatisticsRecord("0b4d1e85", 1, 61),
                new StatisticsRecord("7f3a9c2e", 4, 2685, new RecentPractice(Friday, 845, 845)),
            ],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_SumAboveIntMaxValue_StoresExactSeconds()
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 2147483647 }]""",
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 2_147_483_647, completed: false, Friday);

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", 3, 4_294_967_294, new RecentPractice(Friday, 2_147_483_647, 2_147_483_647))],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_MissingFile_LeavesNoTemporaryFile()
    {
        _folder.CreateFolder(DataFolderName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        AssertAppFolderHoldsOnlyStatisticsFile();
    }

    [Fact]
    public void RecordPractice_ExistingFile_LeavesNoTemporaryFile()
    {
        var path = _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal([DataFolder], Directory.GetFileSystemEntries(_folder.Path));
        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
    }

    [Theory]
    [MemberData(nameof(LeftoverTemporaryContents))]
    public void RecordPractice_LeftoverTemporaryFile_StoresOnlyPracticedRecord(string leftover)
    {
        _folder.CreateFile(leftover, DataEntry(TemporaryFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", 1, 845, new RecentPractice(Friday, 845, 845))],
            SavedStatistics.Read(_folder.Path));
    }

    [Theory]
    [MemberData(nameof(LeftoverTemporaryContents))]
    public void RecordPractice_LeftoverTemporaryFile_LeavesOnlyStatisticsFile(string leftover)
    {
        _folder.CreateFile(leftover, DataEntry(TemporaryFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        AssertAppFolderHoldsOnlyStatisticsFile();
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void RecordPractice_InvalidFile_LeavesFileBytesUnchanged(string content)
    {
        var path = _folder.CreateFile(content, DataEntry(StatisticsFileName));
        var originalBytes = File.ReadAllBytes(path);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal(originalBytes, File.ReadAllBytes(path));
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void RecordPractice_InvalidFile_CreatesNoBackupOrTemporaryFile(string content)
    {
        var path = _folder.CreateFile(content, DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
    }

    [Theory]
    [MemberData(nameof(InvalidByteContents))]
    public void RecordPractice_InvalidUtf8InFileId_LeavesFileBytesUnchanged(byte[] content)
    {
        var path = _folder.CreateFile(content, DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal(content, File.ReadAllBytes(path));
    }

    [Theory]
    [MemberData(nameof(InvalidByteContents))]
    public void RecordPractice_InvalidUtf8InFileId_CreatesNoBackupOrTemporaryFile(byte[] content)
    {
        var path = _folder.CreateFile(content, DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_UnreadableFile_LeavesFileInPlaceWithoutTemporaryFile()
    {
        var path = _folder.CreateUnreadableFile("[]", DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
        Assert.Equal(UnixFileMode.None, File.GetUnixFileMode(path));
    }

    [Fact]
    public void RecordPractice_SymbolicLinkLoop_LeavesLinkInPlaceWithoutTemporaryFile()
    {
        var path = CreateSymbolicLinkLoop();

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
        Assert.Equal(path, new FileInfo(path).LinkTarget);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_ValidFileInReadOnlyDataFolder_LeavesFileUnchanged()
    {
        const string content = """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""";
        var path = _folder.CreateFile(content, DataEntry(StatisticsFileName));
        _folder.MakeFolderReadOnly(DataFolder);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal([path], Directory.GetFileSystemEntries(DataFolder));
        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_MissingFileInReadOnlyDataFolder_CreatesNothing()
    {
        _folder.CreateFolder(DataFolderName);
        _folder.MakeFolderReadOnly(DataFolder);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Empty(Directory.GetFileSystemEntries(DataFolder));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_MissingDataFolderInReadOnlyAppFolder_CreatesNothing()
    {
        _folder.MakeFolderReadOnly(_folder.Path);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Empty(Directory.GetFileSystemEntries(_folder.Path));
    }

    [Fact]
    public void RecordPractice_DataFolderIsRegularFile_DoesNotThrow()
    {
        _folder.CreateFile("summer\tété", DataFolderName);

        var exception = Record.Exception(() => StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday));

        Assert.Null(exception);
    }

    [Fact]
    public void RecordPractice_DataFolderIsRegularFile_LeavesFileBytesUnchanged()
    {
        var path = _folder.CreateFile("summer\tété", DataFolderName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true, Friday);

        Assert.Equal("summer\tété"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Fact]
    public void Load_RecordWithRecentPracticeFields_ReturnsRecordWithRecentPractice()
    {
        _folder.CreateFile(RecordWithRecentPractice("\"2026-12-04\"", "600", "1800"), DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 3, 1840, new RecentPractice(Friday, 600, 1800))], result);
    }

    [Fact]
    public void Load_RecordsWithAndWithoutRecentPracticeFields_ReturnsEachRecordAsStored()
    {
        _folder.CreateFile(
            """
            [
              { "FileId": "0b4d1e85", "FileCompletions": 1, "TotalPracticeSeconds": 61 },
              {
                "WeekPracticeSeconds": 400,
                "FileId": "7f3a9c2e",
                "DayPracticeSeconds": 50,
                "FileCompletions": 3,
                "LastPracticeDate": "2026-12-02",
                "TotalPracticeSeconds": 1840
              }
            ]
            """,
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal(
            [
                new StatisticsRecord("0b4d1e85", 1, 61),
                new StatisticsRecord("7f3a9c2e", 3, 1840, new RecentPractice(new DateOnly(2026, 12, 2), 50, 400)),
            ],
            result);
    }

    [Fact]
    public void Load_RecentPracticeSecondsAtLongMaxValue_ReturnsExactValues()
    {
        _folder.CreateFile(
            """
            [{
              "FileId": "7f3a9c2e",
              "FileCompletions": 3,
              "TotalPracticeSeconds": 9223372036854775807,
              "LastPracticeDate": "2026-12-04",
              "DayPracticeSeconds": 9223372036854775807,
              "WeekPracticeSeconds": 9223372036854775807
            }]
            """,
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", 3, long.MaxValue, new RecentPractice(Friday, long.MaxValue, long.MaxValue))],
            result);
    }

    [Theory]
    [MemberData(nameof(InvalidRecentPracticeContents))]
    public void Load_InvalidRecentPracticeFields_ReturnsNoRecords(string content)
    {
        _folder.CreateFile(content, DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Theory]
    [MemberData(nameof(InvalidRecentPracticeContents))]
    public void Load_InvalidRecentPracticeFields_RenamesFileToBackupWithIdenticalBytes(string content)
    {
        var original = _folder.CreateFile(content, DataEntry(StatisticsFileName));
        var originalBytes = File.ReadAllBytes(original);

        StatisticsModule.Load(_folder.Path, Clock);

        var backup = Path.Combine(DataFolder, BackupFileName);
        Assert.Equal([backup], Directory.GetFileSystemEntries(DataFolder));
        Assert.Equal(originalBytes, File.ReadAllBytes(backup));
    }

    [Theory]
    [MemberData(nameof(InvalidRecentPracticeContents))]
    public void RecordPractice_InvalidRecentPracticeFields_LeavesFileBytesUnchanged(string content)
    {
        var path = _folder.CreateFile(content, DataEntry(StatisticsFileName));
        var originalBytes = File.ReadAllBytes(path);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        Assert.Equal(originalBytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void RecordPractice_NewRecord_WritesRecentPracticeFieldsAsDateStringAndNumbers()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        var fields = ReadSavedRawFields(_folder.Path, "7f3a9c2e");
        Assert.Equal("\"2026-12-04\"", fields.GetValueOrDefault("LastPracticeDate"));
        Assert.Equal("120", fields.GetValueOrDefault("DayPracticeSeconds"));
        Assert.Equal("120", fields.GetValueOrDefault("WeekPracticeSeconds"));
    }

    [Fact]
    public void RecordPractice_NewRecord_StoresSecondsAsDayAndWeekOfSaveDate()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", 1, 120, new RecentPractice(Friday, 120, 120))],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_RecordWithoutRecentPractice_StoresSecondsAsDayAndWeekOfSaveDate()
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", 4, 1960, new RecentPractice(Friday, 120, 120))],
            SavedStatistics.Read(_folder.Path));
    }

    [Theory]
    [InlineData("2026-12-04", "2026-12-04", 170, 520)]
    [InlineData("2026-12-02", "2026-12-04", 120, 520)]
    [InlineData("2026-11-30", "2026-12-04", 120, 520)]
    [InlineData("2026-12-04", "2026-12-06", 120, 520)]
    [InlineData("2026-11-29", "2026-12-04", 120, 120)]
    [InlineData("2026-12-06", "2026-12-07", 120, 120)]
    [InlineData("2025-12-04", "2026-12-04", 120, 120)]
    [InlineData("2026-12-31", "2027-01-03", 120, 520)]
    [InlineData("2027-01-03", "2027-01-04", 120, 120)]
    [InlineData("2026-12-05", "2026-12-04", 120, 520)]
    [InlineData("2026-12-10", "2026-12-04", 120, 120)]
    public void RecordPractice_RecordWithRecentPractice_StoresDayAndWeekByDateOfSave(
        string lastPracticeDate,
        string saveDate,
        long expectedDaySeconds,
        long expectedWeekSeconds)
    {
        _folder.CreateFile(RecordWithRecentPractice($"\"{lastPracticeDate}\"", "50", "400"), DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Date(saveDate));

        Assert.Equal(
            [new StatisticsRecord("7f3a9c2e", 4, 1960, new RecentPractice(Date(saveDate), expectedDaySeconds, expectedWeekSeconds))],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_OtherRecordWithRecentPractice_KeepsItsRecentPracticeUnchanged()
    {
        _folder.CreateFile(
            """
            [
              {
                "FileId": "c1d2e3f4",
                "FileCompletions": 12,
                "TotalPracticeSeconds": 5730,
                "LastPracticeDate": "2026-11-29",
                "DayPracticeSeconds": 900,
                "WeekPracticeSeconds": 900
              },
              { "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }
            ]
            """,
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: false, Friday);

        Assert.Equal(
            [
                new StatisticsRecord("c1d2e3f4", 12, 5730, new RecentPractice(new DateOnly(2026, 11, 29), 900, 900)),
                new StatisticsRecord("7f3a9c2e", 3, 1960, new RecentPractice(Friday, 120, 120)),
            ],
            SavedStatistics.Read(_folder.Path));
    }

    [Fact]
    public void RecordPractice_OtherRecordWithoutRecentPractice_WritesItWithoutRecentPracticeFields()
    {
        _folder.CreateFile(
            """
            [
              { "FileId": "0b4d1e85", "FileCompletions": 1, "TotalPracticeSeconds": 61 },
              { "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }
            ]
            """,
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: false, Friday);

        Assert.Equal([FieldsWithoutRecentPractice, FieldsWithRecentPractice], ReadSavedFieldNames(_folder.Path));
    }

    [Fact]
    public void RecordPractice_OtherRecordWithRecentPracticeWithoutDays_WritesItWithoutDays()
    {
        _folder.CreateFile(
            """
            [
              { "FileId": "0b4d1e85", "FileCompletions": 1, "TotalPracticeSeconds": 900, "LastPracticeDate": "2026-11-29", "DayPracticeSeconds": 900, "WeekPracticeSeconds": 900 },
              { "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }
            ]
            """,
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: false, Friday);

        Assert.Null(SavedStatistics.ReadDays(_folder.Path, "0b4d1e85"));
    }

    [Fact]
    public void Load_RecordWithDays_ReturnsItsPracticeDays()
    {
        _folder.CreateFile(
            """
            [{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840, "LastPracticeDate": "2026-12-04", "DayPracticeSeconds": 600, "WeekPracticeSeconds": 1800, "Days": { "2026-12-02": 1200, "2026-12-04": 600 } }]
            """,
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([(new DateOnly(2026, 12, 2), 1200L), (Friday, 600L)], PracticeDaysOf(Assert.Single(result)));
    }

    [Fact]
    public void Load_RecordWithDaysWithoutRecentPractice_ReturnsItsPracticeDays()
    {
        _folder.CreateFile(RecordWithFields("""  "Days": { "2026-11-30": 300 } """), DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([(new DateOnly(2026, 11, 30), 300L)], PracticeDaysOf(Assert.Single(result)));
    }

    [Fact]
    public void Load_RecordWithEmptyDaysAndRecentPractice_ReturnsNoPracticeDays()
    {
        _folder.CreateFile(
            RecordWithFields("""  "LastPracticeDate": "2026-12-04", "DayPracticeSeconds": 600, "WeekPracticeSeconds": 1800, "Days": {} """),
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(PracticeDaysOf(Assert.Single(result)));
    }

    [Fact]
    public void Load_DaysWithZeroAndLongMaxValue_ReturnsExactValues()
    {
        _folder.CreateFile(
            RecordWithFields("""  "Days": { "2026-12-02": 0, "2026-12-04": 9223372036854775807 } """),
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([(new DateOnly(2026, 12, 2), 0L), (Friday, long.MaxValue)], PracticeDaysOf(Assert.Single(result)));
    }

    [Fact]
    public void Load_RecordWithoutDays_ReturnsLastPracticeDateAsOnlyPracticeDay()
    {
        _folder.CreateFile(RecordWithRecentPractice("\"2026-12-02\"", "50", "400"), DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([(new DateOnly(2026, 12, 2), 50L)], PracticeDaysOf(Assert.Single(result)));
    }

    [Fact]
    public void Load_RecordWithoutDaysOrRecentPractice_ReturnsNoPracticeDays()
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(PracticeDaysOf(Assert.Single(result)));
    }

    [Theory]
    [MemberData(nameof(InvalidDaysContents))]
    public void Load_InvalidDays_ReturnsNoRecords(string content)
    {
        _folder.CreateFile(content, DataEntry(StatisticsFileName));

        var result = StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(result);
    }

    [Theory]
    [MemberData(nameof(InvalidDaysContents))]
    public void Load_InvalidDays_RenamesFileToBackupWithIdenticalBytes(string content)
    {
        var original = _folder.CreateFile(content, DataEntry(StatisticsFileName));
        var originalBytes = File.ReadAllBytes(original);

        StatisticsModule.Load(_folder.Path, Clock);

        var backup = Path.Combine(DataFolder, BackupFileName);
        Assert.Equal([backup], Directory.GetFileSystemEntries(DataFolder));
        Assert.Equal(originalBytes, File.ReadAllBytes(backup));
    }

    [Theory]
    [MemberData(nameof(InvalidDaysContents))]
    public void RecordPractice_InvalidDays_LeavesFileBytesUnchanged(string content)
    {
        var path = _folder.CreateFile(content, DataEntry(StatisticsFileName));
        var originalBytes = File.ReadAllBytes(path);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        Assert.Equal(originalBytes, File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData("""{ "2026-12-02": 50 }""", "2026-12-02", 50, """{ "2026-12-02": 50, "2026-12-04": 120 }""")]
    [InlineData("""{ "2026-12-04": 30 }""", "2026-12-04", 30, """{ "2026-12-04": 150 }""")]
    public void RecordPractice_RecordWithDays_AddsSecondsToSaveDateInDays(
        string daysBefore,
        string lastPracticeDate,
        long daySeconds,
        string expectedDays)
    {
        _folder.CreateFile(
            RecordWithFields($"\"LastPracticeDate\": \"{lastPracticeDate}\", \"DayPracticeSeconds\": {daySeconds}, \"WeekPracticeSeconds\": 400, \"Days\": {daysBefore}"),
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        AssertSavedDays(expectedDays, "7f3a9c2e");
    }

    [Theory]
    [InlineData("2026-12-02", 50, """{ "2026-12-02": 50, "2026-12-04": 120 }""")]
    [InlineData("2026-12-04", 30, """{ "2026-12-04": 150 }""")]
    public void RecordPractice_RecordWithoutDays_AddsSecondsToLastPracticeDayInDays(
        string lastPracticeDate,
        long daySeconds,
        string expectedDays)
    {
        _folder.CreateFile(RecordWithRecentPractice($"\"{lastPracticeDate}\"", $"{daySeconds}", "400"), DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        AssertSavedDays(expectedDays, "7f3a9c2e");
    }

    [Fact]
    public void RecordPractice_RecordWithoutDaysOrRecentPractice_WritesDaysWithSaveDateOnly()
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        AssertSavedDays("""{ "2026-12-04": 120 }""", "7f3a9c2e");
    }

    [Fact]
    public void RecordPractice_NewRecord_WritesDaysWithSaveDateOnly()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        AssertSavedDays("""{ "2026-12-04": 120 }""", "7f3a9c2e");
    }

    [Fact]
    public void RecordPractice_NewRecordWithZeroSeconds_WritesSaveDateWithZeroSeconds()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 0, completed: true, Friday);

        AssertSavedDays("""{ "2026-12-04": 0 }""", "7f3a9c2e");
    }

    [Fact]
    public void RecordPractice_RecordWithDaysWithoutRecentPractice_AddsSaveDateToDays()
    {
        _folder.CreateFile(RecordWithFields("""  "Days": { "2026-12-02": 50 } """), DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        AssertSavedDays("""{ "2026-12-02": 50, "2026-12-04": 120 }""", "7f3a9c2e");
    }

    [Fact]
    public void RecordPractice_DaysInFileOutOfOrder_WritesDatesInAscendingOrder()
    {
        _folder.CreateFile(
            RecordWithFields("""  "Days": { "2026-12-10": 70, "2026-12-02": 50, "2026-11-30": 300 } """),
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        AssertSavedDays("""{ "2026-11-30": 300, "2026-12-02": 50, "2026-12-04": 120, "2026-12-10": 70 }""", "7f3a9c2e");
    }

    [Fact]
    public void RecordPractice_NewRecord_WritesDaysAfterWeekPracticeSeconds()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: true, Friday);

        var names = SavedStatistics.ReadJson(_folder.Path, root => root[0].EnumerateObject().Select(property => property.Name).ToList());
        Assert.Equal(["WeekPracticeSeconds", "Days"], names.SkipWhile(name => name != "WeekPracticeSeconds"));
    }

    [Fact]
    public void RecordPractice_OtherRecordWithDays_KeepsItsDaysUnchanged()
    {
        _folder.CreateFile(
            """
            [
              {
                "FileId": "c1d2e3f4",
                "FileCompletions": 12,
                "TotalPracticeSeconds": 5730,
                "LastPracticeDate": "2026-12-02",
                "DayPracticeSeconds": 900,
                "WeekPracticeSeconds": 1200,
                "Days": { "2026-11-30": 300, "2026-12-02": 900 }
              },
              { "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }
            ]
            """,
            DataEntry(StatisticsFileName));

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 120, completed: false, Friday);

        AssertSavedDays("""{ "2026-11-30": 300, "2026-12-02": 900 }""", "c1d2e3f4");
    }

    public static TheoryData<string> InvalidDaysContents() => new()
    {
        RecordWithFields("""  "Days": [] """),
        RecordWithFields("""  "Days": [ "2026-12-04", 600 ] """),
        RecordWithFields("""  "Days": "2026-12-04" """),
        RecordWithFields("""  "Days": 600 """),
        RecordWithFields("""  "Days": null """),
        RecordWithFields("""  "Days": { "2026-12-4": 600 } """),
        RecordWithFields("""  "Days": { "2026-02-30": 600 } """),
        RecordWithFields("""  "Days": { "04.12.2026": 600 } """),
        RecordWithFields("""  "Days": { "2026-12-04T10:00:00": 600 } """),
        RecordWithFields("""  "Days": { "": 600 } """),
        RecordWithFields("""  "Days": { " 2026-12-04": 600 } """),
        RecordWithFields("""  "Days": { "2026-12-04 ": 600 } """),
        RecordWithFields("""  "Days": { "été": 600 } """),
        RecordWithFields("""  "Days": { "2026-12-04": -1 } """),
        RecordWithFields("""  "Days": { "2026-12-04": 1.5 } """),
        RecordWithFields("""  "Days": { "2026-12-04": 600.0 } """),
        RecordWithFields("""  "Days": { "2026-12-04": 1e3 } """),
        RecordWithFields("""  "Days": { "2026-12-04": "600" } """),
        RecordWithFields("""  "Days": { "2026-12-04": null } """),
        RecordWithFields("""  "Days": { "2026-12-04": {} } """),
        RecordWithFields("""  "Days": { "2026-12-04": 9223372036854775808 } """),
        RecordWithFields("""  "Days": { "2026-12-02": 50, "2026-12-04": 30, "2026-12-04": 30 } """),
    };

    public static TheoryData<string> InvalidRecentPracticeContents() => new()
    {
        RecordWithFields("""  "LastPracticeDate": "2026-12-04" """),
        RecordWithFields("""  "DayPracticeSeconds": 600 """),
        RecordWithFields("""  "WeekPracticeSeconds": 1800 """),
        RecordWithFields("""  "LastPracticeDate": "2026-12-04", "DayPracticeSeconds": 600 """),
        RecordWithFields("""  "LastPracticeDate": "2026-12-04", "WeekPracticeSeconds": 1800 """),
        RecordWithFields("""  "DayPracticeSeconds": 600, "WeekPracticeSeconds": 1800 """),
        RecordWithRecentPractice("\"2026-12-4\"", "600", "1800"),
        RecordWithRecentPractice("\"2026-02-30\"", "600", "1800"),
        RecordWithRecentPractice("\"04.12.2026\"", "600", "1800"),
        RecordWithRecentPractice("\"2026-12-04T10:00:00\"", "600", "1800"),
        RecordWithRecentPractice("\"\"", "600", "1800"),
        RecordWithRecentPractice("\" 2026-12-04\"", "600", "1800"),
        RecordWithRecentPractice("\"2026-12-04 \"", "600", "1800"),
        RecordWithRecentPractice("20261204", "600", "1800"),
        RecordWithRecentPractice("null", "600", "1800"),
        RecordWithRecentPractice("\"2026-12-04\"", "-1", "1800"),
        RecordWithRecentPractice("\"2026-12-04\"", "1.5", "1800"),
        RecordWithRecentPractice("\"2026-12-04\"", "600.0", "1800"),
        RecordWithRecentPractice("\"2026-12-04\"", "1e3", "1800"),
        RecordWithRecentPractice("\"2026-12-04\"", "\"600\"", "1800"),
        RecordWithRecentPractice("\"2026-12-04\"", "null", "1800"),
        RecordWithRecentPractice("\"2026-12-04\"", "9223372036854775808", "1800"),
        RecordWithRecentPractice("\"2026-12-04\"", "600", "-1"),
        RecordWithRecentPractice("\"2026-12-04\"", "600", "1.5"),
        RecordWithRecentPractice("\"2026-12-04\"", "600", "1e3"),
        RecordWithRecentPractice("\"2026-12-04\"", "600", "\"1800\""),
        RecordWithRecentPractice("\"2026-12-04\"", "600", "null"),
        RecordWithRecentPractice("\"2026-12-04\"", "600", "9223372036854775808"),
    };

    public static TheoryData<string> InvalidContents() => new()
    {
        "not json",
        "",
        "[",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }""",
        """{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }""",
        "[1]",
        """["7f3a9c2e"]""",
        "[null]",
        "[[]]",
        """[{ "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 3 }]""",
        """[{ "FileId": 12345678, "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7F3A9C2E", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e0", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2g", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": -1, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": -1 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 1.5, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1.5 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": "3", "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": "1840" }]""",
        """[{ "FileId": null, "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": null, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": null }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 3.0, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 1e3, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840.0 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1e3 }]""",
        """[{ "FileId": "7f3a9c2e", "FileCompletions": 2147483648, "TotalPracticeSeconds": 1840 }]""",
        """[{ "FileId": "\ud800f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
        """
        [
          { "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 },
          { "FileId": "0b4d1e85", "FileCompletions": 1, "TotalPracticeSeconds": 845 },
          { "FileId": "7f3a9c2e", "FileCompletions": 0, "TotalPracticeSeconds": 0 }
        ]
        """,
    };

    public static TheoryData<string> LeftoverTemporaryContents() => new()
    {
        "not json",
        "",
        """[{ "FileId": "c1d2e3f4", "FileCompletions": 12, "TotalPracticeSeconds": 91200 }, { "FileId": "0b4d1e85", "FileCompletions": 7, "TotalPracticeSeconds": 5730 }, { "FileId": "deadbeef", "FileCompletions": 1, "TotalPracticeSeconds": 61 }]""",
    };

    public static TheoryData<byte[]> InvalidByteContents() => new()
    {
        Bytes("[{\"FileId\":\"7f3a"u8, [0xC3, 0x28], "9c2e\",\"FileCompletions\":3,\"TotalPracticeSeconds\":1840}]"u8),
    };

    private static byte[] Bytes(ReadOnlySpan<byte> before, ReadOnlySpan<byte> middle, ReadOnlySpan<byte> after) =>
        [.. before, .. middle, .. after];

    private static string RecordWithFields(string fields) =>
        $$"""[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840, {{fields}} }]""";

    private static string RecordWithRecentPractice(string date, string daySeconds, string weekSeconds) =>
        RecordWithFields($"\"LastPracticeDate\": {date}, \"DayPracticeSeconds\": {daySeconds}, \"WeekPracticeSeconds\": {weekSeconds}");

    private static DateOnly Date(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static TimeZoneInfo LocalZone(TimeSpan offset) =>
        TimeZoneInfo.CreateCustomTimeZone("vocabdrill-test", offset, "vocabdrill-test", "vocabdrill-test");

    private static Dictionary<string, string> ReadSavedRawFields(string appFolder, string fileId) =>
        SavedStatistics.ReadJson(appFolder, root => root.EnumerateArray()
            .Single(element => element.GetProperty("FileId").GetString() == fileId)
            .EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetRawText(), StringComparer.Ordinal));

    private static List<string[]> ReadSavedFieldNames(string appFolder) =>
        SavedStatistics.ReadJson(appFolder, root => root.EnumerateArray()
            .Select(element => element.EnumerateObject()
                .Select(property => property.Name)
                .Order(StringComparer.Ordinal)
                .ToArray())
            .ToList());

    private static List<(DateOnly, long)> PracticeDaysOf(StatisticsRecord record) =>
        record.PracticeDays().OrderBy(day => day.Key).Select(day => (day.Key, day.Value)).ToList();

    private void AssertSavedDays(string expectedDays, string fileId)
    {
        using var document = JsonDocument.Parse(expectedDays);
        var expected = document.RootElement.EnumerateObject().Select(day => (day.Name, day.Value.GetInt64())).ToList();

        var saved = SavedStatistics.ReadDays(_folder.Path, fileId);

        Assert.NotNull(saved);
        Assert.Equal(expected, saved, EqualityComparer<(string, long)>.Default);
    }

    private string DataFolder => Path.Combine(_folder.Path, DataFolderName);

    private string DataEntry(string name)
    {
        _folder.CreateFolder(DataFolderName);
        return Path.Combine(DataFolderName, name);
    }

    private void AssertAppFolderHoldsOnlyStatisticsFile()
    {
        Assert.Equal([DataFolder], Directory.GetFileSystemEntries(_folder.Path));
        Assert.Equal([Path.Combine(DataFolder, StatisticsFileName)], Directory.GetFileSystemEntries(DataFolder));
    }

    private string CreateSymbolicLinkLoop()
    {
        var name = DataEntry(StatisticsFileName);
        return _folder.CreateSymbolicLink(name, Path.Combine(_folder.Path, name));
    }
}
