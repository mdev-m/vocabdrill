using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class SelectionPoolRows(SqliteConnection connection)
{
    internal IReadOnlyList<SelectionCandidate> Load(string exerciseType)
    {
        _ = connection;
        _ = exerciseType;
        throw new NotImplementedException();
    }
}

internal sealed record SelectionCandidate(PracticeItem Item, double SuccessRate, int Attempts, DateOnly? LastPracticed);
