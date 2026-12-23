using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class DatabaseWrites
{
    internal static void SkipOnFailure(Action write) =>
        SkipOnFailure(
            () =>
            {
                write();
                return true;
            },
            false);

    internal static T SkipOnFailure<T>(Func<T> write, T fallback)
    {
        try
        {
            return write();
        }
        catch (SqliteException)
        {
            return fallback;
        }
    }
}
