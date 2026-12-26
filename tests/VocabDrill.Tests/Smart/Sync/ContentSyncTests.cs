using System.Runtime.Versioning;
using System.Text;
using Microsoft.Data.Sqlite;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class ContentSyncTests : IDisposable
{
    private const string FoodId = "7f3a9c2e";

    private const string VerbsId = "c1d2e3f4";

    private const string NewId = "0b4d1e85";

    private const string FoodHeader = "# vocabdrill-id: 7f3a9c2e\n";

    private const string FoodWithId = "# vocabdrill-id: 7f3a9c2e\ncat\tchat\nsummer\tété\n";

    private const string VerbsWithId = "# vocabdrill-id: c1d2e3f4\nto eat\tmanger\n";

    private const string FoodWithoutId = "cat\tchat\nsummer\tété\n";

    private const string CatAndDog = "cat\tchat\ndog\tchien\n";

    private const string PronunciationCat = "# vocabdrill-type: pronunciation\ncat\tchat\n";

    private const string SummerPair = "summer\tété\nsummer\tl'été\n";

    private const string SummerPairSwapped = "summer\tl'été\nsummer\tété\n";

    private const string BrokenLine3 = "cat\tchat\nbroken\n";

    private const string InvalidStructureOnLine3 =
        "Invalid file structure on line 3. Each line must be: original<Tab>translation.";

    private static readonly DateTime FirstWrite = new(2026, 12, 20, 9, 15, 0, DateTimeKind.Utc);

    private static readonly byte[] NotUtf8 = [0x23, 0x20, 0xE9, 0x74, 0xE9, 0x0A];

    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryDatabase _store = new(Clock);

    public void Dispose() => _store.Dispose();

    [Fact]
    public void Run_NewFileWithId_CreatesOneVocabulary()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Single(Vocabularies());
    }

    [Fact]
    public void Run_NewFileWithId_StoresFileId()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal(FoodId, Assert.Single(Vocabularies()).FileId);
    }

    [Fact]
    public void Run_NewFileWithId_StoresFileNameWithoutExtensionAsName()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal("food", Assert.Single(Vocabularies()).Name);
    }

    [Fact]
    public void Run_NewFileInSubfolderOfCategory_StoresPathRelativeToContent()
    {
        CreateContentFile("French/a/food.txt", FoodWithId);

        Sync();

        Assert.Equal("French/a/food.txt", Assert.Single(Vocabularies()).Path);
    }

    [Fact]
    public void Run_NewFileWithId_StoresNotCombined()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.False(Assert.Single(Vocabularies()).IsCombined);
    }

    [Fact]
    public void Run_NewFileOutsideArchive_StoresNotArchived()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.False(Assert.Single(Vocabularies()).IsArchived);
    }

    [Fact]
    public void Run_NewFileWithId_StoresNotMissing()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.False(Assert.Single(Vocabularies()).IsMissing);
    }

    [Fact]
    public void Run_ValidFiles_ReturnsNoErrors()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        CreateContentFile("verbs.txt", VerbsWithId);

        var errors = Sync();

        Assert.Empty(errors);
    }

    [Fact]
    public void Run_NewFileInFirstLevelFolder_CreatesCategoryNamedAfterFolder()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal("French", Assert.Single(Categories()).Name);
    }

    [Fact]
    public void Run_NewCategory_IsNotCombined()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.False(Assert.Single(Categories()).IsCombined);
    }

    [Fact]
    public void Run_NewCategory_IsNotCollapsed()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.False(Assert.Single(Categories()).IsCollapsed);
    }

    [Fact]
    public void Run_NewFileInFirstLevelFolder_LinksVocabularyToCategory()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal(Assert.Single(Categories()).Id, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_NewFileInDeeperSubfolder_BelongsToFirstLevelCategory()
    {
        CreateContentFile("French/a/food.txt", FoodWithId);

        Sync();

        var category = Assert.Single(Categories());
        Assert.Equal("French", category.Name);
        Assert.Equal(category.Id, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_TwoFilesInSameFolder_CreateOneCategory()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        CreateContentFile("French/verbs.txt", VerbsWithId);

        Sync();

        Assert.Single(Categories());
    }

    [Fact]
    public void Run_NewFileDirectlyInContent_HasNoCategory()
    {
        CreateContentFile("food.txt", FoodWithId);

        Sync();

        Assert.Null(Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_NewFileDirectlyInContent_CreatesNoCategory()
    {
        CreateContentFile("food.txt", FoodWithId);

        Sync();

        Assert.Empty(Categories());
    }

    [Fact]
    public void Run_CategoryNameDifferingOnlyInCase_ReusesCategory()
    {
        var categoryId = SmartRows.InsertCategory(_store.Connection, "french");
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Single(Categories());
        Assert.Equal(categoryId, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_CategoryNameDifferingOnlyInNormalizationForm_ReusesCategory()
    {
        var categoryId = SmartRows.InsertCategory(_store.Connection, "Franc\u0327ais");
        CreateContentFile("Fran\u00E7ais/food.txt", FoodWithId);

        Sync();

        Assert.Single(Categories());
        Assert.Equal(categoryId, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_CategoryNameDifferingOnlyInCase_TakesFolderSpelling()
    {
        SmartRows.InsertCategory(_store.Connection, "french");
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal("French", Assert.Single(Categories()).Name);
    }

    [Fact]
    public void Run_FolderNamedCombined_LinksVocabularyToOrdinaryCategory()
    {
        var combinedId = SmartRows.InsertCombinedCategory(_store.Connection);
        CreateContentFile("Combined/food.txt", FoodWithId);

        Sync();

        var ordinary = Assert.Single(Categories(), category => category.Id != combinedId);
        Assert.Equal("Combined", ordinary.Name);
        Assert.False(ordinary.IsCombined);
        Assert.Equal(ordinary.Id, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_SameIdInsideAndOutsideArchive_SyncsFileOutside()
    {
        CreateContentFile("Archive/food.txt", FoodWithId);
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        var vocabulary = Assert.Single(Vocabularies());
        Assert.Equal("French/food.txt", vocabulary.Path);
        Assert.False(vocabulary.IsArchived);
    }

    [Fact]
    public void Run_ArchivedFileCopiedOutOfArchive_MovesVocabularyToCopy()
    {
        var archived = CreateContentFile("Archive/food.txt", FoodWithId);
        Sync();
        var id = Assert.Single(Vocabularies()).Id;

        File.Copy(archived, CreateContentFile("French/food.txt", ""), overwrite: true);
        Sync();

        var vocabulary = Assert.Single(Vocabularies());
        Assert.Equal(id, vocabulary.Id);
        Assert.Equal("French/food.txt", vocabulary.Path);
        Assert.False(vocabulary.IsArchived);
    }

    [Fact]
    public void Run_SameIdInsideAndOutsideArchive_LeavesArchiveFileBytesUnchanged()
    {
        var archived = CreateContentFile("Archive/food.txt", FoodWithId);
        CreateContentFile("French/food.txt", FoodWithId);

        Sync(NewId);

        Assert.Equal(Encoding.UTF8.GetBytes(FoodWithId), File.ReadAllBytes(archived));
    }

    [Fact]
    public void Run_SyncedFileNoLongerUtf8_KeepsVocabularyNotMissing()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        File.WriteAllBytes(path, NotUtf8);
        Sync();

        Assert.False(Assert.Single(Vocabularies()).IsMissing);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Run_SyncedFileNoLongerReadable_KeepsVocabularyNotMissing()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        File.SetUnixFileMode(path, UnixFileMode.UserWrite);
        Sync();

        Assert.False(Assert.Single(Vocabularies()).IsMissing);
    }

    [Fact]
    public void Run_UnreadableFileWithArchiveCopy_KeepsVocabularyAtItsPath()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        CreateContentFile("Archive/food.txt", FoodWithId);

        File.WriteAllBytes(path, NotUtf8);
        Sync();

        var vocabulary = Assert.Single(Vocabularies());
        Assert.Equal("French/food.txt", vocabulary.Path);
        Assert.False(vocabulary.IsArchived);
        Assert.False(vocabulary.IsMissing);
    }

    [Fact]
    public void Run_UnreadableFileWithArchiveCopy_LeavesArchiveFileBytesUnchanged()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        var archived = CreateContentFile("Archive/food.txt", FoodWithId);

        File.WriteAllBytes(path, NotUtf8);
        Sync(NewId);

        Assert.Equal(Encoding.UTF8.GetBytes(FoodWithId), File.ReadAllBytes(archived));
    }

    [Fact]
    public void Run_SyncedFileRenamedAndNoLongerUtf8_MarksVocabularyMissing()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        MoveContentFile("French/food.txt", "French/meals.txt");
        File.WriteAllBytes(Path.Combine(_store.Folder.Path, "content", "French", "meals.txt"), NotUtf8);
        Sync();

        Assert.True(Assert.Single(Vocabularies()).IsMissing);
    }

    [Fact]
    public void Run_ArchivedFileNoLongerUtf8_KeepsVocabularyNotMissing()
    {
        var path = CreateContentFile("Archive/food.txt", FoodWithId);
        Sync();

        File.WriteAllBytes(path, NotUtf8);
        Sync();

        Assert.False(Assert.Single(Vocabularies()).IsMissing);
    }

    [Fact]
    public void Run_TwoArchiveFilesWithSameId_CreateOneVocabulary()
    {
        CreateContentFile("Archive/food.txt", FoodWithId);
        CreateContentFile("Archive/2024/food.txt", FoodWithId);

        Sync(NewId);

        Assert.Equal(FoodId, Assert.Single(Vocabularies()).FileId);
    }

    [Fact]
    public void Run_TwoArchiveFilesWithSameId_LeaveBytesUnchanged()
    {
        var first = CreateContentFile("Archive/food.txt", FoodWithId);
        var second = CreateContentFile("Archive/2024/food.txt", FoodWithId);

        Sync(NewId);

        Assert.Equal(Encoding.UTF8.GetBytes(FoodWithId), File.ReadAllBytes(first));
        Assert.Equal(Encoding.UTF8.GetBytes(FoodWithId), File.ReadAllBytes(second));
    }

    [Fact]
    public void Run_ArchivedFileInFolderWithOtherSpelling_KeepsCategoryName()
    {
        SyncThenMove("french/food.txt", "Archive/French/food.txt");

        Assert.Equal("french", Assert.Single(Categories()).Name);
    }

    [Fact]
    public void Run_TwiceWithoutChanges_KeepsOneVocabulary()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        Sync();

        Assert.Single(Vocabularies());
    }

    [Fact]
    public void Run_TwiceWithoutChanges_KeepsOneCategory()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        Sync();

        Assert.Single(Categories());
    }

    [Fact]
    public void Run_FileWithoutIdOutsideArchive_WritesIdLine()
    {
        var path = CreateContentFile("French/food.txt", FoodWithoutId);

        Sync(NewId);

        Assert.Equal("# vocabdrill-id: 0b4d1e85\ncat\tchat\nsummer\tété\n", File.ReadAllText(path));
    }

    [Fact]
    public void Run_FileWithoutIdOutsideArchive_CreatesVocabularyWithWrittenId()
    {
        CreateContentFile("French/food.txt", FoodWithoutId);

        Sync(NewId);

        Assert.Equal(NewId, Assert.Single(Vocabularies()).FileId);
    }

    [Fact]
    public void Run_TwoFilesWithSameIdOutsideArchive_CreateTwoVocabularies()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        CreateContentFile("French/meals.txt", FoodWithId);

        Sync(NewId);

        Assert.Equal(
            [NewId, FoodId],
            Vocabularies().Select(vocabulary => vocabulary.FileId).Order(StringComparer.Ordinal));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Run_ReadOnlyFileWithoutIdOutsideArchive_CreatesNoVocabulary()
    {
        CreateContentFile("French/food.txt", FoodWithoutId);
        _store.Folder.MakeFileReadOnly(Path.Combine("content", "French", "food.txt"));

        Sync(NewId);

        Assert.Empty(Vocabularies());
    }

    [Fact]
    public void Run_FileWithoutIdInArchive_LeavesBytesUnchanged()
    {
        var path = CreateContentFile("Archive/food.txt", FoodWithoutId);

        Sync(NewId);

        Assert.Equal(Encoding.UTF8.GetBytes(FoodWithoutId), File.ReadAllBytes(path));
    }

    [Fact]
    public void Run_FileWithoutIdInArchive_CreatesNoVocabulary()
    {
        CreateContentFile("Archive/food.txt", FoodWithoutId);

        Sync(NewId);

        Assert.Empty(Vocabularies());
    }

    [Fact]
    public void Run_FileWithIdInArchive_LeavesBytesUnchanged()
    {
        var path = CreateContentFile("Archive/food.txt", FoodWithId);

        Sync();

        Assert.Equal(Encoding.UTF8.GetBytes(FoodWithId), File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData("Archive")]
    [InlineData("archive")]
    public void Run_NewFileWithIdInArchive_CreatesArchivedVocabulary(string archive)
    {
        CreateContentFile(archive + "/food.txt", FoodWithId);

        Sync();

        var vocabulary = Assert.Single(Vocabularies());
        Assert.Equal(FoodId, vocabulary.FileId);
        Assert.True(vocabulary.IsArchived);
    }

    [Fact]
    public void Run_NewFileInArchiveSubfolder_StoresPathRelativeToContent()
    {
        CreateContentFile("Archive/2024/food.txt", FoodWithId);

        Sync();

        Assert.Equal("Archive/2024/food.txt", Assert.Single(Vocabularies()).Path);
    }

    [Fact]
    public void Run_NewFileFoundFirstInArchive_HasNoCategory()
    {
        CreateContentFile("Archive/French/food.txt", FoodWithId);

        Sync();

        Assert.Null(Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileRenamed_KeepsVocabularyId()
    {
        var id = Assert.Single(SyncThenMove("French/food.txt", "French/meals.txt")).Id;

        Assert.Equal(id, Assert.Single(Vocabularies()).Id);
    }

    [Fact]
    public void Run_FileRenamed_UpdatesName()
    {
        SyncThenMove("French/food.txt", "French/meals.txt");

        Assert.Equal("meals", Assert.Single(Vocabularies()).Name);
    }

    [Fact]
    public void Run_FileRenamed_UpdatesPath()
    {
        SyncThenMove("French/food.txt", "French/meals.txt");

        Assert.Equal("French/meals.txt", Assert.Single(Vocabularies()).Path);
    }

    [Fact]
    public void Run_FileMovedToOtherCategory_KeepsVocabularyId()
    {
        var id = Assert.Single(SyncThenMove("French/food.txt", "Advanced/food.txt")).Id;

        Assert.Equal(id, Assert.Single(Vocabularies()).Id);
    }

    [Fact]
    public void Run_FileMovedToOtherCategory_LinksVocabularyToNewCategory()
    {
        SyncThenMove("French/food.txt", "Advanced/food.txt");

        var advanced = Assert.Single(Categories(), category => category.Name == "Advanced");
        Assert.Equal(advanced.Id, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileMovedToContentRoot_ClearsCategory()
    {
        SyncThenMove("French/food.txt", "food.txt");

        Assert.Null(Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileMovedIntoArchive_KeepsVocabularyId()
    {
        var id = Assert.Single(SyncThenMove("French/food.txt", "Archive/food.txt")).Id;

        Assert.Equal(id, Assert.Single(Vocabularies()).Id);
    }

    [Fact]
    public void Run_FileMovedIntoArchive_MarksVocabularyArchived()
    {
        SyncThenMove("French/food.txt", "Archive/food.txt");

        Assert.True(Assert.Single(Vocabularies()).IsArchived);
    }

    [Fact]
    public void Run_FileMovedIntoArchive_KeepsCategory()
    {
        var categoryId = Assert.Single(SyncThenMove("French/food.txt", "Archive/food.txt")).CategoryId;

        Assert.NotNull(categoryId);
        Assert.Equal(categoryId, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileMovedIntoArchive_UpdatesPath()
    {
        SyncThenMove("French/food.txt", "Archive/food.txt");

        Assert.Equal("Archive/food.txt", Assert.Single(Vocabularies()).Path);
    }

    [Fact]
    public void Run_FileMovedOutOfArchive_ClearsArchived()
    {
        SyncThenMove("French/food.txt", "Archive/food.txt");

        MoveContentFile("Archive/food.txt", "French/food.txt");
        Sync();

        Assert.False(Assert.Single(Vocabularies()).IsArchived);
    }

    [Fact]
    public void Run_FileMovedOutOfArchive_LinksVocabularyToCategoryOfNewFolder()
    {
        SyncThenMove("French/food.txt", "Archive/food.txt");

        MoveContentFile("Archive/food.txt", "Advanced/food.txt");
        Sync();

        var advanced = Assert.Single(Categories(), category => category.Name == "Advanced");
        Assert.Equal(advanced.Id, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileMovedOutOfArchiveToContentRoot_ClearsCategory()
    {
        SyncThenMove("French/food.txt", "Archive/food.txt");

        MoveContentFile("Archive/food.txt", "food.txt");
        Sync();

        Assert.Null(Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileDeleted_MarksVocabularyMissing()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        File.Delete(path);
        Sync();

        Assert.True(Assert.Single(Vocabularies()).IsMissing);
    }

    [Fact]
    public void Run_ArchivedFileDeleted_MarksVocabularyMissing()
    {
        var path = CreateContentFile("Archive/food.txt", FoodWithId);
        Sync();

        File.Delete(path);
        Sync();

        Assert.True(Assert.Single(Vocabularies()).IsMissing);
    }

    [Fact]
    public void Run_FileDeleted_KeepsVocabularyRow()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        var id = Assert.Single(Vocabularies()).Id;

        File.Delete(path);
        Sync();

        Assert.Equal(id, Assert.Single(Vocabularies()).Id);
    }

    [Fact]
    public void Run_FileDeleted_KeepsExercisesNotRemoved()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        File.Delete(path);
        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "summer", "été", false)], ExerciseLines());
    }

    [Fact]
    public void Run_OtherFileDeleted_KeepsVocabularyNotMissing()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        var verbs = CreateContentFile("French/verbs.txt", VerbsWithId);
        Sync();

        File.Delete(verbs);
        Sync();

        Assert.False(Assert.Single(Vocabularies(), vocabulary => vocabulary.FileId == FoodId).IsMissing);
    }

    [Fact]
    public void Run_DeletedFileReappears_ClearsMissing()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        File.Delete(path);
        Sync();

        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        Assert.False(Assert.Single(Vocabularies()).IsMissing);
    }

    [Fact]
    public void Run_DeletedFileReappears_KeepsVocabularyId()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        var id = Assert.Single(Vocabularies()).Id;
        File.Delete(path);
        Sync();

        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        Assert.Equal(id, Assert.Single(Vocabularies()).Id);
    }

    [Fact]
    public void Run_CombinedVocabulary_StaysNotMissing()
    {
        SmartRows.InsertCombinedVocabulary(_store.Connection, "cat + summer");
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.False(Assert.Single(Vocabularies(), vocabulary => vocabulary.IsCombined).IsMissing);
    }

    [Fact]
    public void Run_TwoCombinedVocabularies_LeavesThemUntouched()
    {
        SmartRows.InsertCombinedVocabulary(_store.Connection, "cat + summer");
        SmartRows.InsertCombinedVocabulary(_store.Connection, "dog + winter");
        var combined = Vocabularies();
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal(combined, [.. Vocabularies().Where(vocabulary => vocabulary.IsCombined)]);
    }

    [Fact]
    public void Run_NewFile_CreatesExercisesFromLinesInFileOrder()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "summer", "été", false)], ExerciseLines());
    }

    [Fact]
    public void Run_NewFile_LinksExercisesToVocabulary()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        var vocabularyId = Assert.Single(Vocabularies()).Id;
        Assert.Equal([vocabularyId, vocabularyId], Exercises().Select(exercise => exercise.VocabularyId));
    }

    [Fact]
    public void Run_NewFile_StoresTranslationExerciseType()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal(["Translation", "Translation"], Exercises().Select(exercise => exercise.ExerciseType));
    }

    [Fact]
    public void Run_NewFileWithTypePronunciation_StoresPronunciationExerciseType()
    {
        WriteFood("# vocabdrill-type: pronunciation\ncat\tchat\nsummer\tété\n");

        Sync();

        Assert.Equal(["Pronunciation", "Pronunciation"], Exercises().Select(exercise => exercise.ExerciseType));
    }

    [Fact]
    public void Run_NewFile_StoresEmptyMetadata()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal(["", ""], Exercises().Select(exercise => exercise.Metadata));
    }

    [Fact]
    public void Run_NewFileWithNotesBelowExercise_StoresNotesAsTipOfThatExercise()
    {
        WriteFood("cat\tchat\n----\nun animal\n----\nsummer\tété\n");

        Sync();

        Assert.Equal(["un animal", ""], Exercises().Select(exercise => exercise.Tip));
    }

    [Fact]
    public void Run_NewFileWithRecording_StoresRecordingPathRelativeToAppFolder()
    {
        CreateContentFile("French/cat/cat.txt", FoodHeader + "# vocabdrill-audio: cat.wav\ncat\tchat\nsummer\tété\n");

        Sync();

        Assert.Equal(["content/French/cat/cat.wav", ""], Exercises().Select(exercise => exercise.Recording));
    }

    [Fact]
    public void Run_NewFileWithoutSpeakLine_StoresTranslationSpokenSide()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal(["translation", "translation"], Exercises().Select(exercise => exercise.SpokenSide));
    }

    [Fact]
    public void Run_NewFileWithSpeakOriginal_StoresOriginalSpokenSide()
    {
        WriteFood("# vocabdrill-speak: original\ncat\tchat\nsummer\tété\n");

        Sync();

        Assert.Equal(["original", "original"], Exercises().Select(exercise => exercise.SpokenSide));
    }

    [Fact]
    public void Run_NewFileWithFileNotes_StoresVocabularyNotes()
    {
        WriteFood("----\nla nourriture\n----\ncat\tchat\n");

        Sync();

        Assert.Equal("la nourriture", Assert.Single(Vocabularies()).Notes);
    }

    [Fact]
    public void Run_FileNotesEdited_UpdatesVocabularyNotes()
    {
        WriteFood("----\nla nourriture\n----\ncat\tchat\n");
        Sync();

        WriteFood("----\nles repas\n----\ncat\tchat\n");
        Sync();

        Assert.Equal("les repas", Assert.Single(Vocabularies()).Notes);
    }

    [Fact]
    public void Run_NewFileInArchive_CreatesExercises()
    {
        CreateContentFile("Archive/food.txt", FoodWithId);

        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "summer", "été", false)], ExerciseLines());
    }

    [Fact]
    public void Run_NewFileInArchiveWithFileNotes_StoresVocabularyNotes()
    {
        CreateContentFile("Archive/food.txt", FoodHeader + "----\nla nourriture\n----\ncat\tchat\n");

        Sync();

        Assert.Equal("la nourriture", Assert.Single(Vocabularies()).Notes);
    }

    [Fact]
    public void Run_SameIdInsideAndOutsideArchive_TakesExercisesFromFileOutside()
    {
        CreateContentFile("French/food.txt", FoodHeader + "cat\tchat\n");
        CreateContentFile("Archive/food.txt", FoodHeader + "dog\tchien\n");

        Sync();

        Assert.Equal([(1L, "cat", "chat", false)], ExerciseLines());
    }

    [Fact]
    public void Run_ArchivedFileEdited_UpdatesExercises()
    {
        CreateContentFile("Archive/food.txt", FoodHeader + "cat\tchat\n");
        Sync();
        var id = Assert.Single(Exercises()).Id;

        CreateContentFile("Archive/food.txt", FoodHeader + "cat\tun chat\n");
        Sync();

        Assert.Equal("un chat", ExerciseWithId(id).Translation);
    }

    [Fact]
    public void Run_TwiceWithoutChanges_KeepsExercises()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        var synced = Exercises();

        Sync();

        Assert.Equal(2, synced.Count);
        Assert.Equal(synced, Exercises());
    }

    [Fact]
    public void Run_TranslationEdited_KeepsExerciseWithNewTranslation()
    {
        var id = SyncSingleCat();

        WriteFood("cat\tun chat\n");
        Sync();

        Assert.Equal([(id, 1L, "cat", "un chat", false)], ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_OriginalEdited_KeepsExerciseWithNewOriginal()
    {
        var id = SyncSingleCat();

        WriteFood("a cat\tchat\n");
        Sync();

        Assert.Equal([(id, 1L, "a cat", "chat", false)], ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_BothSidesEdited_MarksOldExerciseRemoved()
    {
        var id = SyncSingleCat();

        WriteFood("a cat\tun chat\n");
        Sync();

        Assert.True(ExerciseWithId(id).IsRemoved);
    }

    [Fact]
    public void Run_BothSidesEdited_AddsNewExercise()
    {
        var id = SyncSingleCat();

        WriteFood("a cat\tun chat\n");
        Sync();

        var added = Assert.Single(Exercises(), exercise => exercise.Id != id);
        Assert.Equal((1L, "a cat", "un chat", false), (added.Position, added.Original, added.Translation, added.IsRemoved));
    }

    [Fact]
    public void Run_OriginalDifferingInCase_KeepsExerciseWithNewSpelling()
    {
        var id = SyncSingleCat();

        WriteFood("Cat\tun chat\n");
        Sync();

        Assert.Equal([(id, 1L, "Cat", "un chat", false)], ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_TranslationDifferingInNormalizationForm_KeepsExercise()
    {
        WriteFood("summer\tété\n");
        Sync();
        var id = Assert.Single(Exercises()).Id;

        WriteFood("the summer\te\u0301te\u0301\n");
        Sync();

        Assert.Equal([(id, 1L, "the summer", "e\u0301te\u0301", false)], ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_FirstLineDeleted_MovesNextExerciseToPosition1()
    {
        var (_, dog) = SyncCatAndDog();

        SyncWithoutCat();

        Assert.Equal(1, ExerciseWithId(dog).Position);
    }

    [Fact]
    public void Run_FirstLineDeleted_MarksExerciseRemoved()
    {
        var (cat, _) = SyncCatAndDog();

        SyncWithoutCat();

        Assert.True(ExerciseWithId(cat).IsRemoved);
    }

    [Fact]
    public void Run_LineDeleted_KeepsAttemptsOfRemovedExercise()
    {
        var (cat, _) = SyncCatAndDog();
        var days = InsertDays(new ExerciseDayRow(cat, "2026-12-22", 3, 1));

        SyncWithoutCat();

        Assert.Equal(days, ExerciseDays());
    }

    [Fact]
    public void Run_RemovedLineRestored_KeepsExerciseIdAndClearsRemoved()
    {
        var cat = SyncCatAndDogThenDeleteCat();

        WriteFood(CatAndDog);
        Sync();

        Assert.Equal((1L, false), (ExerciseWithId(cat).Position, ExerciseWithId(cat).IsRemoved));
    }

    [Fact]
    public void Run_RemovedLineRestored_AddsNoExercise()
    {
        SyncCatAndDogThenDeleteCat();

        WriteFood(CatAndDog);
        Sync();

        Assert.Equal(2, Exercises().Count);
    }

    [Fact]
    public void Run_RemovedLineRestored_KeepsAttempts()
    {
        var (cat, _) = SyncCatAndDog();
        var days = InsertDays(new ExerciseDayRow(cat, "2026-12-22", 3, 1));
        SyncWithoutCat();

        WriteFood(CatAndDog);
        Sync();

        Assert.Equal(days, ExerciseDays());
    }

    [Fact]
    public void Run_DuplicateOriginalsUnchanged_KeepExercisesInOrder()
    {
        var (first, second) = SyncSummerPair();

        WriteFood(SummerPair);
        Sync();

        Assert.Equal(
            [(first, 1L, "summer", "été", false), (second, 2L, "summer", "l'été", false)],
            ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_DuplicateOriginalsSwapped_MatchesUnchangedExercisesFirst()
    {
        var (first, second) = SyncSummerPair();

        WriteFood(SummerPairSwapped);
        Sync();

        Assert.Equal(
            [(first, 2L, "summer", "été", false), (second, 1L, "summer", "l'été", false)],
            ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_RemovedLineRestoredWithNewTranslation_KeepsExerciseIdAndClearsRemoved()
    {
        var cat = SyncCatAndDogThenDeleteCat();

        WriteFood("cat\tun chat\ndog\tchien\n");
        Sync();

        Assert.Equal((1L, "cat", "un chat", false), Summary(ExerciseWithId(cat)));
    }

    [Fact]
    public void Run_RemovedAndLiveExerciseWithSameOriginalAtSamePosition_MatchesLiveExercise()
    {
        var (removed, live) = SyncSummerPairThenDeleteEte();

        WriteFood("summer\ten été\n");
        Sync();

        Assert.Equal(
            [(removed, 1L, "summer", "été", true), (live, 1L, "summer", "en été", false)],
            ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_RemovedAndLiveExerciseWithSameOriginalAtSamePosition_KeepsAttempts()
    {
        var (removed, live) = SyncSummerPairThenDeleteEte();
        var days = InsertDays(new(removed, "2026-12-21", 2, 1), new(live, "2026-12-22", 4, 0));

        WriteFood("summer\ten été\n");
        Sync();

        Assert.Equal(days, ExerciseDays());
    }

    [Fact]
    public void Run_LiveExercisesWithSameOriginalAfterSwap_MatchesExerciseAtPosition1()
    {
        var (first, second) = SyncSummerPair();
        WriteFood(SummerPairSwapped);
        Sync();

        WriteFood("summer\ten été\n");
        Sync();

        Assert.Equal(
            [(first, 2L, "summer", "été", true), (second, 1L, "summer", "en été", false)],
            ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_TwoIdenticalLines_CreateTwoExercises()
    {
        WriteFood("cat\tchat\ncat\tchat\n");

        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "cat", "chat", false)], ExerciseLines());
    }

    [Fact]
    public void Run_TwoIdenticalLinesTwice_KeepsBothExercises()
    {
        WriteFood("cat\tchat\ncat\tchat\n");
        Sync();
        var (first, second) = TwoExerciseIds();

        WriteFood("cat\tchat\ncat\tchat\n");
        Sync();

        Assert.Equal(
            [(first, 1L, "cat", "chat", false), (second, 2L, "cat", "chat", false)],
            ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_OriginalDifferingInInnerWhitespace_KeepsExercise()
    {
        WriteFood("a  cat\tchat\n");
        Sync();
        var id = Assert.Single(Exercises()).Id;

        WriteFood("a cat\tun chat\n");
        Sync();

        Assert.Equal([(id, 1L, "a cat", "un chat", false)], ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_LineMatchingByTranslationAboveLineMatchingByOriginal_MatchesByOriginalFirst()
    {
        var id = SyncSingleCat();

        WriteFood("tomcat\tchat\ncat\tun chat\n");
        Sync();

        Assert.Equal((2L, "cat", "un chat", false), Summary(ExerciseWithId(id)));
    }

    [Fact]
    public void Run_LineMatchingByTranslationOfExerciseMatchedByOriginal_AddsNewExercise()
    {
        var id = SyncSingleCat();

        WriteFood("tomcat\tchat\ncat\tun chat\n");
        Sync();

        var added = Assert.Single(Exercises(), exercise => exercise.Id != id);
        Assert.Equal((1L, "tomcat", "chat", false), Summary(added));
    }

    [Fact]
    public void Run_LinesReordered_UpdatesPositions()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        var (first, second) = TwoExerciseIds();

        WriteFood("summer\tété\ncat\tchat\n");
        Sync();

        Assert.Equal(
            [(first, 2L, "cat", "chat", false), (second, 1L, "summer", "été", false)],
            ExerciseRowsWithIds());
    }

    [Fact]
    public void Run_TipAdded_StoresTipOnMatchedExercise()
    {
        var id = SyncSingleCat();

        WriteFood("cat\tchat\n----\nun animal\n----\n");
        Sync();

        Assert.Equal("un animal", ExerciseWithId(id).Tip);
    }

    [Fact]
    public void Run_TipDeleted_ClearsTipOfMatchedExercise()
    {
        WriteFood("cat\tchat\n----\nun animal\n----\n");
        Sync();
        var id = Assert.Single(Exercises()).Id;

        WriteFood("cat\tchat\n");
        Sync();

        Assert.Equal("", ExerciseWithId(id).Tip);
    }

    [Fact]
    public void Run_RecordingAdded_StoresRecordingOnMatchedExercise()
    {
        CreateContentFile("French/cat/cat.txt", FoodHeader + "cat\tchat\n");
        Sync();
        var id = Assert.Single(Exercises()).Id;

        CreateContentFile("French/cat/cat.txt", FoodHeader + "# vocabdrill-audio: cat.wav\ncat\tchat\n");
        Sync();

        Assert.Equal("content/French/cat/cat.wav", ExerciseWithId(id).Recording);
    }

    [Fact]
    public void Run_FileWithRecordingMoved_UpdatesRecordingPath()
    {
        CreateContentFile("French/cat/cat.txt", FoodHeader + "# vocabdrill-audio: cat.wav\ncat\tchat\n");
        Sync();
        var id = Assert.Single(Exercises()).Id;

        MoveContentFile("French/cat/cat.txt", "Archive/cat/cat.txt");
        Sync();

        Assert.Equal("content/Archive/cat/cat.wav", ExerciseWithId(id).Recording);
    }

    [Fact]
    public void Run_SpeakLineAdded_StoresOriginalSpokenSideOnMatchedExercise()
    {
        var id = SyncSingleCat();

        WriteFood("# vocabdrill-speak: original\ncat\tchat\n");
        Sync();

        Assert.Equal("original", ExerciseWithId(id).SpokenSide);
    }

    [Fact]
    public void Run_SpeakLineDeleted_StoresTranslationSpokenSideOnMatchedExercise()
    {
        WriteFood("# vocabdrill-speak: original\ncat\tchat\n");
        Sync();
        var id = Assert.Single(Exercises()).Id;

        WriteFood("cat\tchat\n");
        Sync();

        Assert.Equal("translation", ExerciseWithId(id).SpokenSide);
    }

    [Fact]
    public void Run_TypeLineAdded_StoresPronunciationTypeOnMatchedExercise()
    {
        var id = SyncSingleCat();

        WriteFood(PronunciationCat);
        Sync();

        Assert.Equal("Pronunciation", ExerciseWithId(id).ExerciseType);
    }

    [Fact]
    public void Run_TypeLineDeleted_StoresTranslationTypeOnMatchedExercise()
    {
        WriteFood(PronunciationCat);
        Sync();
        var before = Assert.Single(Exercises());

        SyncSingleCat();

        Assert.Equal(("Pronunciation", "Translation"), (before.ExerciseType, ExerciseWithId(before.Id).ExerciseType));
    }

    [Fact]
    public void Run_TypeLineAdded_KeepsAttemptsOfExerciseWithNewType()
    {
        var id = SyncSingleCat();
        var days = InsertDays(new ExerciseDayRow(id, "2026-12-22", 3, 1));

        WriteFood(PronunciationCat);
        Sync();

        Assert.Equal("Pronunciation", ExerciseWithId(id).ExerciseType);
        Assert.Equal(days, ExerciseDays());
    }

    [Fact]
    public void Run_ExerciseMovedToOtherFile_AddsNewExerciseThere()
    {
        var cat = SyncFoodAndVerbs();

        SyncWithCatMovedToVerbs();

        var verbs = Assert.Single(Vocabularies(), vocabulary => vocabulary.FileId == VerbsId).Id;
        var moved = Assert.Single(Exercises(), exercise => exercise.VocabularyId == verbs && exercise.Original == "cat");
        Assert.Equal((2L, "cat", "chat", false), Summary(moved));
        Assert.NotEqual(cat, moved.Id);
    }

    [Fact]
    public void Run_ExerciseMovedToOtherFile_MarksExerciseRemovedInOldFile()
    {
        var cat = SyncFoodAndVerbs();

        SyncWithCatMovedToVerbs();

        Assert.True(ExerciseWithId(cat).IsRemoved);
    }

    [Theory]
    [InlineData("cat\tchat\nsummer\tété\nbroken\n")]
    [InlineData("")]
    [InlineData("cat\tchat\nsummer\tété\n----\nun animal\n")]
    public void Run_SyncedFileNoLongerValid_KeepsExercises(string lines)
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        WriteFood(lines);
        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "summer", "été", false)], ExerciseLines());
    }

    [Fact]
    public void Run_SyncedFileNoLongerValid_KeepsVocabularyNotes()
    {
        WriteFood("----\nla nourriture\n----\ncat\tchat\n");
        Sync();

        WriteFood("----\nles repas\n----\ncat\tchat\nbroken\n");
        Sync();

        Assert.Equal("la nourriture", Assert.Single(Vocabularies()).Notes);
    }

    [Fact]
    public void Run_SyncedFileNoLongerUtf8_KeepsExercises()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        File.WriteAllBytes(path, NotUtf8);
        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "summer", "été", false)], ExerciseLines());
    }

    [Fact]
    public void Run_SyncedFileNoLongerUtf8_KeepsVocabularyNotes()
    {
        var path = WriteFood("----\nla nourriture\n----\ncat\tchat\n");
        Sync();

        File.WriteAllBytes(path, NotUtf8);
        Sync();

        Assert.Equal("la nourriture", Assert.Single(Vocabularies()).Notes);
    }

    [Fact]
    public void Run_SameIdInsideAndOutsideArchiveWithBrokenArchiveCopy_ReturnsNoErrors()
    {
        CreateContentFile("Archive/food.txt", FoodHeader + "broken\n");
        CreateContentFile("French/food.txt", FoodWithId);

        var errors = Sync();

        Assert.Empty(errors);
    }

    [Fact]
    public void Run_NewFile_StoresSizeInBytes()
    {
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal(48L, Assert.Single(Vocabularies()).Size);
    }

    [Fact]
    public void Run_NewFileWithoutId_StoresSizeIncludingInsertedIdLine()
    {
        CreateContentFile("French/food.txt", FoodWithoutId);

        Sync(FoodId);

        Assert.Equal(48L, Assert.Single(Vocabularies()).Size);
    }

    [Fact]
    public void Run_NewFile_StoresLastWriteTimeInUtcTicks()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        File.SetLastWriteTimeUtc(path, FirstWrite);

        Sync();

        Assert.Equal(FirstWrite.Ticks, Assert.Single(Vocabularies()).Modified);
    }

    [Fact]
    public void Run_NewFileWithoutId_StoresWriteTimeAfterIdLineInserted()
    {
        var path = CreateContentFile("French/food.txt", FoodWithoutId);
        File.SetLastWriteTimeUtc(path, FirstWrite);

        Sync(FoodId);

        var modified = Assert.Single(Vocabularies()).Modified;
        Assert.Equal(File.GetLastWriteTimeUtc(path).Ticks, modified);
    }

    [Fact]
    public void Run_FileEdited_StoresNewSize()
    {
        WriteFood(CatAndDog);
        Sync();

        WriteFood("cat\tchat\n");
        Sync();

        Assert.Equal(35L, Assert.Single(Vocabularies()).Size);
    }

    [Fact]
    public void Run_FileEdited_StoresNewWriteTime()
    {
        var path = WriteFood(CatAndDog);
        File.SetLastWriteTimeUtc(path, FirstWrite);
        Sync();

        WriteFood("cat\tchat\n");
        Sync();

        Assert.Equal(FirstWrite.AddSeconds(1).Ticks, Assert.Single(Vocabularies()).Modified);
    }

    [Fact]
    public void Run_FileRewrittenWithSameSizeAndWriteTime_KeepsExercises()
    {
        var path = WriteFood(CatAndDog);
        Sync();

        RewriteFoodKeepingWriteTime(path, "cat\tchat\ndog\tchiot\n");
        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "dog", "chien", false)], ExerciseLines());
    }

    [Fact]
    public void Run_FileRewrittenWithSameSizeAndWriteTime_KeepsVocabularyNotes()
    {
        var path = WriteFood("----\nun chat\n----\ncat\tchat\n");
        Sync();

        RewriteFoodKeepingWriteTime(path, "----\nle chat\n----\ncat\tchat\n");
        Sync();

        Assert.Equal("un chat", Assert.Single(Vocabularies()).Notes);
    }

    [Fact]
    public void Run_FileRewrittenWithSameSizeAndOtherWriteTime_UpdatesExercises()
    {
        WriteFood(CatAndDog);
        Sync();

        WriteFood("cat\tchat\ndog\tchiot\n");
        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "dog", "chiot", false)], ExerciseLines());
    }

    [Fact]
    public void Run_FileMovedAndRewrittenWithSameSizeAndWriteTime_UpdatesExercises()
    {
        var path = WriteFood(CatAndDog);
        Sync();

        RewriteFoodKeepingWriteTime(path, "cat\tchat\ndog\tchiot\n");
        MoveContentFile("French/food.txt", "French/meals.txt");
        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "dog", "chiot", false)], ExerciseLines());
    }

    [Theory]
    [InlineData("cat\tchat\nbroken\n", "Invalid file structure on line 3. Each line must be: original<Tab>translation.")]
    [InlineData("", "The file is empty.")]
    [InlineData("cat\tchat\n----\nun animal\n", "Notes are not closed: \"----\" on line 3 has no closing \"----\".")]
    public void Run_SyncedFileNoLongerValid_ReturnsErrorWithPathAndMessage(string lines, string message)
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        WriteFood(lines);
        var error = Assert.Single(Sync());

        Assert.Equal("French/food.txt", error.Path);
        Assert.Equal(message, error.Message);
    }

    [Fact]
    public void Run_SyncedFileNoLongerValid_SetsReadFailed()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        WriteFood(BrokenLine3);
        Sync();

        Assert.True(Assert.Single(Vocabularies()).ReadFailed);
    }

    [Fact]
    public void Run_SyncedFileNoLongerValid_KeepsSize()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        WriteFood(BrokenLine3);
        Sync();

        Assert.Equal(48L, Assert.Single(Vocabularies()).Size);
    }

    [Fact]
    public void Run_SyncedFileNoLongerValid_KeepsWriteTime()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        File.SetLastWriteTimeUtc(path, FirstWrite);
        Sync();

        WriteFood(BrokenLine3);
        Sync();

        Assert.Equal(FirstWrite.Ticks, Assert.Single(Vocabularies()).Modified);
    }

    [Fact]
    public void Run_BrokenFileMovedIntoArchive_VocabularyFollowsFile()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        WriteFood(BrokenLine3);
        MoveContentFile("French/food.txt", "Archive/meals.txt");
        Sync();

        var vocabulary = Assert.Single(Vocabularies());
        Assert.Equal("meals", vocabulary.Name);
        Assert.Equal("Archive/meals.txt", vocabulary.Path);
        Assert.True(vocabulary.IsArchived);
    }

    [Fact]
    public void Run_BrokenFileMovedToOtherCategory_LinksVocabularyToNewCategory()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        WriteFood(BrokenLine3);
        MoveContentFile("French/food.txt", "Verbs/food.txt");
        Sync();

        var verbs = Assert.Single(Categories(), category => category.Name == "Verbs");
        Assert.Equal(verbs.Id, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_BrokenFileMovedIntoArchive_ReportsArchivePath()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        WriteFood(BrokenLine3);
        MoveContentFile("French/food.txt", "Archive/meals.txt");
        var error = Assert.Single(Sync());

        Assert.Equal("Archive/meals.txt", error.Path);
    }

    [Fact]
    public void Run_FailedFileWithStoredSizeAndWriteTime_ReportsErrorAgain()
    {
        var path = WriteFood(CatAndDog);
        Sync();
        var stored = File.GetLastWriteTimeUtc(path);
        WriteFood("cat\tchat\ndog chien\n");
        Sync();

        File.SetLastWriteTimeUtc(path, stored);
        var error = Assert.Single(Sync());

        Assert.Equal(InvalidStructureOnLine3, error.Message);
    }

    [Fact]
    public void Run_FailedFileFixedWithStoredSizeAndWriteTime_UpdatesExercises()
    {
        var path = WriteFood(CatAndDog);
        Sync();
        var stored = File.GetLastWriteTimeUtc(path);
        WriteFood("cat\tchat\ndog chien\n");
        Sync();

        WriteFood("cat\tchat\ndog\tchiot\n");
        File.SetLastWriteTimeUtc(path, stored);
        Sync();

        Assert.Equal([(1L, "cat", "chat", false), (2L, "dog", "chiot", false)], ExerciseLines());
    }

    [Fact]
    public void Run_FailedFileFixed_ClearsReadFailed()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        WriteFood(BrokenLine3);
        Sync();

        WriteFood(CatAndDog);
        Sync();

        Assert.False(Assert.Single(Vocabularies()).ReadFailed);
    }

    [Fact]
    public void Run_FailedFileFixed_StoresNewSize()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        WriteFood(BrokenLine3);
        Sync();

        WriteFood(CatAndDog);
        Sync();

        Assert.Equal(45L, Assert.Single(Vocabularies()).Size);
    }

    [Fact]
    public void Run_FailedFileFixed_ReturnsNoErrors()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        WriteFood(BrokenLine3);
        Sync();

        WriteFood(CatAndDog);
        var errors = Sync();

        Assert.Empty(errors);
    }

    [Fact]
    public void Run_NewFileWithBrokenLine_CreatesVocabulary()
    {
        WriteFood(BrokenLine3);

        Sync();

        Assert.Equal(FoodId, Assert.Single(Vocabularies()).FileId);
    }

    [Fact]
    public void Run_NewFileWithBrokenLine_CreatesNoExercises()
    {
        WriteFood(BrokenLine3);

        Sync();

        Assert.Empty(Exercises());
    }

    [Fact]
    public void Run_NewFileWithBrokenLine_SetsReadFailed()
    {
        WriteFood(BrokenLine3);

        Sync();

        Assert.True(Assert.Single(Vocabularies()).ReadFailed);
    }

    [Fact]
    public void Run_SyncedFileNoLongerUtf8_ReturnsEncodingError()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        File.WriteAllBytes(path, NotUtf8);
        var error = Assert.Single(Sync());

        Assert.Equal("French/food.txt", error.Path);
        Assert.Equal("The file must be UTF-8 encoded.", error.Message);
    }

    [Fact]
    public void Run_SyncedFileNoLongerUtf8_SetsReadFailed()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        File.WriteAllBytes(path, NotUtf8);
        Sync();

        Assert.True(Assert.Single(Vocabularies()).ReadFailed);
    }

    [Fact]
    public void Run_SyncedFileNoLongerUtf8_KeepsSize()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        File.WriteAllBytes(path, NotUtf8);
        Sync();

        Assert.Equal(48L, Assert.Single(Vocabularies()).Size);
    }

    [Fact]
    public void Run_NewFileNotUtf8_ReturnsEncodingError()
    {
        File.WriteAllBytes(CreateContentFile("French/food.txt", ""), NotUtf8);

        var error = Assert.Single(Sync());

        Assert.Equal("French/food.txt", error.Path);
        Assert.Equal("The file must be UTF-8 encoded.", error.Message);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Run_SyncedFileNoLongerReadable_ReturnsPermissionDeniedError()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        File.SetUnixFileMode(path, UnixFileMode.UserWrite);
        var error = Assert.Single(Sync());

        Assert.Equal("French/food.txt", error.Path);
        Assert.Equal("Cannot read the file: permission denied.", error.Message);
    }

    [Fact]
    public void Run_SeveralFailedFiles_ReturnsErrorsInScanOrder()
    {
        CreateContentFile("Archive/old.txt", "# vocabdrill-id: a1b2c3d4\n");
        WriteFood(BrokenLine3);
        File.WriteAllBytes(CreateContentFile("French/drinks.txt", ""), NotUtf8);
        CreateContentFile("verbs.txt", VerbsWithId + "broken\n");

        var errors = Sync();

        Assert.Equal(
            ["verbs.txt", "French/drinks.txt", "French/food.txt", "Archive/old.txt"],
            errors.Select(error => error.Path).ToList());
    }

    [Fact]
    public void Run_DatabaseLockedByAnotherConnection_ReturnsNoErrors()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        using var lockHolder = LockDatabase();

        var errors = Sync();

        Assert.Empty(errors);
    }

    [Fact]
    public void Run_DatabaseLockedByAnotherConnection_StoresNoVocabulary()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        using (LockDatabase())
        {
            Sync();
        }

        Assert.Empty(Vocabularies());
    }

    [Fact]
    public void Run_AfterLockedRunAndLockReleased_StoresVocabulary()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        using (LockDatabase())
        {
            Sync();
        }

        Sync();

        Assert.Equal(FoodId, Assert.Single(Vocabularies()).FileId);
    }

    private IReadOnlyList<SyncError> Sync(params string[] newIds) =>
        ContentSync.Run(_store.Database, _store.Folder.Path, new ScriptedIds(newIds).Next);

    private SqliteConnection LockDatabase() => DatabaseLock.Hold(_store.Connection);

    private IReadOnlyList<VocabularyRow> Vocabularies() => SmartRows.Vocabularies(_store.Connection);

    private IReadOnlyList<CategoryRow> Categories() => SmartRows.Categories(_store.Connection);

    private IReadOnlyList<ExerciseRow> Exercises() => SmartRows.Exercises(_store.Connection);

    private ExerciseRow ExerciseWithId(long id) => Assert.Single(Exercises(), exercise => exercise.Id == id);

    private static (long Position, string Original, string Translation, bool IsRemoved) Summary(ExerciseRow exercise) =>
        (exercise.Position, exercise.Original, exercise.Translation, exercise.IsRemoved);

    private List<(long Position, string Original, string Translation, bool IsRemoved)> ExerciseLines() =>
        [.. Exercises().Select(Summary)];

    private List<(long Id, long Position, string Original, string Translation, bool IsRemoved)> ExerciseRowsWithIds() =>
        [.. Exercises().Select(exercise => (exercise.Id, exercise.Position, exercise.Original, exercise.Translation, exercise.IsRemoved))];

    private long ExerciseIdOf(string original) => Assert.Single(Exercises(), exercise => exercise.Original == original).Id;

    private IReadOnlyList<ExerciseDayRow> ExerciseDays() => SmartRows.ExerciseDays(_store.Connection);

    private ExerciseDayRow[] InsertDays(params ExerciseDayRow[] days)
    {
        foreach (var day in days)
        {
            SmartRows.InsertExerciseDay(_store.Connection, day);
        }

        return days;
    }

    private (long First, long Second) TwoExerciseIds()
    {
        var ids = Exercises().Select(exercise => exercise.Id).ToList();
        Assert.Equal(2, ids.Count);
        return (ids[0], ids[1]);
    }

    private long SyncSingleCat()
    {
        WriteFood("cat\tchat\n");
        Sync();
        return Assert.Single(Exercises()).Id;
    }

    private (long Cat, long Dog) SyncCatAndDog()
    {
        WriteFood(CatAndDog);
        Sync();
        return (ExerciseIdOf("cat"), ExerciseIdOf("dog"));
    }

    private void SyncWithoutCat()
    {
        WriteFood("dog\tchien\n");
        Sync();
    }

    private long SyncCatAndDogThenDeleteCat()
    {
        var (cat, _) = SyncCatAndDog();
        SyncWithoutCat();
        return cat;
    }

    private (long First, long Second) SyncSummerPair()
    {
        WriteFood(SummerPair);
        Sync();
        return TwoExerciseIds();
    }

    private (long Removed, long Live) SyncSummerPairThenDeleteEte()
    {
        var (first, second) = SyncSummerPair();
        WriteFood("summer\tl'été\n");
        Sync();
        return (first, second);
    }

    private long SyncFoodAndVerbs()
    {
        WriteFood(FoodWithoutId);
        CreateContentFile("French/verbs.txt", VerbsWithId);
        Sync();
        return ExerciseIdOf("cat");
    }

    private void SyncWithCatMovedToVerbs()
    {
        WriteFood("summer\tété\n");
        CreateContentFile("French/verbs.txt", VerbsWithId + "cat\tchat\n");
        Sync();
    }

    private void RewriteFoodKeepingWriteTime(string path, string lines)
    {
        var written = File.GetLastWriteTimeUtc(path);
        WriteFood(lines);
        File.SetLastWriteTimeUtc(path, written);
    }

    private string WriteFood(string lines) => CreateContentFile("French/food.txt", FoodHeader + lines);

    private string CreateContentFile(string relativePath, string content)
    {
        var path = Path.Combine("content", relativePath);
        var fullPath = Path.Combine(_store.Folder.Path, path);
        DateTime? previousWrite = File.Exists(fullPath) ? File.GetLastWriteTimeUtc(fullPath) : null;
        _store.Folder.CreateFolder(Path.GetDirectoryName(path)!);
        _store.Folder.CreateFile(Encoding.UTF8.GetBytes(content), path);
        if (previousWrite is { } written)
        {
            File.SetLastWriteTimeUtc(fullPath, written.AddSeconds(1));
        }

        return fullPath;
    }

    private IReadOnlyList<VocabularyRow> SyncThenMove(string from, string to)
    {
        CreateContentFile(from, FoodWithId);
        Sync();
        var synced = Vocabularies();
        MoveContentFile(from, to);
        Sync();
        return synced;
    }

    private void MoveContentFile(string from, string to)
    {
        var target = Path.Combine(_store.Folder.Path, "content", to);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Move(Path.Combine(_store.Folder.Path, "content", from), target);
    }
}
