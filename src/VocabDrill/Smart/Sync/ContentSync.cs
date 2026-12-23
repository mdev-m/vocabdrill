using Microsoft.Data.Sqlite;

namespace VocabDrill;

internal static class ContentSync
{
    internal static IReadOnlyList<SyncError> Run(SmartDatabase database, string appFolder, Func<string> newId)
    {
        var files = ScanFiles(appFolder, newId);
        try
        {
            return Store(database, appFolder, files);
        }
        catch (SqliteException)
        {
            return [];
        }
    }

    private static List<SyncError> Store(SmartDatabase database, string appFolder, List<SyncedFile> files)
    {
        using var transaction = database.Connection.BeginTransaction();
        var vocabularies = new VocabularyRows(database.Connection, transaction);
        var categories = new CategoryRows(database.Connection, transaction);
        var exercises = new ExerciseSync(new ExerciseRows(database.Connection, transaction), Path.GetFullPath(appFolder));
        var stored = vocabularies.LoadByFileId();
        var errors = new List<SyncError>();
        var storedAtPath = stored.ToLookup(pair => pair.Value.Path, StringComparer.Ordinal);
        var syncedIds = files
            .Where(file => file.Id is IdResult.Unreadable)
            .SelectMany(file => storedAtPath[file.Path].Select(pair => pair.Key))
            .ToHashSet(StringComparer.Ordinal);
        vocabularies.MarkAllSyncedMissing();
        foreach (var file in files)
        {
            if (file.Id is IdResult.Unreadable)
            {
                foreach (var (_, vocabulary) in storedAtPath[file.Path])
                {
                    vocabularies.MarkFound(vocabulary.Id);
                    vocabularies.MarkReadFailed(vocabulary.Id);
                }

                errors.Add(Error(file, FileReader.Read(file.FullPath)));
            }
            else if (file.Id is IdResult.Found found && syncedIds.Add(found.Id))
            {
                var known = stored.GetValueOrDefault(found.Id);
                var vocabularyId = Place(file, found.Id, known?.Id, vocabularies, categories);
                var stamp = FileStamps.Of(file.FullPath);
                if (IsUnchanged(known, file, stamp))
                {
                    continue;
                }

                var result = stamp is null ? new ReadResult.NotFound() : FileReader.Read(file.FullPath);
                if ((stamp, result) is ({ } current, ReadResult.Exercises read))
                {
                    vocabularies.SetContent(vocabularyId, read.Notes, current);
                    exercises.Run(vocabularyId, read);
                }
                else
                {
                    vocabularies.MarkReadFailed(vocabularyId);
                    errors.Add(Error(file, result));
                }
            }
        }

        transaction.Commit();
        return errors;
    }

    private static bool IsUnchanged(StoredVocabulary? known, SyncedFile file, FileStamp? stamp) =>
        known is not null && !known.ReadFailed && known.Path == file.Path && known.Stamp == stamp;

    private static SyncError Error(SyncedFile file, ReadResult result) => new(file.Path, Messages.ReadFailure(result));

    private static long Place(SyncedFile file, string fileId, long? id, VocabularyRows vocabularies, CategoryRows categories)
    {
        if (id is null)
        {
            return vocabularies.Add(fileId, file, categories.Resolve(file.Category));
        }

        vocabularies.Move(id.Value, file);
        if (!file.IsArchived)
        {
            vocabularies.SetCategory(id.Value, categories.Resolve(file.Category));
        }

        return id.Value;
    }

    private static List<SyncedFile> ScanFiles(string appFolder, Func<string> newId)
    {
        var contentFolder = Path.GetFullPath(Path.Combine(appFolder, AppPaths.ContentFolder));
        var outside = MenuBuilder.Scan(appFolder);
        var outsideIds = FileIdentity.EnsureUniqueIds([.. outside.Select(file => file.Path)], newId);
        var archived = MenuBuilder.ScanArchive(appFolder);
        return
        [
            .. outside.Select((file, index) => ToSyncedFile(contentFolder, file, isArchived: false, outsideIds[index])),
            .. archived.Select(file => ToSyncedFile(contentFolder, file, isArchived: true, FileIdentity.ReadId(file.Path))),
        ];
    }

    private static SyncedFile ToSyncedFile(string contentFolder, MenuFile file, bool isArchived, IdResult id) =>
        new(
            SyncPaths.Relative(contentFolder, file.Path),
            file.Path,
            file.Name,
            file.Category,
            isArchived,
            id);
}
