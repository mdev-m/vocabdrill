using System.Runtime.Versioning;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class MenuBuilderTests : IDisposable
{
    private const string Exercises = "cat\tchat\nsummer\tété\n";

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

    private void CreateContentFile(string relativePath)
    {
        var path = Path.Combine("content", relativePath);
        _folder.CreateFolder(Path.GetDirectoryName(path)!);
        _folder.CreateFile(Exercises, path);
    }

    private static void AssertEntries(IEnumerable<(string? Category, string Name)> expected, IReadOnlyList<MenuFile> files) =>
        Assert.Equal(
            expected,
            files.Select(file => (file.Category, file.Name)),
            EqualityComparer<(string? Category, string Name)>.Default);
}
