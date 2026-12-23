using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class PracticeRows
{
    internal PracticeRows(SqliteConnection connection) => throw new NotImplementedException();

    internal PracticeContent Load(long vocabularyId) => throw new NotImplementedException();
}

internal sealed record PracticeContent(string Notes, IReadOnlyList<PracticeItem> Items);

internal sealed record PracticeItem(long Id, Exercise Exercise, SpokenSide SpokenSide);
