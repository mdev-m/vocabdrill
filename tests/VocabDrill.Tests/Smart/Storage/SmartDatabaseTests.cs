using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class SmartDatabaseTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private string DatabasePath => Path.Combine(_folder.Path, ".vocabdrill", "vocabdrill.db");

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

        var result = SmartDatabase.Open(_folder.Path);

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

        var result = SmartDatabase.Open(_folder.Path);

        Assert.IsType<DatabaseOpen.NewerSchema>(result);
    }

    [Fact]
    public void Open_DatabaseOfNewerSchema_LeavesFileUnchanged()
    {
        CreateDatabaseOfVersion(DatabaseSchema.Migrations.Count + 1);
        var before = File.ReadAllBytes(DatabasePath);

        SmartDatabase.Open(_folder.Path);

        Assert.Equal(before, File.ReadAllBytes(DatabasePath));
    }

    private SmartDatabase OpenDatabase() =>
        Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path)).Database;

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
        SqliteFile.Execute(connection, "CREATE TABLE Word (Original TEXT, Translation TEXT)");
        SqliteFile.Execute(connection, "INSERT INTO Word VALUES ('cat', 'chat')");
        SqliteFile.Execute(connection, $"PRAGMA user_version = {version}");
    }
}
