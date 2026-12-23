namespace VocabDrill;

internal static class ContentSync
{
    internal static IReadOnlyList<SyncError> Run(SmartDatabase database, string appFolder, Func<string> newId)
    {
        var files = ScanFiles(appFolder, newId);
        using var transaction = database.Connection.BeginTransaction();
        var vocabularies = new VocabularyRows(database.Connection, transaction);
        var categories = new CategoryRows(database.Connection, transaction);
        var exercises = new ExerciseSync(new ExerciseRows(database.Connection, transaction), Path.GetFullPath(appFolder));
        var stored = vocabularies.LoadByFileId();
        var syncedIds = new HashSet<string>(StringComparer.Ordinal);
        var errors = new List<SyncError>();
        vocabularies.MarkAllSyncedMissing();
        foreach (var file in files.Where(file => file.Id is IdResult.Unreadable))
        {
            if (vocabularies.MarkFoundAt(file.Path) is { } fileId)
            {
                syncedIds.Add(fileId);
            }
        }

        foreach (var file in files)
        {
            if (file.Id is IdResult.Unreadable)
            {
                errors.Add(Error(file, FileReader.Read(file.FullPath)));
            }
            else if (file.Id is IdResult.Found found && syncedIds.Add(found.Id))
            {
                var known = stored.GetValueOrDefault(found.Id);
                var vocabularyId = Sync(file, found.Id, known?.Id, vocabularies, categories);
                var stamp = FileStamps.Of(file.FullPath);
                if (IsUnchanged(known, file, stamp))
                {
                    continue;
                }

                var result = FileReader.Read(file.FullPath);
                if (result is ReadResult.Exercises read && stamp is not null)
                {
                    vocabularies.SetContent(vocabularyId, read.Notes, stamp);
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

    private static long Sync(SyncedFile file, string fileId, long? id, VocabularyRows vocabularies, CategoryRows categories)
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
