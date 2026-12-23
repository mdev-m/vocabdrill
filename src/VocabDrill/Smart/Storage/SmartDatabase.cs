using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SmartDatabase : IDisposable
{
    private SmartDatabase(SqliteConnection connection)
    {
        Connection = connection;
    }

    internal SqliteConnection Connection { get; }

    internal static DatabaseOpen Open(string appFolder) => throw new NotImplementedException();

    public void Dispose() => Connection.Dispose();
}
