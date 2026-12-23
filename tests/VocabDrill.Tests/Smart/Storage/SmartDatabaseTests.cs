using System.Runtime.Versioning;
using System.Text;
using Microsoft.Data.Sqlite;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SmartDatabaseTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private const string TodaysBackup = "vocabdrill-2026-12-23.db";

    private const string TodaysTemporaryBackup = "vocabdrill-2026-12-23.db.tmp";

    private const string CorruptedName = "vocabdrill.corrupted-2026-12-23-143005.db";

    private static readonly byte[] TextBytes = "summer\tété\n"u8.ToArray();

    private static readonly string[] SmartTables = ["Category", "CombinedExercise", "Exercise", "ExerciseDay", "Session", "Vocabulary"];

    private const string InsertCategory = "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ('Français', 0, 0)";

    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private string DataFolder => Path.Combine(_folder.Path, ".vocabdrill");

    private string DatabasePath => Path.Combine(DataFolder, "vocabdrill.db");

    private string BackupsFolder => Path.Combine(DataFolder, "backups");

    [Fact]
    public void Open_NewAppFolder_CreatesDatabaseFileInDataFolder()
    {
        using var database = OpenDatabase();

        Assert.True(File.Exists(DatabasePath));
    }

    [Fact]
    public void Open_ExistingDataFolderWithoutDatabase_CreatesDatabaseFile()
    {
        _folder.CreateFolder(".vocabdrill");

        using var database = OpenDatabase();

        Assert.True(File.Exists(DatabasePath));
    }

    [Fact]
    public void Open_NewAppFolder_SetsUserVersionToNumberOfMigrations()
    {
        using var database = OpenDatabase();

        Assert.Equal(DatabaseSchema.Migrations.Count, SqliteFile.UserVersion(database.Connection));
    }

    [Fact]
    public void Open_NewAppFolder_CreatesSixSmartTables()
    {
        using var database = OpenDatabase();

        Assert.Equal(
            ["Category", "CombinedExercise", "Exercise", "ExerciseDay", "Session", "Vocabulary"],
            SqliteFile.Tables(database.Connection));
    }

    [Theory]
    [InlineData("Category", "Id,IsCollapsed,IsCombined,Name")]
    [InlineData("Vocabulary", "CategoryId,FileId,Id,IsArchived,IsCombined,IsMissing,Modified,Name,Notes,Path,ReadFailed,Size")]
    [InlineData("Exercise", "ExerciseType,Id,IsRemoved,Metadata,Original,Position,Recording,SpokenSide,Tip,Translation,VocabularyId")]
    [InlineData("CombinedExercise", "ExerciseId,Position,VocabularyId")]
    [InlineData("ExerciseDay", "Correct,Date,ExerciseId,Wrong")]
    [InlineData("Session", "ExerciseType,Id,PracticeSeconds,SavedAt,VocabularyId")]
    public void Open_NewAppFolder_CreatesTableWithModelColumns(string table, string columns)
    {
        using var database = OpenDatabase();

        Assert.Equal(columns.Split(','), SqliteFile.Columns(database.Connection, table));
    }

    [Fact]
    public void Open_ExistingDatabase_KeepsRows()
    {
        using (var first = OpenDatabase())
        {
            SqliteFile.Execute(first.Connection, "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ('Français', 0, 0)");
        }

        using var second = OpenDatabase();

        Assert.Equal(["Français"], SqliteFile.Strings(second.Connection, "SELECT Name FROM Category"));
    }

    [Fact]
    public void Open_ExistingDatabase_KeepsUserVersion()
    {
        OpenDatabase().Dispose();

        using var database = OpenDatabase();

        Assert.Equal(DatabaseSchema.Migrations.Count, SqliteFile.UserVersion(database.Connection));
    }

    [Theory]
    [InlineData("Category", "")]
    [InlineData("Vocabulary", "CategoryId")]
    [InlineData("Exercise", "")]
    [InlineData("CombinedExercise", "")]
    [InlineData("ExerciseDay", "")]
    [InlineData("Session", "VocabularyId")]
    public void Open_NewAppFolder_CreatesTableWithModelNullableColumns(string table, string nullableColumns)
    {
        using var database = OpenDatabase();

        Assert.Equal(
            nullableColumns.Split(',', StringSplitOptions.RemoveEmptyEntries),
            SqliteFile.NullableColumns(database.Connection, table));
    }

    [Fact]
    public void Open_NewAppFolder_SetsBusyTimeoutTo5000Milliseconds()
    {
        using var database = OpenDatabase();

        Assert.Equal(5000, SqliteFile.Scalar(database.Connection, "PRAGMA busy_timeout"));
    }

    [Fact]
    public void Open_NewAppFolder_SetsCommandTimeoutTo5Seconds()
    {
        using var database = OpenDatabase();

        Assert.Equal(5, database.Connection.DefaultTimeout);
    }

    [Fact]
    public void Open_FailingMigration_ReturnsOpened()
    {
        CreateDatabaseWithCategoryTable();

        var result = SmartDatabase.Open(_folder.Path, Clock);

        using var database = Assert.IsType<DatabaseOpen.Opened>(result).Database;
    }

    [Fact]
    public void Open_FailingMigration_KeepsUserVersion0()
    {
        CreateDatabaseWithCategoryTable();

        using var database = OpenDatabase();

        Assert.Equal(0, SqliteFile.UserVersion(database.Connection));
    }

    [Fact]
    public void Open_DatabaseOfNewerSchema_ReturnsNewerSchema()
    {
        CreateDatabaseOfVersion(DatabaseSchema.Migrations.Count + 1);

        var result = SmartDatabase.Open(_folder.Path, Clock);

        Assert.IsType<DatabaseOpen.NewerSchema>(result);
    }

    [Fact]
    public void Open_DatabaseOfNewerSchema_LeavesFileUnchanged()
    {
        CreateDatabaseOfVersion(DatabaseSchema.Migrations.Count + 1);
        var before = File.ReadAllBytes(DatabasePath);

        SmartDatabase.Open(_folder.Path, Clock);

        Assert.Equal(before, File.ReadAllBytes(DatabasePath));
    }

    [Fact]
    public void Open_TextDatabase_RenamesItToCorruptedWithLocalTime()
    {
        CreateTextDatabase();

        OpenDatabase().Dispose();

        Assert.Equal(TextBytes, File.ReadAllBytes(Path.Combine(DataFolder, CorruptedName)));
    }

    [Fact]
    public void Open_TextDatabaseNearMidnight_NamesCorruptedFileWithLocalDateAndTime()
    {
        CreateTextDatabase();
        var clock = new FixedTimeProvider(
            new DateTimeOffset(2026, 3, 4, 22, 5, 7, TimeSpan.Zero),
            TimeZoneInfo.CreateCustomTimeZone("vocabdrill-test", TimeSpan.FromHours(11), "vocabdrill-test", "vocabdrill-test"));

        Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, clock)).Database.Dispose();

        Assert.True(File.Exists(Path.Combine(DataFolder, "vocabdrill.corrupted-2026-03-05-090507.db")));
    }

    [Fact]
    public void Open_TextDatabaseWithoutBackups_ReturnsOpened()
    {
        CreateTextDatabase();

        var result = SmartDatabase.Open(_folder.Path, Clock);

        using var database = Assert.IsType<DatabaseOpen.Opened>(result).Database;
    }

    [Fact]
    public void Open_TextDatabaseWithoutBackups_StartsEmptyDatabaseWithSmartTables()
    {
        CreateTextDatabase();

        using var database = OpenDatabase();

        Assert.Equal(
            ["Category", "CombinedExercise", "Exercise", "ExerciseDay", "Session", "Vocabulary"],
            SqliteFile.Tables(database.Connection));
    }

    [Fact]
    public void Open_TextDatabaseWithoutBackups_WritesEmptyDatabaseFile()
    {
        CreateTextDatabase();

        OpenDatabase().Dispose();

        using var connection = SqliteFile.Open(DatabasePath);
        Assert.Equal(0, SqliteFile.Scalar(connection, "SELECT count(*) FROM Category"));
    }

    [Fact]
    public void Open_DatabaseFailingQuickCheck_RenamesItToCorrupted()
    {
        _folder.CreateFolder(".vocabdrill");
        SqliteFile.CreateFailingQuickCheck(DatabasePath);
        var before = File.ReadAllBytes(DatabasePath);

        OpenDatabase().Dispose();

        Assert.Equal(before, File.ReadAllBytes(Path.Combine(DataFolder, CorruptedName)));
    }

    [Fact]
    public void Open_DatabaseFailingQuickCheckWithoutBackups_StartsEmptyDatabaseWithSmartTables()
    {
        _folder.CreateFolder(".vocabdrill");
        SqliteFile.CreateFailingQuickCheck(DatabasePath);

        using var database = OpenDatabase();

        Assert.Equal(SmartTables, SqliteFile.Tables(database.Connection));
    }

    [Fact]
    public void Open_TextDatabaseWithValidBackup_RestoresRowsOfBackup()
    {
        CreateTextDatabase();
        CreateWordBackup("vocabdrill-2026-12-20.db", "summer", "été");

        using var database = OpenDatabase();

        Assert.Equal(["summer"], SqliteFile.Strings(database.Connection, "SELECT Original FROM Word"));
    }

    [Fact]
    public void Open_TextDatabaseWithValidBackup_MigratesRestoredDatabase()
    {
        CreateTextDatabase();
        CreateWordBackup("vocabdrill-2026-12-20.db", "summer", "été");

        using var database = OpenDatabase();

        Assert.Equal(DatabaseSchema.Migrations.Count, SqliteFile.UserVersion(database.Connection));
    }

    [Fact]
    public void Open_TextDatabaseWithValidBackup_LeavesBackupFileUnchanged()
    {
        CreateTextDatabase();
        var backup = CreateWordBackup("vocabdrill-2026-12-20.db", "summer", "été");
        var before = File.ReadAllBytes(backup);

        OpenDatabase().Dispose();

        Assert.Equal(before, File.ReadAllBytes(backup));
    }

    [Fact]
    public void Open_TextDatabaseWithTwoValidBackups_RestoresNewestBackup()
    {
        CreateTextDatabase();
        CreateWordBackup("vocabdrill-2026-12-21.db", "summer", "été");
        CreateWordBackup("vocabdrill-2026-12-20.db", "cat", "chat");

        using var database = OpenDatabase();

        Assert.Equal(["summer"], SqliteFile.Strings(database.Connection, "SELECT Original FROM Word"));
    }

    [Fact]
    public void Open_TextDatabaseWithInvalidNewestBackup_RestoresNewestValidBackup()
    {
        CreateTextDatabase();
        CreateTextBackup("vocabdrill-2026-12-22.db");
        CreateWordBackup("vocabdrill-2026-12-21.db", "summer", "été");
        CreateWordBackup("vocabdrill-2026-12-20.db", "cat", "chat");

        using var database = OpenDatabase();

        Assert.Equal(["summer"], SqliteFile.Strings(database.Connection, "SELECT Original FROM Word"));
    }

    [Fact]
    public void Open_TextDatabaseWithBackupFailingQuickCheck_SkipsThatBackup()
    {
        CreateTextDatabase();
        Directory.CreateDirectory(BackupsFolder);
        SqliteFile.CreateFailingQuickCheck(Path.Combine(BackupsFolder, "vocabdrill-2026-12-22.db"));
        CreateWordBackup("vocabdrill-2026-12-21.db", "cat", "chat");

        using var database = OpenDatabase();

        Assert.Equal(["cat"], SqliteFile.Strings(database.Connection, "SELECT Original FROM Word"));
    }

    [Fact]
    public void Open_TextDatabaseWithOnlyInvalidBackups_StartsEmptyDatabaseWithSmartTables()
    {
        CreateTextDatabase();
        CreateTextBackup("vocabdrill-2026-12-22.db");
        CreateTextBackup("vocabdrill-2026-12-21.db");

        using var database = OpenDatabase();

        Assert.Equal(
            ["Category", "CombinedExercise", "Exercise", "ExerciseDay", "Session", "Vocabulary"],
            SqliteFile.Tables(database.Connection));
    }

    [Fact]
    public void Open_TextDatabase_CopiesNoTextBytesToBackups()
    {
        CreateTextDatabase();

        OpenDatabase().Dispose();

        Assert.DoesNotContain(
            BackupFiles(),
            path => File.ReadAllBytes(path).SequenceEqual(TextBytes));
    }

    [Fact]
    public void Open_ExistingValidDatabase_WritesTodaysBackup()
    {
        CreateWordDatabase();

        OpenDatabase().Dispose();

        Assert.True(File.Exists(Path.Combine(BackupsFolder, TodaysBackup)));
    }

    [Fact]
    public void Open_ExistingValidDatabase_BackupHasRowsOfDatabase()
    {
        CreateWordDatabase();

        OpenDatabase().Dispose();

        using var backup = SqliteFile.Open(Path.Combine(BackupsFolder, TodaysBackup));
        Assert.Equal(["été"], SqliteFile.Strings(backup, "SELECT Translation FROM Word"));
    }

    [Fact]
    public void Open_ExistingValidDatabase_BackupPassesQuickCheck()
    {
        CreateWordDatabase();

        OpenDatabase().Dispose();

        using var backup = SqliteFile.Open(Path.Combine(BackupsFolder, TodaysBackup));
        Assert.Equal(["ok"], SqliteFile.Strings(backup, "PRAGMA quick_check"));
    }

    [Fact]
    public void Open_SecondTimeOnSameDay_LeavesTodaysBackupUnchanged()
    {
        CreateWordDatabase();
        OpenDatabase().Dispose();
        var backup = Path.Combine(BackupsFolder, TodaysBackup);
        var before = File.ReadAllBytes(backup);
        using (var connection = SqliteFile.Open(DatabasePath))
        {
            SqliteFile.Execute(connection, "INSERT INTO Word VALUES ('cat', 'chat')");
        }

        OpenDatabase().Dispose();

        Assert.Equal(before, File.ReadAllBytes(backup));
    }

    [Fact]
    public void Open_SecondTimeOnSameDay_WritesNoOtherBackup()
    {
        CreateWordDatabase();
        OpenDatabase().Dispose();

        OpenDatabase().Dispose();

        Assert.Equal([TodaysBackup], BackupFiles().Select(Path.GetFileName));
    }

    [Fact]
    public void Open_ExistingValidDatabaseWithBackupOfAnotherDay_WritesTodaysBackup()
    {
        CreateWordDatabase();
        CreateWordBackup("vocabdrill-2026-12-22.db", "cat", "chat");

        OpenDatabase().Dispose();

        Assert.Equal(
            ["vocabdrill-2026-12-22.db", TodaysBackup],
            BackupFiles().Select(Path.GetFileName));
    }

    [Fact]
    public void Open_NewAppFolder_WritesNoTodaysBackup()
    {
        OpenDatabase().Dispose();

        Assert.False(File.Exists(Path.Combine(BackupsFolder, TodaysBackup)));
    }

    [Fact]
    public void Open_ValidDatabaseWithFiveOlderBackups_DeletesOldestBackup()
    {
        CreateWordDatabase();
        CreateWordBackup("vocabdrill-2026-12-19.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-15.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-18.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-16.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-17.db", "cat", "chat");

        OpenDatabase().Dispose();

        Assert.Equal(
            ["vocabdrill-2026-12-16.db", "vocabdrill-2026-12-17.db", "vocabdrill-2026-12-18.db", "vocabdrill-2026-12-19.db", TodaysBackup],
            BackupFiles().Select(Path.GetFileName));
    }

    [Fact]
    public void Open_ValidDatabaseWithFourOlderBackups_KeepsAllBackups()
    {
        CreateWordDatabase();
        CreateWordBackup("vocabdrill-2026-12-19.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-18.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-17.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-16.db", "cat", "chat");

        OpenDatabase().Dispose();

        Assert.Equal(
            ["vocabdrill-2026-12-16.db", "vocabdrill-2026-12-17.db", "vocabdrill-2026-12-18.db", "vocabdrill-2026-12-19.db", TodaysBackup],
            BackupFiles().Select(Path.GetFileName));
    }

    [Fact]
    public void Open_ValidDatabaseWithFiveOlderBackups_KeepsUnrelatedFileInBackups()
    {
        CreateWordDatabase();
        CreateWordBackup("vocabdrill-2026-12-19.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-18.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-17.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-16.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-15.db", "cat", "chat");
        var notes = Path.Combine(BackupsFolder, "notes.txt");
        File.WriteAllText(notes, "été");

        OpenDatabase().Dispose();

        Assert.Equal(
            ["notes.txt", "vocabdrill-2026-12-16.db", "vocabdrill-2026-12-17.db", "vocabdrill-2026-12-18.db", "vocabdrill-2026-12-19.db", TodaysBackup],
            Directory.GetFiles(BackupsFolder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Open_DataFolderIsFile_ReturnsOpened()
    {
        _folder.CreateFile("summer", ".vocabdrill");

        var result = SmartDatabase.Open(_folder.Path, Clock);

        using var database = Assert.IsType<DatabaseOpen.Opened>(result).Database;
    }

    [Fact]
    public void Open_DataFolderIsFile_OpensInMemoryDatabaseWithSmartTables()
    {
        _folder.CreateFile("summer", ".vocabdrill");

        using var database = OpenDatabase();

        Assert.Equal(
            ["Category", "CombinedExercise", "Exercise", "ExerciseDay", "Session", "Vocabulary"],
            SqliteFile.Tables(database.Connection));
    }

    [Fact]
    public void Open_DataFolderIsFile_OpensDatabaseThatKeepsRowsForRun()
    {
        _folder.CreateFile("summer", ".vocabdrill");
        using var database = OpenDatabase();

        SqliteFile.Execute(database.Connection, "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ('Français', 0, 0)");

        Assert.Equal(["Français"], SqliteFile.Strings(database.Connection, "SELECT Name FROM Category"));
    }

    [Fact]
    public void Open_DataFolderIsFile_LeavesAppFolderUnchanged()
    {
        var file = _folder.CreateFile("summer", ".vocabdrill");

        using var database = OpenDatabase();

        Assert.Equal([file], Directory.GetFileSystemEntries(_folder.Path));
        Assert.Equal("summer", File.ReadAllText(file));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Open_ReadOnlyDataFolder_OpensInMemoryDatabaseWithSmartTables()
    {
        _folder.MakeFolderReadOnly(_folder.CreateFolder(".vocabdrill"));

        using var database = OpenDatabase();

        Assert.Equal(
            ["Category", "CombinedExercise", "Exercise", "ExerciseDay", "Session", "Vocabulary"],
            SqliteFile.Tables(database.Connection));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Open_ReadOnlyDataFolder_CreatesNothingInDataFolder()
    {
        _folder.MakeFolderReadOnly(_folder.CreateFolder(".vocabdrill"));

        using var database = OpenDatabase();

        Assert.Empty(Directory.GetFileSystemEntries(DataFolder));
    }

    [Fact]
    public void Open_DatabaseLockedByAnotherConnection_LeavesFileUntouched()
    {
        CreateWordDatabase();
        var before = File.ReadAllBytes(DatabasePath);

        using (LockDatabase())
        {
            OpenDatabase().Dispose();
        }

        Assert.Empty(CorruptedFiles());
        Assert.Equal(before, File.ReadAllBytes(DatabasePath));
    }

    [Fact]
    public void Open_DatabaseLockedByAnotherConnection_KeepsRowsOnlyInMemory()
    {
        CreateWordDatabase();
        var before = File.ReadAllBytes(DatabasePath);

        using (LockDatabase())
        {
            using var database = OpenDatabase();
            Assert.Equal(SmartTables, SqliteFile.Tables(database.Connection));
            SqliteFile.Execute(database.Connection, InsertCategory);
        }

        Assert.Equal(before, File.ReadAllBytes(DatabasePath));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Open_UnreadableDatabase_DoesNotRenameIt()
    {
        CreateWordDatabase();
        File.SetUnixFileMode(DatabasePath, UnixFileMode.None);

        using var database = OpenDatabase();

        Assert.Empty(CorruptedFiles());
        Assert.True(File.Exists(DatabasePath));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Open_UnreadableDatabase_LeavesBytesUnchanged()
    {
        CreateWordDatabase();
        var before = File.ReadAllBytes(DatabasePath);
        File.SetUnixFileMode(DatabasePath, UnixFileMode.None);

        OpenDatabase().Dispose();

        File.SetUnixFileMode(DatabasePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        Assert.Equal(before, File.ReadAllBytes(DatabasePath));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Open_UnreadableDatabase_OpensDatabaseWithSmartTables()
    {
        CreateWordDatabase();
        File.SetUnixFileMode(DatabasePath, UnixFileMode.None);

        using var database = OpenDatabase();

        Assert.Equal(SmartTables, SqliteFile.Tables(database.Connection));
    }

    [Fact]
    public void Open_BackupsIsFile_KeepsRowsInDatabaseFile()
    {
        CreateWordDatabase();
        File.WriteAllBytes(BackupsFolder, TextBytes);

        using (var database = OpenDatabase())
        {
            SqliteFile.Execute(database.Connection, InsertCategory);
        }

        using var connection = SqliteFile.Open(DatabasePath);
        Assert.Equal(["Français"], SqliteFile.Strings(connection, "SELECT Name FROM Category"));
    }

    [Fact]
    public void Open_BackupsIsFile_LeavesBackupsFileUnchanged()
    {
        CreateWordDatabase();
        File.WriteAllBytes(BackupsFolder, TextBytes);

        OpenDatabase().Dispose();

        Assert.Equal(TextBytes, File.ReadAllBytes(BackupsFolder));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Open_ReadOnlyBackupsFolder_KeepsRowsInDatabaseFile()
    {
        CreateWordDatabase();
        _folder.MakeFolderReadOnly(Directory.CreateDirectory(BackupsFolder).FullName);

        using (var database = OpenDatabase())
        {
            SqliteFile.Execute(database.Connection, InsertCategory);
        }

        using var connection = SqliteFile.Open(DatabasePath);
        Assert.Equal(["Français"], SqliteFile.Strings(connection, "SELECT Name FROM Category"));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Open_ReadOnlyBackupsFolder_LeavesBackupsFolderEmpty()
    {
        CreateWordDatabase();
        _folder.MakeFolderReadOnly(Directory.CreateDirectory(BackupsFolder).FullName);

        OpenDatabase().Dispose();

        Assert.Empty(Directory.GetFileSystemEntries(BackupsFolder));
    }

    [Fact]
    public void Open_TemporaryBackupNameTakenByFolder_WritesNoTodaysBackup()
    {
        CreateWordDatabase();
        Directory.CreateDirectory(Path.Combine(BackupsFolder, TodaysTemporaryBackup));

        OpenDatabase().Dispose();

        Assert.False(File.Exists(Path.Combine(BackupsFolder, TodaysBackup)));
    }

    [Fact]
    public void Open_TemporaryBackupNameTakenByFolder_KeepsRowsInDatabaseFile()
    {
        CreateWordDatabase();
        Directory.CreateDirectory(Path.Combine(BackupsFolder, TodaysTemporaryBackup));

        using (var database = OpenDatabase())
        {
            SqliteFile.Execute(database.Connection, InsertCategory);
        }

        using var connection = SqliteFile.Open(DatabasePath);
        Assert.Equal(["Français"], SqliteFile.Strings(connection, "SELECT Name FROM Category"));
    }

    [Fact]
    public void Open_TextDatabaseWithOnlyLeftoverTemporaryBackup_StartsEmptyDatabaseWithSmartTables()
    {
        CreateTextDatabase();
        CreateWordBackup("vocabdrill-2026-12-22.db.tmp", "summer", "été");

        using var database = OpenDatabase();

        Assert.Equal(SmartTables, SqliteFile.Tables(database.Connection));
    }

    [Fact]
    public void Open_ValidDatabaseWithFiveOlderBackupsAndLeftoverTemporaryBackup_KeepsFourNewestBackups()
    {
        CreateWordDatabase();
        CreateWordBackup("vocabdrill-2026-12-19.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-18.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-17.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-16.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-15.db", "cat", "chat");
        CreateWordBackup("vocabdrill-2026-12-22.db.tmp", "summer", "été");

        OpenDatabase().Dispose();

        Assert.Equal(
            ["vocabdrill-2026-12-16.db", "vocabdrill-2026-12-17.db", "vocabdrill-2026-12-18.db", "vocabdrill-2026-12-19.db", TodaysBackup],
            BackupFiles().Select(Path.GetFileName));
    }

    [Fact]
    public void Open_ValidDatabaseNearMidnight_NamesBackupWithLocalDate()
    {
        CreateWordDatabase();
        var clock = new FixedTimeProvider(
            new DateTimeOffset(2026, 3, 4, 22, 5, 7, TimeSpan.Zero),
            TimeZoneInfo.CreateCustomTimeZone("vocabdrill-test", TimeSpan.FromHours(11), "vocabdrill-test", "vocabdrill-test"));

        Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, clock)).Database.Dispose();

        Assert.Equal(["vocabdrill-2026-03-05.db"], BackupFiles().Select(Path.GetFileName));
    }

    [Fact]
    public void Open_TextDatabaseWithJournalFilesAndValidBackup_LeavesNoJournalFileBesideRestoredDatabase()
    {
        CreateTextDatabase();
        CreateJournalFiles();
        CreateWordBackup("vocabdrill-2026-12-20.db", "summer", "été");

        OpenDatabase().Dispose();

        Assert.Equal(
            ["vocabdrill.db"],
            Directory.GetFiles(DataFolder, "vocabdrill.db*").Select(Path.GetFileName));
    }

    private SmartDatabase OpenDatabase() =>
        Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, Clock)).Database;

    private void CreateDatabaseWithCategoryTable()
    {
        _folder.CreateFolder(".vocabdrill");
        using var connection = SqliteFile.Open(DatabasePath);
        SqliteFile.Execute(connection, "CREATE TABLE Category (Name TEXT)");
        SqliteFile.Execute(connection, "INSERT INTO Category VALUES ('Français')");
    }

    private void CreateDatabaseOfVersion(int version)
    {
        _folder.CreateFolder(".vocabdrill");
        using var connection = SqliteFile.Open(DatabasePath);
        SqliteFile.Execute(connection, WordTable.Create);
        SqliteFile.Execute(connection, WordTable.InsertSummer);
        SqliteFile.SetUserVersion(connection, version);
    }

    private void CreateTextDatabase()
    {
        _folder.CreateFolder(".vocabdrill");
        File.WriteAllBytes(DatabasePath, TextBytes);
    }

    private void CreateWordDatabase()
    {
        _folder.CreateFolder(".vocabdrill");
        using var connection = SqliteFile.Open(DatabasePath);
        SqliteFile.Execute(connection, WordTable.Create);
        SqliteFile.Execute(connection, WordTable.InsertSummer);
    }

    private string CreateWordBackup(string name, string original, string translation)
    {
        Directory.CreateDirectory(BackupsFolder);
        var path = Path.Combine(BackupsFolder, name);
        using var connection = SqliteFile.Open(path);
        SqliteFile.Execute(connection, WordTable.Create);
        SqliteFile.Execute(connection, $"INSERT INTO Word VALUES ('{original}', '{translation}')");
        return path;
    }

    private void CreateTextBackup(string name)
    {
        Directory.CreateDirectory(BackupsFolder);
        File.WriteAllBytes(Path.Combine(BackupsFolder, name), TextBytes);
    }

    private SqliteConnection LockDatabase()
    {
        var connection = SqliteFile.Open(DatabasePath);
        SqliteFile.Execute(connection, "BEGIN EXCLUSIVE");
        SqliteFile.Execute(connection, "INSERT INTO Word VALUES ('cat', 'chat')");
        return connection;
    }

    private void CreateJournalFiles()
    {
        foreach (var suffix in new[] { "-journal", "-wal", "-shm" })
        {
            File.WriteAllBytes(DatabasePath + suffix, JournalBytes(suffix));
        }
    }

    private static byte[] JournalBytes(string suffix) => Encoding.UTF8.GetBytes($"summer{suffix}\tété\n");

    private string[] CorruptedFiles() => Directory.GetFiles(DataFolder, "vocabdrill.corrupted-*");

    private IEnumerable<string> BackupFiles() =>
        Directory.Exists(BackupsFolder)
            ? Directory.GetFiles(BackupsFolder, "vocabdrill-*.db").Order(StringComparer.Ordinal)
            : [];
}
