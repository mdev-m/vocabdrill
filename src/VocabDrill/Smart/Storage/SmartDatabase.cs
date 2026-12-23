using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SmartDatabase : IDisposable
{
    private const string DatabaseFileName = "vocabdrill.db";
    private const string BackupsFolder = "backups";
    private const string InMemory = ":memory:";

    private SmartDatabase(SqliteConnection connection)
    {
        Connection = connection;
    }

    internal SqliteConnection Connection { get; }

    internal static DatabaseOpen Open(string appFolder, TimeProvider timeProvider)
    {
        var connection = OpenFile(appFolder, timeProvider) ?? SqliteCommands.Open(InMemory);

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
            var path = Path.Combine(dataFolder, DatabaseFileName);
            var backupsFolder = Path.Combine(dataFolder, BackupsFolder);
            var check = File.Exists(path) ? SqliteCommands.Check(path) : DatabaseCheck.Valid;
            if (check == DatabaseCheck.Unavailable)
            {
                return null;
            }

            if (check == DatabaseCheck.Invalid)
            {
                Recover(path, backupsFolder, timeProvider);
            }

            if (File.Exists(path))
            {
                BackUp(path, backupsFolder, timeProvider);
            }

            return SqliteCommands.Open(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SqliteException)
        {
            return null;
        }
    }

    private static void Recover(string path, string backupsFolder, TimeProvider timeProvider)
    {
        var corruptedName = string.Create(
            CultureInfo.InvariantCulture,
            $"vocabdrill.corrupted-{timeProvider.GetLocalNow():yyyy-MM-dd-HHmmss}.db");
        File.Move(path, Path.Combine(Path.GetDirectoryName(path)!, corruptedName));
        var backup = DatabaseBackups.NewestFirst(backupsFolder)
            .FirstOrDefault(candidate => SqliteCommands.Check(candidate) == DatabaseCheck.Valid);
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
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SqliteException)
        {
        }
    }
}
