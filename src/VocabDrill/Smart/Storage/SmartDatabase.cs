using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SmartDatabase : IDisposable
{
    private const string DatabaseFileName = "vocabdrill.db";
    private const string BusyTimeout = "PRAGMA busy_timeout = 5000";

    private SmartDatabase(SqliteConnection connection)
    {
        Connection = connection;
    }

    internal SqliteConnection Connection { get; }

    internal static DatabaseOpen Open(string appFolder)
    {
        var dataFolder = Directory.CreateDirectory(Path.Combine(appFolder, AppPaths.DataFolder));
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(dataFolder.FullName, DatabaseFileName),
            Pooling = false,
            DefaultTimeout = 5,
        }.ToString();
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = BusyTimeout;
            command.ExecuteNonQuery();
        }

        if (DatabaseSchema.Migrate(connection, DatabaseSchema.Migrations) == MigrationResult.NewerSchema)
        {
            connection.Dispose();
            return new DatabaseOpen.NewerSchema();
        }

        return new DatabaseOpen.Opened(new SmartDatabase(connection));
    }

    public void Dispose() => Connection.Dispose();
}
