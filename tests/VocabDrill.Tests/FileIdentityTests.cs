using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class FileIdentityTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void ReadId_IdLineFollowedByExercise_ReturnsId()
    {
        var path = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat");

        var id = FileIdentity.ReadId(path);

        Assert.Equal("7f3a9c2e", id);
    }

    [Theory]
    [InlineData("cat\tchat\n# vocabdrill-id: 7f3a9c2e\ndog\tchien")]
    [InlineData("cat\tchat\ndog\tchien\n# vocabdrill-id: 7f3a9c2e")]
    [InlineData("# animaux\n\ncat\tchat\n# vocabdrill-id: 7f3a9c2e\n")]
    public void ReadId_IdLineNotOnFirstLine_ReturnsId(string content)
    {
        var path = _folder.CreateFile(content);

        var id = FileIdentity.ReadId(path);

        Assert.Equal("7f3a9c2e", id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-id: 0b4d1e85\ncat\tchat", "7f3a9c2e")]
    [InlineData("# vocabdrill-id: 0b4d1e85\ncat\tchat\n# vocabdrill-id: 7f3a9c2e", "0b4d1e85")]
    public void ReadId_SeveralIdLines_ReturnsFirstId(string content, string expected)
    {
        var path = _folder.CreateFile(content);

        var id = FileIdentity.ReadId(path);

        Assert.Equal(expected, id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7F3A9C2E\n# vocabdrill-id: 0b4d1e85\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2\ncat\tchat\n# vocabdrill-id: 0b4d1e85")]
    [InlineData("# vocabdrill-id:7f3a9c2e\n# vocabdrill-id: 0b4d1e85")]
    [InlineData("# vocabdrill-id: 7f3a9c2e old\ncat\tchat\n\n# vocabdrill-id: 0b4d1e85")]
    public void ReadId_InvalidIdLineBeforeValidOne_ReturnsValidId(string content)
    {
        var path = _folder.CreateFile(content);

        var id = FileIdentity.ReadId(path);

        Assert.Equal("0b4d1e85", id);
    }

    [Fact]
    public void ReadId_FileWithBom_ReturnsId()
    {
        var path = _folder.CreateFileWithBom("# vocabdrill-id: 7f3a9c2e\ncat\tchat");

        var id = FileIdentity.ReadId(path);

        Assert.Equal("7f3a9c2e", id);
    }

    [Fact]
    public void ReadId_FileWithBomAndTwoIdLines_ReturnsIdOnFirstLine()
    {
        var path = _folder.CreateFileWithBom("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-id: 0b4d1e85\ncat\tchat");

        var id = FileIdentity.ReadId(path);

        Assert.Equal("7f3a9c2e", id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\r\ncat\tchat\r\n")]
    [InlineData("cat\tchat\r\n# vocabdrill-id: 7f3a9c2e\r\ndog\tchien\r\n")]
    [InlineData("cat\tchat\r\n# vocabdrill-id: 7f3a9c2e")]
    public void ReadId_CrlfLineEndings_ReturnsIdWithoutCarriageReturn(string content)
    {
        var path = _folder.CreateFile(content);

        var id = FileIdentity.ReadId(path);

        Assert.Equal("7f3a9c2e", id);
    }

    [Theory]
    [InlineData("   # vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2e   \ncat\tchat")]
    [InlineData("\t# vocabdrill-id: 7f3a9c2e\t\ncat\tchat")]
    [InlineData(" # vocabdrill-id: 7f3a9c2e \ncat\tchat")]
    [InlineData("cat\tchat\r\n  # vocabdrill-id: 7f3a9c2e \r\n")]
    public void ReadId_WhitespaceAroundIdLine_ReturnsId(string content)
    {
        var path = _folder.CreateFile(content);

        var id = FileIdentity.ReadId(path);

        Assert.Equal("7f3a9c2e", id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("cat\tchat")]
    [InlineData("# animaux\ncat\tchat\ndog\tchien")]
    [InlineData("the coffee\tle café\n# vocabdrill\n")]
    public void ReadId_NoIdLine_ReturnsNull(string content)
    {
        var path = _folder.CreateFile(content);

        var id = FileIdentity.ReadId(path);

        Assert.Null(id);
    }

    [Fact]
    public void ReadId_BomOnly_ReturnsNull()
    {
        var path = _folder.CreateFileWithBom("");

        var id = FileIdentity.ReadId(path);

        Assert.Null(id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7F3A9C2E\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9C2e\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2e1\ncat\tchat")]
    [InlineData("# vocabdrill-id: \ncat\tchat")]
    [InlineData("# vocabdrill-id:7f3a9c2e\ncat\tchat")]
    [InlineData("#vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id:  7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id:\t7f3a9c2e\ncat\tchat")]
    [InlineData("#  vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id 7f3a9c2e\ncat\tchat")]
    [InlineData("# VocabDrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-ID: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2e old\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a 9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2g\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2٣\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2ｅ\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2é\ncat\tchat")]
    [InlineData("## vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# note # vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("cat\tchat # vocabdrill-id: 7f3a9c2e")]
    [InlineData("id\t# vocabdrill-id: 7f3a9c2e")]
    public void ReadId_InvalidIdLineOnly_ReturnsNull(string content)
    {
        var path = _folder.CreateFile(content);

        var id = FileIdentity.ReadId(path);

        Assert.Null(id);
    }

    [Theory]
    [InlineData("dog chien\n# vocabdrill-id: 7f3a9c2e")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\na\tb\tc")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n")]
    [InlineData("# vocabdrill-id: 7f3a9c2e")]
    public void ReadId_FileWithoutValidExercises_ReturnsId(string content)
    {
        var path = _folder.CreateFile(content);

        var id = FileIdentity.ReadId(path);

        Assert.Equal("7f3a9c2e", id);
    }
}
