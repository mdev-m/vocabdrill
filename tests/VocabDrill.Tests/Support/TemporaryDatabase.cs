using Microsoft.Data.Sqlite;

namespace VocabDrill.Tests.Support;

internal sealed class TemporaryDatabase : IDisposable
{
    public TemporaryDatabase(TimeProvider clock)
    {
        Database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(Folder.Path, clock)).Database;
    }

    public TemporaryFolder Folder { get; } = new();

    public SmartDatabase Database { get; }

    public SqliteConnection Connection => Database.Connection;

    public void Dispose()
    {
        Database.Dispose();
        Folder.Dispose();
    }
}
