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
        var syncedIds = new HashSet<string>(StringComparer.Ordinal);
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
            if (file.Id is IdResult.Found found && syncedIds.Add(found.Id))
            {
                var vocabularyId = Sync(file, found.Id, vocabularies, categories);
                if (FileReader.Read(file.FullPath) is ReadResult.Exercises read)
                {
                    vocabularies.SetNotes(vocabularyId, read.Notes);
                    exercises.Run(vocabularyId, read);
                }
            }
        }

        transaction.Commit();
        return [];
    }

    private static long Sync(SyncedFile file, string fileId, VocabularyRows vocabularies, CategoryRows categories)
    {
        var id = vocabularies.FindByFileId(fileId);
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
