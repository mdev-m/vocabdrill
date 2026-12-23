using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class CategoryRows(SqliteConnection connection, SqliteTransaction transaction)
{
    private const string SelectOrdinary = "SELECT Id, Name FROM Category WHERE IsCombined = 0 ORDER BY Id";
    private const string Rename = "UPDATE Category SET Name = $name WHERE Id = $id";
    private const string Insert = "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ($name, 0, 0) RETURNING Id";

    private List<CategoryRow>? _rows;

    private List<CategoryRow> Rows => _rows ??= SqliteCommands.Query(
        connection,
        SelectOrdinary,
        transaction,
        reader => new CategoryRow(reader.GetInt64(0), reader.GetString(1)));

    internal long? Resolve(string? name) => name is null ? null : FindOrCreate(name);

    private long FindOrCreate(string name)
    {
        var index = Rows.FindIndex(category => TextComparison.Matches(category.Name, name));
        if (index < 0)
        {
            var id = SqliteCommands.ScalarInt64(connection, Insert, transaction, new SqliteParameter("$name", name));
            Rows.Add(new CategoryRow(id, name));
            return id;
        }

        var existing = Rows[index];
        if (!existing.Name.Equals(name, StringComparison.Ordinal))
        {
            SqliteCommands.Execute(
                connection,
                Rename,
                transaction,
                new SqliteParameter("$name", name),
                new SqliteParameter("$id", existing.Id));
            Rows[index] = existing with { Name = name };
        }

        return existing.Id;
    }

    private sealed record CategoryRow(long Id, string Name);
}
