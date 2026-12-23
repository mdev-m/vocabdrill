using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SmartDatabase : IDisposable
{
    private const string BackupsFolder = "backups";
    private const string InMemory = ":memory:";

    private SmartDatabase(SqliteConnection connection)
    {
        Connection = connection;
    }

    internal SqliteConnection Connection { get; }

    internal static DatabaseOpen Open(string appFolder, TimeProvider timeProvider)
    {
        var connection = OpenFile(appFolder, timeProvider) ?? SqliteConnections.Open(InMemory);

        if (DatabaseSchema.Migrate(connection, DatabaseSchema.Migrations) == MigrationResult.NewerSchema)
        {
            connection.Dispose();
            return new DatabaseOpen.NewerSchema();
        }

        return new DatabaseOpen.Opened(new SmartDatabase(connection));
    }

    public void Dispose() => Connection.Dispose();

    private static SqliteConnection? OpenFile(string appFolder, TimeProvider timeProvider)
    {
        try
        {
            var dataFolder = Directory.CreateDirectory(Path.Combine(appFolder, AppPaths.DataFolder)).FullName;
            var path = Path.Combine(dataFolder, DatabaseFileNames.Database);
            var backupsFolder = Path.Combine(dataFolder, BackupsFolder);

            switch (CheckExisting(path))
            {
                case DatabaseCheck.Unavailable:
                    return null;
                case DatabaseCheck.Invalid:
                    Recover(path, backupsFolder, timeProvider);
                    break;
            }

            if (File.Exists(path))
            {
                BackUp(path, backupsFolder, timeProvider);
            }

            return SqliteConnections.Open(path);
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
            return null;
        }
    }

    private static DatabaseCheck CheckExisting(string path) =>
        File.Exists(path) ? DatabaseIntegrity.Check(path) : DatabaseCheck.Valid;

    private static void Recover(string path, string backupsFolder, TimeProvider timeProvider)
    {
        var corrupted = Path.Combine(Path.GetDirectoryName(path)!, DatabaseFileNames.Corrupted(timeProvider.GetLocalNow()));
        File.Move(path, corrupted);
        var backup = DatabaseBackups.NewestFirst(backupsFolder)
            .FirstOrDefault(candidate => DatabaseIntegrity.Check(candidate) == DatabaseCheck.Valid);
        if (backup is not null)
        {
            File.Copy(backup, path);
        }
    }

    private static void BackUp(string path, string backupsFolder, TimeProvider timeProvider)
    {
        try
        {
            DatabaseBackups.Write(path, backupsFolder, DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime));
        }
        catch (Exception exception) when (IsStorageFailure(exception))
        {
        }
    }

    private static bool IsStorageFailure(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or SqliteException;
}
