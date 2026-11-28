using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class StatisticsModuleTests : IDisposable
{
    private const string StatisticsFileName = "statistics.json";

    private const string BackupFileName = "statistics.corrupted-2026-11-28-143005.json";

    private const string TemporaryFileName = ".statistics.json.vocabdrill-tmp";

    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 11, 28, 13, 30, 5, TimeSpan.Zero),
        LocalZone(TimeSpan.FromHours(1)));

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
    public void TotalPracticeSeconds_SeveralRecords_ReturnsSumOfAllRecords()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 3, 1840),
            new("0b4d1e85", 0, 0),
            new("c1d2e3f4", 1, 845),
        ];

        var result = StatisticsModule.TotalPracticeSeconds(records);

        Assert.Equal(2685, result);
    }

    [Fact]
    public void TotalPracticeSeconds_OneRecord_ReturnsItsSeconds()
    {
        StatisticsRecord[] records = [new("7f3a9c2e", 3, 1840)];

        var result = StatisticsModule.TotalPracticeSeconds(records);

        Assert.Equal(1840, result);
    }

    [Fact]
    public void TotalPracticeSeconds_NoRecords_ReturnsZero()
    {
        var result = StatisticsModule.TotalPracticeSeconds([]);

        Assert.Equal(0, result);
    }

    [Fact]
    public void TotalPracticeSeconds_SumAboveIntMaxValue_ReturnsExactSum()
    {
        StatisticsRecord[] records =
        [
            new("7f3a9c2e", 1, 2_147_483_647),
            new("0b4d1e85", 1, 2_147_483_647),
        ];

        var result = StatisticsModule.TotalPracticeSeconds(records);

        Assert.Equal(4_294_967_294, result);
    }

    [Fact]
    public void Load_MissingFile_ReturnsNoRecords()
    {
        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(result);
    }

    [Fact]
    public void Load_MissingFile_CreatesNoFile()
    {
        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Empty(Directory.GetFileSystemEntries(_folder.Path));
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
            StatisticsFileName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(
            result,
            new StatisticsRecord("7f3a9c2e", 3, 1840),
            new StatisticsRecord("0b4d1e85", 0, 0),
            new StatisticsRecord("c1d2e3f4", 12, 845));
    }

    [Fact]
    public void Load_ValidFile_LeavesFileUnchanged()
    {
        const string content = """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""";
        var path = _folder.CreateFile(content, StatisticsFileName);

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([path], Directory.GetFileSystemEntries(_folder.Path));
        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(path));
    }

    [Fact]
    public void Load_ValidFileWithBom_ReturnsRecords()
    {
        _folder.CreateFileWithBom(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            StatisticsFileName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(result, new StatisticsRecord("7f3a9c2e", 3, 1840));
    }

    [Fact]
    public void Load_EmptyArray_ReturnsNoRecords()
    {
        _folder.CreateFile("[]", StatisticsFileName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(result);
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
            StatisticsFileName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(result, new StatisticsRecord("7f3a9c2e", 3, 1840));
    }

    [Fact]
    public void Load_AfterRecordedPractices_ReturnsRecordedRecords()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);
        StatisticsModule.RecordPractice(_folder.Path, "0b4d1e85", 61, completed: false);
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 5, completed: false);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(
            result,
            new StatisticsRecord("7f3a9c2e", 1, 850),
            new StatisticsRecord("0b4d1e85", 0, 61));
    }

    [Fact]
    public void Load_InvalidFileWithBackupNameTaken_ReturnsNoRecords()
    {
        _folder.CreateFile("not json", StatisticsFileName);
        _folder.CreateFile("[", BackupFileName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(result);
    }

    [Fact]
    public void Load_InvalidFileWithBackupNameTaken_LeavesInvalidFileUnchanged()
    {
        var path = _folder.CreateFile("not json", StatisticsFileName);
        _folder.CreateFile("[", BackupFileName);

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal("not json"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Fact]
    public void Load_InvalidFileWithBackupNameTaken_LeavesExistingBackupUnchanged()
    {
        _folder.CreateFile("not json", StatisticsFileName);
        var backup = _folder.CreateFile("[", BackupFileName);

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal("["u8.ToArray(), File.ReadAllBytes(backup));
    }

    [Fact]
    public void Load_TotalPracticeSecondsAboveIntMaxValue_ReturnsExactValue()
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 2147483647, "TotalPracticeSeconds": 7730941260 }]""",
            StatisticsFileName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(result, new StatisticsRecord("7f3a9c2e", 2_147_483_647, 7_730_941_260));
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void Load_InvalidFile_ReturnsResetWithLocalTimeBackupName(string content)
    {
        _folder.CreateFile(content, StatisticsFileName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        var reset = Assert.IsType<StatisticsLoad.Reset>(result);
        Assert.Equal(BackupFileName, reset.BackupFileName);
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void Load_InvalidFile_RenamesFileToBackupWithIdenticalBytes(string content)
    {
        var original = _folder.CreateFile(content, StatisticsFileName);
        var originalBytes = File.ReadAllBytes(original);

        StatisticsModule.Load(_folder.Path, Clock);

        var backup = Path.Combine(_folder.Path, BackupFileName);
        Assert.Equal([backup], Directory.GetFileSystemEntries(_folder.Path));
        Assert.Equal(originalBytes, File.ReadAllBytes(backup));
    }

    [Theory]
    [MemberData(nameof(InvalidByteContents))]
    public void Load_InvalidUtf8InFileId_ReturnsResetWithLocalTimeBackupName(byte[] content)
    {
        _folder.CreateFile(content, StatisticsFileName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        var reset = Assert.IsType<StatisticsLoad.Reset>(result);
        Assert.Equal(BackupFileName, reset.BackupFileName);
    }

    [Theory]
    [MemberData(nameof(InvalidByteContents))]
    public void Load_InvalidUtf8InFileId_RenamesFileToBackupWithIdenticalBytes(byte[] content)
    {
        _folder.CreateFile(content, StatisticsFileName);

        StatisticsModule.Load(_folder.Path, Clock);

        var backup = Path.Combine(_folder.Path, BackupFileName);
        Assert.Equal([backup], Directory.GetFileSystemEntries(_folder.Path));
        Assert.Equal(content, File.ReadAllBytes(backup));
    }

    [Fact]
    public void Load_InvalidFileNearMidnight_ReturnsBackupNameInLocalDateAndTime()
    {
        _folder.CreateFile("not json", StatisticsFileName);
        var clock = new FixedTimeProvider(
            new DateTimeOffset(2026, 3, 4, 22, 5, 7, TimeSpan.Zero),
            LocalZone(TimeSpan.FromHours(11)));

        var result = StatisticsModule.Load(_folder.Path, clock);

        var reset = Assert.IsType<StatisticsLoad.Reset>(result);
        Assert.Equal("statistics.corrupted-2026-03-05-090507.json", reset.BackupFileName);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_UnreadableFile_ReturnsNoRecords()
    {
        _folder.CreateUnreadableFile("[]", StatisticsFileName);

        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_UnreadableFile_LeavesFileInPlaceWithoutBackup()
    {
        var path = _folder.CreateUnreadableFile("[]", StatisticsFileName);

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([path], Directory.GetFileSystemEntries(_folder.Path));
    }

    [Fact]
    public void Load_SymbolicLinkLoop_ReturnsNoRecords()
    {
        CreateSymbolicLinkLoop();

        var result = StatisticsModule.Load(_folder.Path, Clock);

        AssertLoaded(result);
    }

    [Fact]
    public void Load_SymbolicLinkLoop_LeavesLinkInPlaceWithoutBackup()
    {
        var path = CreateSymbolicLinkLoop();

        StatisticsModule.Load(_folder.Path, Clock);

        Assert.Equal([path], Directory.GetFileSystemEntries(_folder.Path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_InvalidFileInReadOnlyFolder_ReturnsNoRecords()
    {
        var appFolder = _folder.CreateFolder("app");
        _folder.CreateFile("not json", Path.Combine("app", StatisticsFileName));
        _folder.MakeFolderReadOnly(appFolder);

        var result = StatisticsModule.Load(appFolder, Clock);

        AssertLoaded(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Load_InvalidFileInReadOnlyFolder_LeavesFileUnchangedWithoutBackup()
    {
        var appFolder = _folder.CreateFolder("app");
        var path = _folder.CreateFile("not json", Path.Combine("app", StatisticsFileName));
        _folder.MakeFolderReadOnly(appFolder);

        StatisticsModule.Load(appFolder, Clock);

        Assert.Equal([path], Directory.GetFileSystemEntries(appFolder));
        Assert.Equal("not json"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RecordPractice_MissingFile_ReturnsSaved(bool completed)
    {
        var result = StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed);

        Assert.IsType<SaveResult.Saved>(result);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void RecordPractice_MissingFile_CreatesFileWithOneRecord(bool completed, int expectedCompletions)
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed);

        Assert.Equal([new StatisticsRecord("7f3a9c2e", expectedCompletions, 845)], ReadSavedRecords(_folder.Path));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RecordPractice_ExistingRecord_ReturnsSaved(bool completed)
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            StatisticsFileName);

        var result = StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed);

        Assert.IsType<SaveResult.Saved>(result);
    }

    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 3)]
    public void RecordPractice_ExistingRecord_StoresAccumulatedRecord(bool completed, int expectedCompletions)
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed);

        Assert.Equal([new StatisticsRecord("7f3a9c2e", expectedCompletions, 2685)], ReadSavedRecords(_folder.Path));
    }

    [Fact]
    public void RecordPractice_ValidFileWithBom_ReturnsSaved()
    {
        _folder.CreateFileWithBom(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            StatisticsFileName);

        var result = StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.IsType<SaveResult.Saved>(result);
    }

    [Fact]
    public void RecordPractice_ValidFileWithBom_StoresAccumulatedRecord()
    {
        _folder.CreateFileWithBom(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 4, 2685)], ReadSavedRecords(_folder.Path));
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
            StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 5, completed: true);

        Assert.Equal(
            [
                new StatisticsRecord("0b4d1e85", 1, 61),
                new StatisticsRecord("7f3a9c2e", 4, 1845),
                new StatisticsRecord("c1d2e3f4", 0, 0),
            ],
            ReadSavedRecords(_folder.Path));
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
            StatisticsFileName);

        var result = StatisticsModule.RecordPractice(_folder.Path, "0b4d1e85", 61, completed);

        Assert.IsType<SaveResult.Saved>(result);
        Assert.Equal(
            [
                new StatisticsRecord("7f3a9c2e", 3, 1840),
                new StatisticsRecord("c1d2e3f4", 12, 5730),
                new StatisticsRecord("0b4d1e85", expectedCompletions, 61),
            ],
            ReadSavedRecords(_folder.Path));
    }

    [Fact]
    public void RecordPractice_EmptyArray_AppendsRecord()
    {
        _folder.CreateFile("[]", StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "0b4d1e85", 61, completed: false);

        Assert.Equal([new StatisticsRecord("0b4d1e85", 0, 61)], ReadSavedRecords(_folder.Path));
    }

    [Fact]
    public void RecordPractice_RecordsWithUnknownFields_ReturnsSaved()
    {
        _folder.CreateFile(RecordsWithUnknownFields, StatisticsFileName);

        var result = StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.IsType<SaveResult.Saved>(result);
    }

    [Fact]
    public void RecordPractice_RecordsWithUnknownFields_WritesOnlyKnownFields()
    {
        _folder.CreateFile(RecordsWithUnknownFields, StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        string[] knownFields = ["FileCompletions", "FileId", "TotalPracticeSeconds"];
        Assert.Equal([knownFields, knownFields], ReadSavedFieldNames(_folder.Path));
    }

    [Fact]
    public void RecordPractice_RecordsWithUnknownFields_StoresKnownValues()
    {
        _folder.CreateFile(RecordsWithUnknownFields, StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal(
            [
                new StatisticsRecord("0b4d1e85", 1, 61),
                new StatisticsRecord("7f3a9c2e", 4, 2685),
            ],
            ReadSavedRecords(_folder.Path));
    }

    [Fact]
    public void RecordPractice_SumAboveIntMaxValue_StoresExactSeconds()
    {
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 2147483647 }]""",
            StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 2_147_483_647, completed: false);

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 3, 4_294_967_294)], ReadSavedRecords(_folder.Path));
    }

    [Fact]
    public void RecordPractice_MissingFile_LeavesNoTemporaryFile()
    {
        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal(
            [Path.Combine(_folder.Path, StatisticsFileName)],
            Directory.GetFileSystemEntries(_folder.Path));
    }

    [Fact]
    public void RecordPractice_ExistingFile_LeavesNoTemporaryFile()
    {
        var path = _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal([path], Directory.GetFileSystemEntries(_folder.Path));
    }

    [Theory]
    [MemberData(nameof(LeftoverTemporaryContents))]
    public void RecordPractice_LeftoverTemporaryFile_ReturnsSaved(string leftover)
    {
        _folder.CreateFile(leftover, TemporaryFileName);

        var result = StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.IsType<SaveResult.Saved>(result);
    }

    [Theory]
    [MemberData(nameof(LeftoverTemporaryContents))]
    public void RecordPractice_LeftoverTemporaryFile_StoresOnlyPracticedRecord(string leftover)
    {
        _folder.CreateFile(leftover, TemporaryFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal([new StatisticsRecord("7f3a9c2e", 1, 845)], ReadSavedRecords(_folder.Path));
    }

    [Theory]
    [MemberData(nameof(LeftoverTemporaryContents))]
    public void RecordPractice_LeftoverTemporaryFile_LeavesOnlyStatisticsFile(string leftover)
    {
        _folder.CreateFile(leftover, TemporaryFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal(
            [Path.Combine(_folder.Path, StatisticsFileName)],
            Directory.GetFileSystemEntries(_folder.Path));
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void RecordPractice_InvalidFile_ReturnsGeneralError(string content)
    {
        _folder.CreateFile(content, StatisticsFileName);

        var result = StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal(new SaveResult.Failed(FailureReason.GeneralError), result);
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void RecordPractice_InvalidFile_LeavesFileBytesUnchanged(string content)
    {
        var path = _folder.CreateFile(content, StatisticsFileName);
        var originalBytes = File.ReadAllBytes(path);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal(originalBytes, File.ReadAllBytes(path));
    }

    [Theory]
    [MemberData(nameof(InvalidContents))]
    public void RecordPractice_InvalidFile_CreatesNoBackupOrTemporaryFile(string content)
    {
        var path = _folder.CreateFile(content, StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal([path], Directory.GetFileSystemEntries(_folder.Path));
    }

    [Theory]
    [MemberData(nameof(InvalidByteContents))]
    public void RecordPractice_InvalidUtf8InFileId_ReturnsGeneralError(byte[] content)
    {
        _folder.CreateFile(content, StatisticsFileName);

        var result = StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal(new SaveResult.Failed(FailureReason.GeneralError), result);
    }

    [Theory]
    [MemberData(nameof(InvalidByteContents))]
    public void RecordPractice_InvalidUtf8InFileId_LeavesFileBytesUnchanged(byte[] content)
    {
        var path = _folder.CreateFile(content, StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal(content, File.ReadAllBytes(path));
    }

    [Theory]
    [MemberData(nameof(InvalidByteContents))]
    public void RecordPractice_InvalidUtf8InFileId_CreatesNoBackupOrTemporaryFile(byte[] content)
    {
        var path = _folder.CreateFile(content, StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal([path], Directory.GetFileSystemEntries(_folder.Path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_UnreadableFile_ReturnsPermissionDenied()
    {
        _folder.CreateUnreadableFile("[]", StatisticsFileName);

        var result = StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal(new SaveResult.Failed(FailureReason.PermissionDenied), result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_UnreadableFile_LeavesFileInPlaceWithoutTemporaryFile()
    {
        var path = _folder.CreateUnreadableFile("[]", StatisticsFileName);

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal([path], Directory.GetFileSystemEntries(_folder.Path));
        Assert.Equal(UnixFileMode.None, File.GetUnixFileMode(path));
    }

    [Fact]
    public void RecordPractice_SymbolicLinkLoop_ReturnsGeneralError()
    {
        CreateSymbolicLinkLoop();

        var result = StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal(new SaveResult.Failed(FailureReason.GeneralError), result);
    }

    [Fact]
    public void RecordPractice_SymbolicLinkLoop_LeavesLinkInPlaceWithoutTemporaryFile()
    {
        var path = CreateSymbolicLinkLoop();

        StatisticsModule.RecordPractice(_folder.Path, "7f3a9c2e", 845, completed: true);

        Assert.Equal([path], Directory.GetFileSystemEntries(_folder.Path));
        Assert.Equal(path, new FileInfo(path).LinkTarget);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_ValidFileInReadOnlyFolder_ReturnsPermissionDenied()
    {
        var appFolder = _folder.CreateFolder("app");
        _folder.CreateFile(
            """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""",
            Path.Combine("app", StatisticsFileName));
        _folder.MakeFolderReadOnly(appFolder);

        var result = StatisticsModule.RecordPractice(appFolder, "7f3a9c2e", 845, completed: true);

        Assert.Equal(new SaveResult.Failed(FailureReason.PermissionDenied), result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_ValidFileInReadOnlyFolder_LeavesFileUnchanged()
    {
        const string content = """[{ "FileId": "7f3a9c2e", "FileCompletions": 3, "TotalPracticeSeconds": 1840 }]""";
        var appFolder = _folder.CreateFolder("app");
        var path = _folder.CreateFile(content, Path.Combine("app", StatisticsFileName));
        _folder.MakeFolderReadOnly(appFolder);

        StatisticsModule.RecordPractice(appFolder, "7f3a9c2e", 845, completed: true);

        Assert.Equal([path], Directory.GetFileSystemEntries(appFolder));
        Assert.Equal(Encoding.UTF8.GetBytes(content), File.ReadAllBytes(path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_MissingFileInReadOnlyFolder_ReturnsPermissionDenied()
    {
        var appFolder = _folder.CreateFolder("app");
        _folder.MakeFolderReadOnly(appFolder);

        var result = StatisticsModule.RecordPractice(appFolder, "7f3a9c2e", 845, completed: true);

        Assert.Equal(new SaveResult.Failed(FailureReason.PermissionDenied), result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void RecordPractice_MissingFileInReadOnlyFolder_CreatesNothing()
    {
        var appFolder = _folder.CreateFolder("app");
        _folder.MakeFolderReadOnly(appFolder);

        StatisticsModule.RecordPractice(appFolder, "7f3a9c2e", 845, completed: true);

        Assert.Empty(Directory.GetFileSystemEntries(appFolder));
    }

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

    private static TimeZoneInfo LocalZone(TimeSpan offset) =>
        TimeZoneInfo.CreateCustomTimeZone("vocabdrill-test", offset, "vocabdrill-test", "vocabdrill-test");

    private static List<StatisticsRecord> ReadSavedRecords(string appFolder)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(appFolder, StatisticsFileName)));
        return document.RootElement.EnumerateArray()
            .Select(element => new StatisticsRecord(
                element.GetProperty("FileId").GetString()!,
                element.GetProperty("FileCompletions").GetInt32(),
                element.GetProperty("TotalPracticeSeconds").GetInt64()))
            .ToList();
    }

    private static List<string[]> ReadSavedFieldNames(string appFolder)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(appFolder, StatisticsFileName)));
        return document.RootElement.EnumerateArray()
            .Select(element => element.EnumerateObject()
                .Select(property => property.Name)
                .Order(StringComparer.Ordinal)
                .ToArray())
            .ToList();
    }

    private string CreateSymbolicLinkLoop() =>
        _folder.CreateSymbolicLink(StatisticsFileName, Path.Combine(_folder.Path, StatisticsFileName));

    private static void AssertLoaded(StatisticsLoad result, params StatisticsRecord[] expected)
    {
        var loaded = Assert.IsType<StatisticsLoad.Loaded>(result);
        Assert.Equal(expected, loaded.Records);
    }
}
