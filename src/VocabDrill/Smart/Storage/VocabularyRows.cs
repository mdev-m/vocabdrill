using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class VocabularyRows(SqliteConnection connection, SqliteTransaction transaction)
{
    private const string SelectByFileId = "SELECT Id FROM Vocabulary WHERE FileId = $fileId";
    private const string Insert = """
        INSERT INTO Vocabulary (FileId, Name, CategoryId, Notes, IsCombined, IsArchived, IsMissing, Path, Size, Modified, ReadFailed)
        VALUES ($fileId, $name, $categoryId, '', 0, $isArchived, 0, $path, 0, 0, 0)
        RETURNING Id
        """;
    private const string UpdateLocation = """
        UPDATE Vocabulary SET Name = $name, Path = $path, IsArchived = $isArchived, IsMissing = 0 WHERE Id = $id
        """;
    private const string UpdateCategory = "UPDATE Vocabulary SET CategoryId = $categoryId WHERE Id = $id";
    private const string UpdateNotes = "UPDATE Vocabulary SET Notes = $notes WHERE Id = $id";
    private const string MarkSyncedMissing = "UPDATE Vocabulary SET IsMissing = 1 WHERE IsCombined = 0";
    private const string MarkPathFound = "UPDATE Vocabulary SET IsMissing = 0 WHERE IsCombined = 0 AND Path = $path RETURNING FileId";

    internal long? FindByFileId(string fileId) =>
        SqliteCommands.ScalarInt64OrNull(connection, SelectByFileId, transaction, new SqliteParameter("$fileId", fileId));

    internal long Add(string fileId, SyncedFile file, long? categoryId) =>
        SqliteCommands.ScalarInt64(
            connection,
            Insert,
            transaction,
            new SqliteParameter("$fileId", fileId),
            new SqliteParameter("$name", file.Name),
            SqliteCommands.NullableParameter("$categoryId", categoryId),
            new SqliteParameter("$isArchived", file.IsArchived),
            new SqliteParameter("$path", file.Path));

    internal void Move(long id, SyncedFile file) =>
        SqliteCommands.Execute(
            connection,
            UpdateLocation,
            transaction,
            new SqliteParameter("$name", file.Name),
            new SqliteParameter("$path", file.Path),
            new SqliteParameter("$isArchived", file.IsArchived),
            new SqliteParameter("$id", id));

    internal void SetCategory(long id, long? categoryId) =>
        SqliteCommands.Execute(
            connection,
            UpdateCategory,
            transaction,
            SqliteCommands.NullableParameter("$categoryId", categoryId),
            new SqliteParameter("$id", id));

    internal void SetNotes(long id, string notes) =>
        SqliteCommands.Execute(
            connection,
            UpdateNotes,
            transaction,
            new SqliteParameter("$notes", notes),
            new SqliteParameter("$id", id));

    internal void MarkAllSyncedMissing() => SqliteCommands.Execute(connection, MarkSyncedMissing, transaction);

    internal string? MarkFoundAt(string path) =>
        SqliteCommands.Scalar(connection, MarkPathFound, transaction, new SqliteParameter("$path", path)) as string;
}
