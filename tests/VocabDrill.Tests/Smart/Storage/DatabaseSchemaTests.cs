using Microsoft.Data.Sqlite;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class DatabaseSchemaTests : IDisposable
{
    private const string CreateWord = "CREATE TABLE Word (Original TEXT, Translation TEXT)";
    private const string InsertSummer = "INSERT INTO Word VALUES ('summer', 'été')";
    private const string InsertIntoMissingTable = "INSERT INTO Missing VALUES ('cat', 'chat')";

    private readonly TemporaryFolder _folder = new();
    private readonly SqliteConnection _connection;

    public DatabaseSchemaTests()
    {
        _connection = SqliteFile.Open(Path.Combine(_folder.Path, "vocabdrill.db"));
    }

    public void Dispose()
    {
        _connection.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void Migrate_EmptyDatabase_ReturnsMigrated()
    {
        var result = DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Equal(MigrationResult.Migrated, result);
    }

    [Fact]
    public void Migrate_EmptyDatabase_SetsUserVersionToNumberOfMigrations()
    {
        DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Equal(2, SqliteFile.UserVersion(_connection));
    }

    [Fact]
    public void Migrate_EmptyDatabase_RunsMigrationsInOrder()
    {
        DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Equal(["été"], SqliteFile.Strings(_connection, "SELECT Translation FROM Word"));
    }

    [Fact]
    public void Migrate_DatabaseOfVersion1_RunsOnlySecondMigration()
    {
        SqliteFile.Execute(_connection, CreateWord);
        SqliteFile.Execute(_connection, "PRAGMA user_version = 1");

        var result = DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Equal(MigrationResult.Migrated, result);
        Assert.Equal(["summer"], SqliteFile.Strings(_connection, "SELECT Original FROM Word"));
    }

    [Fact]
    public void Migrate_DatabaseOfVersion1_SetsUserVersionTo2()
    {
        SqliteFile.Execute(_connection, CreateWord);
        SqliteFile.Execute(_connection, "PRAGMA user_version = 1");

        DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Equal(2, SqliteFile.UserVersion(_connection));
    }

    [Fact]
    public void Migrate_CurrentDatabase_RunsNoMigration()
    {
        SqliteFile.Execute(_connection, CreateWord);
        SqliteFile.Execute(_connection, InsertSummer);
        SqliteFile.Execute(_connection, "PRAGMA user_version = 2");

        var result = DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Equal(MigrationResult.Migrated, result);
        Assert.Equal(1, SqliteFile.Scalar(_connection, "SELECT COUNT(*) FROM Word"));
    }

    [Fact]
    public void Migrate_FailingMigration_ReturnsFailed()
    {
        var result = DatabaseSchema.Migrate(_connection, [CreateWord, InsertIntoMissingTable]);

        Assert.Equal(MigrationResult.Failed, result);
    }

    [Fact]
    public void Migrate_FailingMigration_KeepsUserVersion()
    {
        DatabaseSchema.Migrate(_connection, [CreateWord, InsertIntoMissingTable]);

        Assert.Equal(0, SqliteFile.UserVersion(_connection));
    }

    [Fact]
    public void Migrate_FailingMigration_RollsBackEarlierMigrations()
    {
        DatabaseSchema.Migrate(_connection, [CreateWord, InsertIntoMissingTable]);

        Assert.Empty(SqliteFile.Tables(_connection));
    }

    [Fact]
    public void Migrate_DatabaseOfNewerVersion_ReturnsNewerSchema()
    {
        SqliteFile.Execute(_connection, "PRAGMA user_version = 3");

        var result = DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Equal(MigrationResult.NewerSchema, result);
    }

    [Fact]
    public void Migrate_DatabaseOfNewerVersion_RunsNoMigration()
    {
        SqliteFile.Execute(_connection, "PRAGMA user_version = 3");

        DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Empty(SqliteFile.Tables(_connection));
        Assert.Equal(3, SqliteFile.UserVersion(_connection));
    }

    [Fact]
    public void Migrate_DatabaseOfNegativeVersion_ReturnsFailed()
    {
        SqliteFile.Execute(_connection, "PRAGMA user_version = -1");

        var result = DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Equal(MigrationResult.Failed, result);
    }

    [Fact]
    public void Migrate_DatabaseOfNegativeVersion_RunsNoMigration()
    {
        SqliteFile.Execute(_connection, "PRAGMA user_version = -1");

        DatabaseSchema.Migrate(_connection, [CreateWord, InsertSummer]);

        Assert.Empty(SqliteFile.Tables(_connection));
        Assert.Equal(-1, SqliteFile.UserVersion(_connection));
    }
}
