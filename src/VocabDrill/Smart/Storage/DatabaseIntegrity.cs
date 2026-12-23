using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class DatabaseIntegrity
{
    private const string QuickCheck = "PRAGMA quick_check";
    private const string QuickCheckPassed = "ok";
    private const int NotADatabase = 26;
    private const int Corrupt = 11;

    internal static DatabaseCheck Check(string path)
    {
        try
        {
            using var connection = SqliteConnections.Open(path);
            return SqliteCommands.Scalar(connection, QuickCheck) as string == QuickCheckPassed ? DatabaseCheck.Valid : DatabaseCheck.Invalid;
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode is NotADatabase or Corrupt)
        {
            return DatabaseCheck.Invalid;
        }
        catch (Exception exception) when (exception is SqliteException or IOException or UnauthorizedAccessException)
        {
            return DatabaseCheck.Unavailable;
        }
    }
}
