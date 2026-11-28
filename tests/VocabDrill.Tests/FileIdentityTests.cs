using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class FileIdentityTests : IDisposable
{
    private static readonly byte[] IdLine = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\n");

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void ReadId_IdLineFollowedByExercise_ReturnsFoundId()
    {
        var path = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat");

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Theory]
    [InlineData("cat\tchat\n# vocabdrill-id: 7f3a9c2e\ndog\tchien")]
    [InlineData("cat\tchat\ndog\tchien\n# vocabdrill-id: 7f3a9c2e")]
    [InlineData("# animaux\n\ncat\tchat\n# vocabdrill-id: 7f3a9c2e\n")]
    public void ReadId_IdLineNotOnFirstLine_ReturnsFoundId(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-id: 0b4d1e85\ncat\tchat", "7f3a9c2e")]
    [InlineData("# vocabdrill-id: 0b4d1e85\ncat\tchat\n# vocabdrill-id: 7f3a9c2e", "0b4d1e85")]
    public void ReadId_SeveralIdLines_ReturnsFoundFirstId(string content, string expected)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal(expected, found.Id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7F3A9C2E\n# vocabdrill-id: 0b4d1e85\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2\ncat\tchat\n# vocabdrill-id: 0b4d1e85")]
    [InlineData("# vocabdrill-id:7f3a9c2e\n# vocabdrill-id: 0b4d1e85")]
    [InlineData("# vocabdrill-id: 7f3a9c2e old\ncat\tchat\n\n# vocabdrill-id: 0b4d1e85")]
    public void ReadId_InvalidIdLineBeforeValidOne_ReturnsFoundValidId(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("0b4d1e85", found.Id);
    }

    [Fact]
    public void ReadId_FileWithBom_ReturnsFoundId()
    {
        var path = _folder.CreateFileWithBom("# vocabdrill-id: 7f3a9c2e\ncat\tchat");

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Fact]
    public void ReadId_FileWithBomAndTwoIdLines_ReturnsFoundIdOnFirstLine()
    {
        var path = _folder.CreateFileWithBom("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-id: 0b4d1e85\ncat\tchat");

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\r\ncat\tchat\r\n")]
    [InlineData("cat\tchat\r\n# vocabdrill-id: 7f3a9c2e\r\ndog\tchien\r\n")]
    [InlineData("cat\tchat\r\n# vocabdrill-id: 7f3a9c2e")]
    public void ReadId_CrlfLineEndings_ReturnsFoundIdWithoutCarriageReturn(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Theory]
    [InlineData("   # vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2e   \ncat\tchat")]
    [InlineData("\t# vocabdrill-id: 7f3a9c2e\t\ncat\tchat")]
    [InlineData(" # vocabdrill-id: 7f3a9c2e \ncat\tchat")]
    [InlineData("cat\tchat\r\n  # vocabdrill-id: 7f3a9c2e \r\n")]
    public void ReadId_WhitespaceAroundIdLine_ReturnsFoundId(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("cat\tchat")]
    [InlineData("# animaux\ncat\tchat\ndog\tchien")]
    [InlineData("the coffee\tle café\n# vocabdrill\n")]
    public void ReadId_NoIdLine_ReturnsMissing(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Missing>(result);
    }

    [Fact]
    public void ReadId_BomOnly_ReturnsMissing()
    {
        var path = _folder.CreateFileWithBom("");

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Missing>(result);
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
    public void ReadId_InvalidIdLineOnly_ReturnsMissing(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Missing>(result);
    }

    [Theory]
    [InlineData("dog chien\n# vocabdrill-id: 7f3a9c2e")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\na\tb\tc")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n")]
    [InlineData("# vocabdrill-id: 7f3a9c2e")]
    public void ReadId_FileWithoutValidExercises_ReturnsFoundId(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Theory]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9 })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xC3, 0xA9, 0x74, 0xC3 })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xA9, 0x74, 0xC3, 0xA9 })]
    public void ReadId_InvalidUtf8AfterIdLine_ReturnsUnreadable(byte[] invalidLine)
    {
        var path = _folder.CreateFile([.. IdLine, .. invalidLine]);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Unreadable>(result);
    }

    [Theory]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9, 0x0A })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xC3, 0xA9, 0x74, 0xC3, 0x0A })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xA9, 0x74, 0xC3, 0xA9, 0x0A })]
    public void ReadId_InvalidUtf8BeforeIdLine_ReturnsUnreadable(byte[] invalidLine)
    {
        var path = _folder.CreateFile([.. invalidLine, .. IdLine]);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Unreadable>(result);
    }

    [Fact]
    public void ReadId_InvalidUtf8WithoutIdLine_ReturnsUnreadable()
    {
        var path = _folder.CreateFile([0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9]);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Unreadable>(result);
    }

    [Fact]
    public void ReadId_Utf16LittleEndianWithBomAndIdLine_ReturnsUnreadable()
    {
        var path = _folder.CreateFile([0xFF, 0xFE, .. Encoding.Unicode.GetBytes("# vocabdrill-id: 7f3a9c2e\ncat\tchat")]);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Unreadable>(result);
    }

    [Fact]
    public void ReadId_ValidUtf8ReplacementCharacter_ReturnsFoundId()
    {
        var path = _folder.CreateFile("summer\t\uFFFDt\uFFFD\n# vocabdrill-id: 7f3a9c2e");

        var result = FileIdentity.ReadId(path);

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Fact]
    public void ReadId_FileNotFound_ReturnsUnreadable()
    {
        var path = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat");
        File.Delete(path);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Unreadable>(result);
    }

    [Fact]
    public void ReadId_FolderNotFound_ReturnsUnreadable()
    {
        var folder = _folder.CreateFolder("animaux");
        var path = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat", Path.Combine("animaux", "file.txt"));
        Directory.Delete(folder, recursive: true);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Unreadable>(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void ReadId_FileWithoutReadPermission_ReturnsUnreadable()
    {
        var path = _folder.CreateUnreadableFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat");

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Unreadable>(result);
    }
}
