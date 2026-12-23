namespace VocabDrill;

internal static class ContentSync
{
    internal static IReadOnlyList<SyncError> Run(SmartDatabase database, string appFolder, Func<string> newId)
    {
        var files = ScanFiles(appFolder, newId);
        using var transaction = database.Connection.BeginTransaction();
        var vocabularies = new VocabularyRows(database.Connection, transaction);
        var categories = new CategoryRows(database.Connection, transaction);
        var exercises = new ExerciseRows(database.Connection, transaction);
        var fullAppFolder = Path.GetFullPath(appFolder);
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
                    SyncExercises(vocabularyId, read, fullAppFolder, exercises);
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
            return vocabularies.Add(fileId, file, file.IsArchived ? null : categories.Resolve(file.Category));
        }

        vocabularies.Move(id.Value, file);
        if (!file.IsArchived)
        {
            vocabularies.SetCategory(id.Value, categories.Resolve(file.Category));
        }

        return id.Value;
    }

    private static void SyncExercises(long vocabularyId, ReadResult.Exercises read, string appFolder, ExerciseRows exercises)
    {
        var stored = exercises.Load(vocabularyId);
        var matches = ExerciseMatcher.Match(stored, read.Items);
        for (var index = 0; index < read.Items.Count; index++)
        {
            var values = ToValues(index + 1, read.Items[index], read.SpokenSide, appFolder);
            if (matches[index] is { } id)
            {
                exercises.Update(id, values);
            }
            else
            {
                exercises.Add(vocabularyId, values);
            }
        }

        foreach (var exercise in stored.Where(exercise => !matches.Contains(exercise.Id)))
        {
            exercises.MarkRemoved(exercise.Id);
        }
    }

    private static ExerciseValues ToValues(int position, Exercise line, SpokenSide spokenSide, string appFolder) =>
        new(
            position,
            line.Original,
            line.Translation,
            line.Tip,
            line.Recording.Length == 0 ? "" : RelativePath(appFolder, line.Recording),
            spokenSide);

    private static string RelativePath(string folder, string path) =>
        Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/');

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
            RelativePath(contentFolder, file.Path),
            file.Path,
            file.Name,
            file.Category,
            isArchived,
            id);
}
