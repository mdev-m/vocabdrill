using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class MenuBuilderTests : IDisposable
{
    private const string Exercises = "cat\tchat\nsummer\tété\n";

    private const string VerbsWithId = "# vocabdrill-id: 7f3a9c2e\ncat\tchat\n";

    private const string AnimalsWithId = "# vocabdrill-id: c1d2e3f4\ndog\tchien\n";

    private const string FoodWithId = "# vocabdrill-id: 9e8d7c6b\nsummer\tété\n";

    private static readonly byte[] NotUtf8 = [0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9, 0x0A];

    private static readonly DateTime January1 = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime February1 = new(2024, 2, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Scan_MenuOrderExample_ReturnsFilesWithoutCategoryThenCategoryDepthFirst()
    {
        CreateContentFile("zoo.txt");
        CreateContentFile("animals.txt");
        CreateContentFile("French/verbs.txt");
        CreateContentFile("French/a/basics.txt");
        CreateContentFile("French/b/food.txt");
        CreateContentFile("French/Advanced/subjunctive.txt");
        CreateContentFile("Archive/old.txt");
        _folder.CreateFolder("content/Empty");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries(
            [
                (null, "animals"),
                (null, "zoo"),
                ("French", "verbs"),
                ("French", "basics"),
                ("French", "subjunctive"),
                ("French", "food"),
            ],
            files);
    }

    [Fact]
    public void Scan_FileInSubfolder_ReturnsAbsolutePath()
    {
        CreateContentFile("French/a/basics.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        var file = Assert.Single(files);
        Assert.Equal(Path.Combine(_folder.Path, "content", "French", "a", "basics.txt"), file.Path);
    }

    [Fact]
    public void Scan_FileDirectlyInContent_ReturnsAbsolutePath()
    {
        CreateContentFile("zoo.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        var file = Assert.Single(files);
        Assert.Equal(Path.Combine(_folder.Path, "content", "zoo.txt"), file.Path);
    }

    [Fact]
    public void Scan_CategoryNameSortsBeforeFileWithoutCategory_ReturnsFileWithoutCategoryFirst()
    {
        CreateContentFile("zoo.txt");
        CreateContentFile("Animals/cat.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "zoo"), ("Animals", "cat")], files);
    }

    [Fact]
    public void Scan_SeveralCategories_ReturnsCategoriesSortedCaseInsensitively()
    {
        CreateContentFile("verbs/go.txt");
        CreateContentFile("Animals/cat.txt");
        CreateContentFile("food/bread.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([("Animals", "cat"), ("food", "bread"), ("verbs", "go")], files);
    }

    [Fact]
    public void Scan_FilesWithDifferentCase_ReturnsFilesSortedCaseInsensitively()
    {
        CreateContentFile("cherry.txt");
        CreateContentFile("Banana.txt");
        CreateContentFile("apple.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "apple"), (null, "Banana"), (null, "cherry")], files);
    }

    [Fact]
    public void Scan_NestedSubfolders_ReturnsOwnFilesThenEachSubfolderDepthFirst()
    {
        CreateContentFile("French/c/cat.txt");
        CreateContentFile("French/a/b/apple.txt");
        CreateContentFile("French/a/zoo.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([("French", "zoo"), ("French", "apple"), ("French", "cat")], files);
    }

    [Fact]
    public void Scan_UpperCaseTxtExtension_ReturnsNameWithoutExtension()
    {
        CreateContentFile("food.TXT");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "food")], files);
    }

    [Fact]
    public void Scan_FilesWithOtherExtensions_SkipsThem()
    {
        CreateContentFile("notes.md");
        CreateContentFile("cat.txt.bak");
        CreateContentFile("French/verbs.md");
        CreateContentFile("zoo.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "zoo")], files);
    }

    [Theory]
    [InlineData("Archive")]
    [InlineData("archive")]
    public void Scan_ArchiveFolder_SkipsItsFiles(string archive)
    {
        CreateContentFile(archive + "/old.txt");
        CreateContentFile(archive + "/2024/older.txt");
        CreateContentFile("zoo.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "zoo")], files);
    }

    [Theory]
    [InlineData("Archive")]
    [InlineData("archive")]
    public void ScanArchive_FilesInArchiveAndItsSubfolders_ReturnsTheirPaths(string archive)
    {
        var old = CreateContentFile(archive + "/old.txt");
        var older = CreateContentFile(archive + "/2024/older.txt");

        var files = MenuBuilder.ScanArchive(_folder.Path);

        Assert.Equal([older, old], files.Select(file => file.Path).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ScanArchive_FilesOutsideArchive_SkipsThem()
    {
        CreateContentFile("zoo.txt");
        CreateContentFile("French/verbs.txt");
        CreateContentFile("French/Archive/old.txt");
        var archived = CreateContentFile("Archive/food.txt");

        var files = MenuBuilder.ScanArchive(_folder.Path);

        Assert.Equal(archived, Assert.Single(files).Path);
    }

    [Fact]
    public void ScanArchive_FileInArchive_ReturnsNameWithoutExtension()
    {
        CreateContentFile("Archive/food.txt");

        var files = MenuBuilder.ScanArchive(_folder.Path);

        Assert.Equal("food", Assert.Single(files).Name);
    }

    [Fact]
    public void ScanArchive_HiddenFileAndNonTextFile_SkipsThem()
    {
        CreateContentFile("Archive/.food.txt");
        CreateContentFile("Archive/food.md");
        CreateContentFile("Archive/.old/food.txt");
        var visible = CreateContentFile("Archive/verbs.TXT");

        var files = MenuBuilder.ScanArchive(_folder.Path);

        Assert.Equal(visible, Assert.Single(files).Path);
    }

    [Fact]
    public void ScanArchive_NoArchiveFolder_ReturnsNoFiles()
    {
        CreateContentFile("zoo.txt");

        var files = MenuBuilder.ScanArchive(_folder.Path);

        Assert.Empty(files);
    }

    [Fact]
    public void ScanArchive_MissingContentFolder_ReturnsNoFiles()
    {
        var files = MenuBuilder.ScanArchive(_folder.Path);

        Assert.Empty(files);
    }

    [Fact]
    public void Scan_ArchiveFolderInsideCategory_ReturnsItsFiles()
    {
        CreateContentFile("French/Archive/old.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([("French", "old")], files);
    }

    [Fact]
    public void Scan_CategoryNameStartingWithArchive_ReturnsItsFiles()
    {
        CreateContentFile("Archives/old.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([("Archives", "old")], files);
    }

    [Fact]
    public void Scan_CategoryWithoutTxtFiles_HidesCategory()
    {
        _folder.CreateFolder("content/Empty");
        _folder.CreateFolder("content/French/a");
        CreateContentFile("Notes/notes.md");
        CreateContentFile("zoo.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "zoo")], files);
    }

    [Fact]
    public void Scan_CategoryWithFilesOnlyInSubfolder_ReturnsFilesUnderCategory()
    {
        CreateContentFile("French/a/basics.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([("French", "basics")], files);
    }

    [Fact]
    public void Scan_HiddenFiles_SkipsThem()
    {
        CreateContentFile(".hidden.txt");
        CreateContentFile("._cat.txt");
        CreateContentFile("French/._verbs.txt");
        CreateContentFile("French/verbs.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([("French", "verbs")], files);
    }

    [Fact]
    public void Scan_HiddenFolders_SkipsTheirFiles()
    {
        CreateContentFile(".git/x.txt");
        CreateContentFile("French/.cache/y.txt");
        CreateContentFile("French/verbs.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([("French", "verbs")], files);
    }

    [Fact]
    public void Scan_SymbolicLinksToFolders_DoesNotFollowThem()
    {
        CreateContentFile("French/verbs.txt");
        var french = Path.Combine(_folder.Path, "content", "French");
        _folder.CreateSymbolicLink("content/French/loop", french);
        _folder.CreateSymbolicLink("content/Link", french);

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([("French", "verbs")], files);
    }

    [Fact]
    public void Scan_SymbolicLinkToFile_ReturnsLink()
    {
        _folder.CreateFolder("content");
        var target = _folder.CreateFile(Exercises, "words.txt");
        _folder.CreateSymbolicLink("content/summer.txt", target);

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "summer")], files);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Scan_UnreadableCategoryFolder_SkipsItAndListsOtherFiles()
    {
        CreateContentFile("animals.txt");
        CreateContentFile("French/verbs.txt");
        CreateContentFile("Spanish/verbs.txt");
        _folder.MakeFolderUnreadable(Path.Combine(_folder.Path, "content", "Spanish"));

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "animals"), ("French", "verbs")], files);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Scan_UnreadableNestedFolder_SkipsItAndListsOtherFilesInCategory()
    {
        CreateContentFile("French/verbs.txt");
        CreateContentFile("French/a/basics.txt");
        CreateContentFile("French/b/food.txt");
        _folder.MakeFolderUnreadable(Path.Combine(_folder.Path, "content", "French", "a"));

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([("French", "verbs"), ("French", "food")], files);
    }

    [CaseSensitiveFileSystemFact]
    public void Scan_NamesEqualIgnoringCase_ReturnsThemInOrdinalOrder()
    {
        CreateContentFile("cat.txt");
        CreateContentFile("Cat.txt");
        CreateContentFile("bird.txt");
        CreateContentFile("dog.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "bird"), (null, "Cat"), (null, "cat"), (null, "dog")], files);
    }

    [Fact]
    public void Scan_NamesWithAccents_ReturnsThemInCultureInvariantOrder()
    {
        CreateContentFile("zèbre.txt");
        CreateContentFile("été.txt");
        CreateContentFile("ete.txt");
        CreateContentFile("fête.txt");

        var files = MenuBuilder.Scan(_folder.Path);

        AssertEntries([(null, "ete"), (null, "été"), (null, "fête"), (null, "zèbre")], files);
    }

    [Fact]
    public void Scan_MissingContentFolder_ReturnsNoFiles()
    {
        var files = MenuBuilder.Scan(_folder.Path);

        Assert.Empty(files);
    }

    [Fact]
    public void Scan_MissingContentFolder_CreatesContentFolder()
    {
        MenuBuilder.Scan(_folder.Path);

        Assert.True(Directory.Exists(Path.Combine(_folder.Path, "content")));
    }

    [Fact]
    public void Scan_ContentIsRegularFile_ReturnsNoFiles()
    {
        _folder.CreateFile(Exercises, "content");

        var files = MenuBuilder.Scan(_folder.Path);

        Assert.Empty(files);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Scan_MissingContentFolderInReadOnlyAppFolder_ReturnsNoFiles()
    {
        _folder.MakeFolderReadOnly(_folder.Path);

        var files = MenuBuilder.Scan(_folder.Path);

        Assert.Empty(files);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Scan_UnreadableContentFolder_ReturnsNoFiles()
    {
        CreateContentFile("zoo.txt");
        _folder.MakeFolderUnreadable(Path.Combine(_folder.Path, "content"));

        var files = MenuBuilder.Scan(_folder.Path);

        Assert.Empty(files);
    }

    [Fact]
    public void BuildRows_ThreeFiles_NumbersRowsFromOneInMenuOrder()
    {
        CreateContentFile("zoo.txt", VerbsWithId);
        CreateContentFile("animals.txt", AnimalsWithId);
        CreateContentFile("French/verbs.txt", FoodWithId);
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [], new ScriptedIds().Next);

        Assert.Equal([1, 2, 3], rows.Select(row => row.Number));
    }

    [Fact]
    public void BuildRows_ThreeFiles_KeepsFilesInGivenOrder()
    {
        CreateContentFile("zoo.txt", VerbsWithId);
        CreateContentFile("animals.txt", AnimalsWithId);
        CreateContentFile("French/verbs.txt", FoodWithId);
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [], new ScriptedIds().Next);

        Assert.Equal(files, rows.Select(row => row.File));
    }

    [Fact]
    public void BuildRows_NoFiles_ReturnsNoRows()
    {
        var rows = MenuBuilder.BuildRows([], [new StatisticsRecord("7f3a9c2e", 3, 600)], new ScriptedIds().Next);

        Assert.Empty(rows);
    }

    [Theory]
    [InlineData("cat\tchat\n\n# animals\ndog\tchien\n", 2)]
    [InlineData("cat\tchat\r\n\r\n# animals\r\ndog\tchien\r\n", 2)]
    [InlineData("cat\tchat\n   \ndog\tchien\n", 2)]
    [InlineData("cat\tchat\n\t\t\ndog\tchien\n", 2)]
    [InlineData("cat\tchat\n \t \r\ndog\tchien\n", 2)]
    [InlineData("  # x\ncat\tchat\n", 1)]
    [InlineData("C# language\tlangage C#\n", 1)]
    [InlineData("cat\tchat\ndog chien\n", 2)]
    [InlineData("cat\tchat\nsummer\tété", 2)]
    [InlineData("# vocabdrill-id: 7f3a9c2e\ncat\tchat\nsummer\tété\n", 2)]
    [InlineData("# vocabdrill-audio: cat.wav\ncat\tchat\n", 1)]
    [InlineData("# animals\n\n", 0)]
    [InlineData("", 0)]
    public void BuildRows_FileContent_ReturnsNumberOfExerciseLinesAsWords(string content, int words)
    {
        var rows = BuildRowsForSingleFile(content);

        Assert.Equal(words, Assert.Single(rows).Words);
    }

    [Theory]
    [InlineData("cat\tchat\n# x\n----\nnote\n----\ndog\tchien", 2)]
    [InlineData("----\nSome theory\n----\ncat\tchat\n", 1)]
    [InlineData("  ---- \nTheory\n\t----\ncat\tchat\n", 1)]
    [InlineData("cat\tchat\n----\nfirst\tpremier\n# not a comment\n----\n", 1)]
    [InlineData("cat\tchat\r\n----\r\nsummer\tété\r\n----\r\n", 1)]
    [InlineData("----\nOnly theory\n----\n", 0)]
    [InlineData("----\n----\n", 0)]
    public void BuildRows_FileWithNotesBlocks_DoesNotCountNotesOrDelimitersAsWords(string content, int words)
    {
        var rows = BuildRowsForSingleFile(content);

        Assert.Equal(words, Assert.Single(rows).Words);
    }

    [Fact]
    public void BuildRows_FileWithBom_ReturnsNumberOfExerciseLinesAsWords()
    {
        _folder.CreateFolder("content");
        _folder.CreateFileWithBom("cat\tchat\nsummer\tété\n", Path.Combine("content", "words.txt"));
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(2, Assert.Single(rows).Words);
    }

    [Fact]
    public void BuildRows_SymbolicLinkToFile_ReturnsNumberOfExerciseLinesInTargetAsWords()
    {
        _folder.CreateFolder("content");
        var target = _folder.CreateFile(Exercises, "words.txt");
        _folder.CreateSymbolicLink("content/summer.txt", target);
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(2, Assert.Single(rows).Words);
    }

    [Fact]
    public void BuildRows_FileNotUtf8_ReturnsZeroWords()
    {
        CreateContentFile("words.txt", NotUtf8);
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(0, Assert.Single(rows).Words);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void BuildRows_UnreadableFile_ReturnsZeroWords()
    {
        var path = CreateContentFile("words.txt", VerbsWithId);
        File.SetUnixFileMode(path, UnixFileMode.None);
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(0, Assert.Single(rows).Words);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void BuildRows_FileWithoutIdInReadOnlyFolder_ReturnsNumberOfExerciseLinesAsWords()
    {
        CreateContentFile("French/words.txt", "cat\tchat\nsummer\tété\n");
        _folder.MakeFolderReadOnly(Path.Combine(_folder.Path, "content", "French"));
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(2, Assert.Single(rows).Words);
    }

    [Fact]
    public void BuildRows_StatisticsRecordWithFileId_ReturnsItsFileCompletions()
    {
        CreateContentFile("verbs.txt", VerbsWithId);
        var files = MenuBuilder.Scan(_folder.Path);
        StatisticsRecord[] statistics = [new("c1d2e3f4", 5, 900), new("7f3a9c2e", 3, 600)];

        var rows = MenuBuilder.BuildRows(files, statistics, new ScriptedIds().Next);

        Assert.Equal(3, Assert.Single(rows).Completions);
    }

    [Fact]
    public void BuildRows_SeveralFilesWithStatistics_ReturnsEachFileItsOwnCompletions()
    {
        CreateContentFile("animals.txt", AnimalsWithId);
        CreateContentFile("verbs.txt", VerbsWithId);
        var files = MenuBuilder.Scan(_folder.Path);
        StatisticsRecord[] statistics = [new("7f3a9c2e", 3, 600), new("c1d2e3f4", 5, 900)];

        var rows = MenuBuilder.BuildRows(files, statistics, new ScriptedIds().Next);

        Assert.Equal([5, 3], rows.Select(row => row.Completions));
    }

    [Fact]
    public void BuildRows_NoStatisticsRecordWithFileId_ReturnsZeroCompletions()
    {
        CreateContentFile("verbs.txt", VerbsWithId);
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [new StatisticsRecord("c1d2e3f4", 5, 900)], new ScriptedIds().Next);

        Assert.Equal(0, Assert.Single(rows).Completions);
    }

    [Fact]
    public void BuildRows_FileWithoutId_InsertsNewIdLineAsFirstLine()
    {
        var path = CreateContentFile("a.txt", "cat\tchat\n");
        var files = MenuBuilder.Scan(_folder.Path);

        MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal("# vocabdrill-id: 0b4d1e85\ncat\tchat\n", File.ReadAllText(path));
    }

    [Fact]
    public void BuildRows_FileWithoutId_ReturnsZeroCompletions()
    {
        CreateContentFile("a.txt", "cat\tchat\n");
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [new StatisticsRecord("7f3a9c2e", 3, 600)], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(0, Assert.Single(rows).Completions);
    }

    [Fact]
    public void BuildRows_TwoFilesWithoutId_AssignsNewIdsInMenuOrder()
    {
        var animals = CreateContentFile("animals.txt", "cat\tchat\n");
        var verbs = CreateContentFile("French/verbs.txt", "summer\tété\n");
        var files = MenuBuilder.Scan(_folder.Path);

        MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.Equal(
            ["# vocabdrill-id: 0b4d1e85\ncat\tchat\n", "# vocabdrill-id: c1d2e3f4\nsummer\tété\n"],
            [File.ReadAllText(animals), File.ReadAllText(verbs)]);
    }

    [MacOSFact]
    public void BuildRows_CopyCreatedLater_ReturnsCompletionsForOriginalOnly()
    {
        CreateContentFileCreatedAt("verbs.txt", VerbsWithId, January1);
        CreateContentFileCreatedAt("a-verbs.txt", VerbsWithId, February1);
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [new StatisticsRecord("7f3a9c2e", 3, 600)], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([("a-verbs", 0), ("verbs", 3)], rows.Select(row => (row.File.Name, row.Completions)));
    }

    [MacOSFact]
    public void BuildRows_CopyCreatedLater_ReplacesIdInCopy()
    {
        CreateContentFileCreatedAt("verbs.txt", VerbsWithId, January1);
        var copy = CreateContentFileCreatedAt("a-verbs.txt", VerbsWithId, February1);
        var files = MenuBuilder.Scan(_folder.Path);

        MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal("# vocabdrill-id: 0b4d1e85\ncat\tchat\n", File.ReadAllText(copy));
    }

    [MacOSFact]
    public void BuildRows_DuplicateIdsWithEqualCreationTimes_ReturnsCompletionsForFirstInMenuOrderOnly()
    {
        CreateContentFileCreatedAt("zoo.txt", VerbsWithId, January1);
        CreateContentFileCreatedAt("French/verbs.txt", VerbsWithId, January1);
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [new StatisticsRecord("7f3a9c2e", 3, 600)], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([("zoo", 3), ("verbs", 0)], rows.Select(row => (row.File.Name, row.Completions)));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void BuildRows_UnreadableFileWithId_ReturnsZeroCompletions()
    {
        var path = CreateContentFile("verbs.txt", VerbsWithId);
        File.SetUnixFileMode(path, UnixFileMode.None);
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [new StatisticsRecord("7f3a9c2e", 3, 600)], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(0, Assert.Single(rows).Completions);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void BuildRows_UnreadableFileWithoutId_LeavesFileUnchanged()
    {
        var path = CreateContentFile("a.txt", "cat\tchat\n");
        File.SetUnixFileMode(path, UnixFileMode.None);
        var files = MenuBuilder.Scan(_folder.Path);

        MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);

        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        Assert.Equal("cat\tchat\n", File.ReadAllText(path));
    }

    [Fact]
    public void BuildRows_FileNotUtf8_LeavesFileUnchanged()
    {
        var path = CreateContentFile("words.txt", NotUtf8);
        var files = MenuBuilder.Scan(_folder.Path);

        MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(NotUtf8, File.ReadAllBytes(path));
    }

    [Fact]
    public void BuildRows_FileMovedToAnotherCategory_ReturnsSameCompletions()
    {
        var verbs = CreateContentFile("French/verbs.txt", VerbsWithId);
        _folder.CreateFolder("content/Spanish");
        File.Move(verbs, Path.Combine(_folder.Path, "content", "Spanish", "verbos.txt"));
        var files = MenuBuilder.Scan(_folder.Path);

        var rows = MenuBuilder.BuildRows(files, [new StatisticsRecord("7f3a9c2e", 3, 600)], new ScriptedIds().Next);

        var row = Assert.Single(rows);
        Assert.Equal(("Spanish", "verbos", 3), (row.File.Category, row.File.Name, row.Completions));
    }

    private IReadOnlyList<MenuRow> BuildRowsForSingleFile(string content)
    {
        CreateContentFile("words.txt", content);
        var files = MenuBuilder.Scan(_folder.Path);
        return MenuBuilder.BuildRows(files, [], new ScriptedIds("0b4d1e85").Next);
    }

    private string CreateContentFileCreatedAt(string relativePath, string content, DateTime creationTimeUtc)
    {
        var path = CreateContentFile(relativePath, content);
        File.SetCreationTimeUtc(path, creationTimeUtc);
        return path;
    }

    private string CreateContentFile(string relativePath, string content = Exercises) =>
        CreateContentFile(relativePath, Encoding.UTF8.GetBytes(content));

    private string CreateContentFile(string relativePath, byte[] bytes)
    {
        var path = Path.Combine("content", relativePath);
        _folder.CreateFolder(Path.GetDirectoryName(path)!);
        return _folder.CreateFile(bytes, path);
    }

    private static void AssertEntries(IEnumerable<(string? Category, string Name)> expected, IReadOnlyList<MenuFile> files) =>
        Assert.Equal(
            expected,
            files.Select(file => (file.Category, file.Name)),
            EqualityComparer<(string? Category, string Name)>.Default);
}
