using System.Globalization;
using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class CategoryRows(SqliteConnection connection, SqliteTransaction transaction)
{
    private const string SelectOrdinary = "SELECT Id, Name FROM Category WHERE IsCombined = 0 ORDER BY Id";
    private const string Rename = "UPDATE Category SET Name = $name WHERE Id = $id";
    private const string Insert = "INSERT INTO Category (Name, IsCombined, IsCollapsed) VALUES ($name, 0, 0) RETURNING Id";

    internal long? Resolve(string? name) => name is null ? null : FindOrCreate(name);

    private long FindOrCreate(string name)
    {
        var existing = SqliteCommands.Query(
                connection,
                SelectOrdinary,
                transaction,
                reader => (Id: reader.GetInt64(0), Name: reader.GetString(1)))
            .FirstOrDefault(category => TextComparison.Matches(category.Name, name));
        if (existing.Name is null)
        {
            return Convert.ToInt64(
                SqliteCommands.Scalar(connection, Insert, transaction, new SqliteParameter("$name", name)),
                CultureInfo.InvariantCulture);
        }

        if (!existing.Name.Equals(name, StringComparison.Ordinal))
        {
            SqliteCommands.Execute(
                connection,
                Rename,
                transaction,
                new SqliteParameter("$name", name),
                new SqliteParameter("$id", existing.Id));
        }

        return existing.Id;
    }
}
