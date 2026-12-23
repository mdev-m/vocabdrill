using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal sealed class VocabularyRows(SqliteConnection connection, SqliteTransaction transaction)
{
    private const string SelectSynced = "SELECT FileId, Id, Path, Size, Modified, ReadFailed FROM Vocabulary WHERE FileId <> ''";
    private const string Insert = """
        INSERT INTO Vocabulary (FileId, Name, CategoryId, Notes, IsCombined, IsArchived, IsMissing, Path, Size, Modified, ReadFailed)
        VALUES ($fileId, $name, $categoryId, '', 0, $isArchived, 0, $path, 0, 0, 0)
        RETURNING Id
        """;
    private const string UpdateLocation = """
        UPDATE Vocabulary SET Name = $name, Path = $path, IsArchived = $isArchived, IsMissing = 0 WHERE Id = $id
        """;
    private const string UpdateCategory = "UPDATE Vocabulary SET CategoryId = $categoryId WHERE Id = $id";
    private const string UpdateContent =
        "UPDATE Vocabulary SET Notes = $notes, Size = $size, Modified = $modified, ReadFailed = 0 WHERE Id = $id";
    private const string UpdateReadFailed = "UPDATE Vocabulary SET ReadFailed = 1 WHERE Id = $id";
    private const string MarkSyncedMissing = "UPDATE Vocabulary SET IsMissing = 1 WHERE IsCombined = 0";
    private const string MarkPathFound = """
        UPDATE Vocabulary SET IsMissing = 0, ReadFailed = 1 WHERE IsCombined = 0 AND Path = $path RETURNING FileId
        """;

    internal Dictionary<string, StoredVocabulary> LoadByFileId() =>
        SqliteCommands.Query(
                connection,
                SelectSynced,
                transaction,
                reader => (
                    FileId: reader.GetString(0),
                    Vocabulary: new StoredVocabulary(
                        reader.GetInt64(1),
                        reader.GetString(2),
                        new FileStamp(reader.GetInt64(3), reader.GetInt64(4)),
                        reader.GetInt64(5) != 0)))
            .ToDictionary(row => row.FileId, row => row.Vocabulary, StringComparer.Ordinal);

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

    internal void SetContent(long id, string notes, FileStamp stamp) =>
        SqliteCommands.Execute(
            connection,
            UpdateContent,
            transaction,
            new SqliteParameter("$notes", notes),
            new SqliteParameter("$size", stamp.Size),
            new SqliteParameter("$modified", stamp.Modified),
            new SqliteParameter("$id", id));

    internal void MarkReadFailed(long id) =>
        SqliteCommands.Execute(connection, UpdateReadFailed, transaction, new SqliteParameter("$id", id));

    internal void MarkAllSyncedMissing() => SqliteCommands.Execute(connection, MarkSyncedMissing, transaction);

    internal string? MarkFoundAt(string path) =>
        SqliteCommands.Scalar(connection, MarkPathFound, transaction, new SqliteParameter("$path", path)) as string;
}
