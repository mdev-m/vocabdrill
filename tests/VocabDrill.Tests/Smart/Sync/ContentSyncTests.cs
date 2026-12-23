using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class ContentSyncTests : IDisposable
{
    private const string FoodId = "7f3a9c2e";

    private const string VerbsId = "c1d2e3f4";

    private const string NewId = "0b4d1e85";

    private const string FoodWithId = "# vocabdrill-id: 7f3a9c2e\ncat\tchat\nsummer\tété\n";

    private const string VerbsWithId = "# vocabdrill-id: c1d2e3f4\nto eat\tmanger\n";

    private const string FoodWithoutId = "cat\tchat\nsummer\tété\n";

    private static readonly byte[] NotUtf8 = [0x23, 0x20, 0xE9, 0x74, 0xE9, 0x0A];

    private static readonly FixedTimeProvider Clock = new(
        new DateTimeOffset(2026, 12, 23, 14, 30, 5, TimeSpan.Zero),
        TimeZoneInfo.Utc);

    private readonly TemporaryFolder _folder = new();

    private readonly SmartDatabase _database;

    public ContentSyncTests()
    {
        _database = Assert.IsType<DatabaseOpen.Opened>(SmartDatabase.Open(_folder.Path, Clock)).Database;
    }

    public void Dispose()
    {
        _database.Dispose();
        _folder.Dispose();
    }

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
        var categoryId = SmartRows.InsertCategory(_database.Connection, "french");
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Single(Categories());
        Assert.Equal(categoryId, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_CategoryNameDifferingOnlyInNormalizationForm_ReusesCategory()
    {
        var categoryId = SmartRows.InsertCategory(_database.Connection, "Franc\u0327ais");
        CreateContentFile("Fran\u00E7ais/food.txt", FoodWithId);

        Sync();

        Assert.Single(Categories());
        Assert.Equal(categoryId, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_CategoryNameDifferingOnlyInCase_TakesFolderSpelling()
    {
        SmartRows.InsertCategory(_database.Connection, "french");
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.Equal("French", Assert.Single(Categories()).Name);
    }

    [Fact]
    public void Run_FolderNamedCombined_LinksVocabularyToOrdinaryCategory()
    {
        var combinedId = SmartRows.InsertCombinedCategory(_database.Connection);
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
        File.WriteAllBytes(Path.Combine(_folder.Path, "content", "French", "meals.txt"), NotUtf8);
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
        CreateContentFile("french/food.txt", FoodWithId);
        Sync();

        MoveContentFile("french/food.txt", "Archive/French/food.txt");
        Sync();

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
        _folder.MakeFileReadOnly(Path.Combine("content", "French", "food.txt"));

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
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        var id = Assert.Single(Vocabularies()).Id;

        MoveContentFile("French/food.txt", "French/meals.txt");
        Sync();

        Assert.Equal(id, Assert.Single(Vocabularies()).Id);
    }

    [Fact]
    public void Run_FileRenamed_UpdatesName()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        MoveContentFile("French/food.txt", "French/meals.txt");
        Sync();

        Assert.Equal("meals", Assert.Single(Vocabularies()).Name);
    }

    [Fact]
    public void Run_FileRenamed_UpdatesPath()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        MoveContentFile("French/food.txt", "French/meals.txt");
        Sync();

        Assert.Equal("French/meals.txt", Assert.Single(Vocabularies()).Path);
    }

    [Fact]
    public void Run_FileMovedToOtherCategory_KeepsVocabularyId()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        var id = Assert.Single(Vocabularies()).Id;

        MoveContentFile("French/food.txt", "Advanced/food.txt");
        Sync();

        Assert.Equal(id, Assert.Single(Vocabularies()).Id);
    }

    [Fact]
    public void Run_FileMovedToOtherCategory_LinksVocabularyToNewCategory()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        MoveContentFile("French/food.txt", "Advanced/food.txt");
        Sync();

        var advanced = Assert.Single(Categories(), category => category.Name == "Advanced");
        Assert.Equal(advanced.Id, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileMovedToContentRoot_ClearsCategory()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        MoveContentFile("French/food.txt", "food.txt");
        Sync();

        Assert.Null(Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileMovedIntoArchive_KeepsVocabularyId()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        var id = Assert.Single(Vocabularies()).Id;

        MoveContentFile("French/food.txt", "Archive/food.txt");
        Sync();

        Assert.Equal(id, Assert.Single(Vocabularies()).Id);
    }

    [Fact]
    public void Run_FileMovedIntoArchive_MarksVocabularyArchived()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        MoveContentFile("French/food.txt", "Archive/food.txt");
        Sync();

        Assert.True(Assert.Single(Vocabularies()).IsArchived);
    }

    [Fact]
    public void Run_FileMovedIntoArchive_KeepsCategory()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        var categoryId = Assert.Single(Vocabularies()).CategoryId;

        MoveContentFile("French/food.txt", "Archive/food.txt");
        Sync();

        Assert.NotNull(categoryId);
        Assert.Equal(categoryId, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileMovedIntoArchive_UpdatesPath()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();

        MoveContentFile("French/food.txt", "Archive/food.txt");
        Sync();

        Assert.Equal("Archive/food.txt", Assert.Single(Vocabularies()).Path);
    }

    [Fact]
    public void Run_FileMovedOutOfArchive_ClearsArchived()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        MoveContentFile("French/food.txt", "Archive/food.txt");
        Sync();

        MoveContentFile("Archive/food.txt", "French/food.txt");
        Sync();

        Assert.False(Assert.Single(Vocabularies()).IsArchived);
    }

    [Fact]
    public void Run_FileMovedOutOfArchive_LinksVocabularyToCategoryOfNewFolder()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        MoveContentFile("French/food.txt", "Archive/food.txt");
        Sync();

        MoveContentFile("Archive/food.txt", "Advanced/food.txt");
        Sync();

        var advanced = Assert.Single(Categories(), category => category.Name == "Advanced");
        Assert.Equal(advanced.Id, Assert.Single(Vocabularies()).CategoryId);
    }

    [Fact]
    public void Run_FileMovedOutOfArchiveToContentRoot_ClearsCategory()
    {
        CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        MoveContentFile("French/food.txt", "Archive/food.txt");
        Sync();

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
    public void Run_FileDeleted_KeepsExercisesOfVocabulary()
    {
        var path = CreateContentFile("French/food.txt", FoodWithId);
        Sync();
        SmartRows.InsertExercise(_database.Connection, Assert.Single(Vocabularies()).Id, "cat", "chat");

        File.Delete(path);
        Sync();

        Assert.Equal(1, SqliteFile.Scalar(_database.Connection, "SELECT COUNT(*) FROM Exercise"));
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
        SmartRows.InsertCombinedVocabulary(_database.Connection, "cat + summer");
        CreateContentFile("French/food.txt", FoodWithId);

        Sync();

        Assert.False(Assert.Single(Vocabularies(), vocabulary => vocabulary.IsCombined).IsMissing);
    }

    private IReadOnlyList<SyncError> Sync(params string[] newIds) =>
        ContentSync.Run(_database, _folder.Path, new ScriptedIds(newIds).Next);

    private IReadOnlyList<VocabularyRow> Vocabularies() => SmartRows.Vocabularies(_database.Connection);

    private IReadOnlyList<CategoryRow> Categories() => SmartRows.Categories(_database.Connection);

    private string CreateContentFile(string relativePath, string content)
    {
        var path = Path.Combine("content", relativePath);
        _folder.CreateFolder(Path.GetDirectoryName(path)!);
        return _folder.CreateFile(Encoding.UTF8.GetBytes(content), path);
    }

    private void MoveContentFile(string from, string to)
    {
        var target = Path.Combine(_folder.Path, "content", to);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Move(Path.Combine(_folder.Path, "content", from), target);
    }
}
