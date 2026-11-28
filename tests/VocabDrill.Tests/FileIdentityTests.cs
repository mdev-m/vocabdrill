using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class FileIdentityTests : IDisposable
{
    private static readonly byte[] IdLine = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\n");

    private static readonly byte[] Bom = [0xEF, 0xBB, 0xBF];

    private static readonly DateTime PastTime = new(2024, 1, 15, 9, 30, 0, DateTimeKind.Utc);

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

    [Theory]
    [InlineData("cat\tchat\ndog\tchien\n", "# vocabdrill-id: 0b4d1e85\ncat\tchat\ndog\tchien\n")]
    [InlineData("cat\tchat\ndog\tchien", "# vocabdrill-id: 0b4d1e85\ncat\tchat\ndog\tchien")]
    [InlineData("\n", "# vocabdrill-id: 0b4d1e85\n\n")]
    [InlineData("cat\tchat\ndog\tchien\r\n", "# vocabdrill-id: 0b4d1e85\ncat\tchat\ndog\tchien\r\n")]
    [InlineData("cat\tchat\rdog\tchien\nfish\tpoisson\r\n", "# vocabdrill-id: 0b4d1e85\ncat\tchat\rdog\tchien\nfish\tpoisson\r\n")]
    public void EnsureId_FirstLineEndsWithLf_InsertsIdLineEndingWithLf(string content, string expected)
    {
        var path = _folder.CreateFile(content);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(Encoding.UTF8.GetBytes(expected), File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData("cat\tchat\r\ndog\tchien\r\n", "# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\ndog\tchien\r\n")]
    [InlineData("cat\tchat\r\ndog\tchien", "# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\ndog\tchien")]
    [InlineData("\r\n", "# vocabdrill-id: 0b4d1e85\r\n\r\n")]
    [InlineData("cat\tchat\r\ndog\tchien\n", "# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\ndog\tchien\n")]
    [InlineData("# animaux\r\ncat\tchat\nfish\tpoisson\n", "# vocabdrill-id: 0b4d1e85\r\n# animaux\r\ncat\tchat\nfish\tpoisson\n")]
    public void EnsureId_FirstLineEndsWithCrlf_InsertsIdLineEndingWithCrlf(string content, string expected)
    {
        var path = _folder.CreateFile(content);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(Encoding.UTF8.GetBytes(expected), File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData("", "# vocabdrill-id: 0b4d1e85\n")]
    [InlineData("cat\tchat", "# vocabdrill-id: 0b4d1e85\ncat\tchat")]
    [InlineData("cat\tchat\r", "# vocabdrill-id: 0b4d1e85\ncat\tchat\r")]
    [InlineData("cat\tchat\rdog\tchien", "# vocabdrill-id: 0b4d1e85\ncat\tchat\rdog\tchien")]
    public void EnsureId_FileWithoutLineEnding_InsertsIdLineEndingWithLf(string content, string expected)
    {
        var path = _folder.CreateFile(content);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(Encoding.UTF8.GetBytes(expected), File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData("", "# vocabdrill-id: 0b4d1e85\n")]
    [InlineData("cat\tchat", "# vocabdrill-id: 0b4d1e85\ncat\tchat")]
    [InlineData("cat\tchat\ndog\tchien\n", "# vocabdrill-id: 0b4d1e85\ncat\tchat\ndog\tchien\n")]
    [InlineData("cat\tchat\r\ndog\tchien\r\n", "# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\ndog\tchien\r\n")]
    public void EnsureId_FileWithBom_InsertsIdLineAfterBom(string content, string expectedAfterBom)
    {
        var path = _folder.CreateFileWithBom(content);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal([.. Bom, .. Encoding.UTF8.GetBytes(expectedAfterBom)], File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData("summer\tété\nboy\tgarçon\nfather\tpère\n")]
    [InlineData("  the coffee \t le  café  \n\n\tfish\tpoisson\t")]
    [InlineData("summer\tété\nfather\tpère\n")]
    [InlineData("cat\tchat\n﻿dog\tchien\n")]
    [InlineData("# animaux\n \ncat\tchat\n# vocabdrill\n")]
    [InlineData("dog chien\na\tb\tc\n")]
    public void EnsureId_FileWithoutId_PreservesOriginalBytesAfterIdLine(string content)
    {
        var original = Encoding.UTF8.GetBytes(content);
        var path = _folder.CreateFile(original);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal([.. Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\n"), .. original], File.ReadAllBytes(path));
    }

    [Fact]
    public void EnsureId_InvalidIdLineOnly_InsertsIdLineAndKeepsInvalidLine()
    {
        var path = _folder.CreateFile("# vocabdrill-id: 7F3A9C2E\ncat\tchat\n");

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(
            Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\n# vocabdrill-id: 7F3A9C2E\ncat\tchat\n"),
            File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData("cat\tchat\n")]
    [InlineData("")]
    public void EnsureId_FileWithoutId_ReturnsFoundNewId(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("0b4d1e85", found.Id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n")]
    [InlineData("cat\tchat\r\ndog\tchien\r\n  # vocabdrill-id: 7f3a9c2e \r\n")]
    [InlineData("﻿# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7F3A9C2E\n# vocabdrill-id: 7f3a9c2e")]
    public void EnsureId_FileWithId_ReturnsFoundExistingId(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n")]
    [InlineData("cat\tchat\r\ndog\tchien\r\n  # vocabdrill-id: 7f3a9c2e \r\n")]
    [InlineData("﻿# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7F3A9C2E\n# vocabdrill-id: 7f3a9c2e")]
    public void EnsureId_FileWithId_LeavesBytesUnchanged(string content)
    {
        var original = Encoding.UTF8.GetBytes(content);
        var path = _folder.CreateFile(original);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(original, File.ReadAllBytes(path));
    }

    [Fact]
    public void EnsureId_FileWithId_LeavesLastWriteTimeUnchanged()
    {
        var path = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n");
        File.SetLastWriteTimeUtc(path, PastTime);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(PastTime, File.GetLastWriteTimeUtc(path));
    }

    [MacOSFact]
    public void EnsureId_FileWithoutId_KeepsCreationTime()
    {
        var path = _folder.CreateFile("cat\tchat\n");
        File.SetCreationTimeUtc(path, PastTime);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(PastTime, File.GetCreationTimeUtc(path));
    }

    [Theory]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9 })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xC3, 0xA9, 0x74, 0xC3, 0x0A })]
    [InlineData(new byte[] { 0xFF, 0xFE, 0x63, 0x00, 0x61, 0x00, 0x74, 0x00, 0x09, 0x00, 0x63, 0x00, 0x68, 0x00, 0x61, 0x00, 0x74, 0x00 })]
    public void EnsureId_InvalidUtf8_ReturnsUnreadable(byte[] content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.IsType<IdResult.Unreadable>(result);
    }

    [Theory]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9 })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xC3, 0xA9, 0x74, 0xC3, 0x0A })]
    [InlineData(new byte[] { 0xFF, 0xFE, 0x63, 0x00, 0x61, 0x00, 0x74, 0x00, 0x09, 0x00, 0x63, 0x00, 0x68, 0x00, 0x61, 0x00, 0x74, 0x00 })]
    public void EnsureId_InvalidUtf8_LeavesBytesUnchanged(byte[] content)
    {
        var path = _folder.CreateFile(content);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(content, File.ReadAllBytes(path));
    }

    [Fact]
    public void EnsureId_FileNotFound_ReturnsUnreadable()
    {
        var path = _folder.CreateFile("cat\tchat\n");
        File.Delete(path);

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.IsType<IdResult.Unreadable>(result);
    }

    [Fact]
    public void EnsureId_FileNotFound_DoesNotCreateFile()
    {
        var path = _folder.CreateFile("cat\tchat\n");
        File.Delete(path);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.False(File.Exists(path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureId_FileWithoutReadPermission_ReturnsUnreadable()
    {
        var path = _folder.CreateFile("cat\tchat\n");
        File.SetUnixFileMode(path, UnixFileMode.UserWrite);

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.IsType<IdResult.Unreadable>(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureId_FileWithoutReadPermission_LeavesBytesUnchanged()
    {
        var original = Encoding.UTF8.GetBytes("cat\tchat\n");
        var path = _folder.CreateFile(original);
        File.SetUnixFileMode(path, UnixFileMode.UserWrite);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        Assert.Equal(original, File.ReadAllBytes(path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureId_FolderNotWritable_ReturnsMissing()
    {
        var folder = _folder.CreateFolder("animaux");
        var path = _folder.CreateFile("cat\tchat\n", Path.Combine("animaux", "file.txt"));
        _folder.MakeFolderReadOnly(folder);

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.IsType<IdResult.Missing>(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureId_FolderNotWritable_LeavesBytesUnchanged()
    {
        var folder = _folder.CreateFolder("animaux");
        var original = Encoding.UTF8.GetBytes("summer\tété\nboy\tgarçon\n");
        var path = _folder.CreateFile(original, Path.Combine("animaux", "file.txt"));
        _folder.MakeFolderReadOnly(folder);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(original, File.ReadAllBytes(path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureId_FolderNotWritable_LeavesNoOtherFileInFolder()
    {
        var folder = _folder.CreateFolder("animaux");
        var path = _folder.CreateFile("cat\tchat\n", Path.Combine("animaux", "file.txt"));
        _folder.MakeFolderReadOnly(folder);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal([path], Directory.GetFileSystemEntries(folder));
    }

    [Fact]
    public void EnsureId_FileWithoutId_LeavesNoOtherFileInFolder()
    {
        var folder = _folder.CreateFolder("animaux");
        var path = _folder.CreateFile("cat\tchat\n", Path.Combine("animaux", "file.txt"));

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal([path], Directory.GetFileSystemEntries(folder));
    }

    [Fact]
    public void EnsureId_LeftoverTemporaryFile_ReturnsFoundNewId()
    {
        _folder.CreateFolder("animaux");
        var path = _folder.CreateFile("cat\tchat\n", Path.Combine("animaux", "file.txt"));
        _folder.CreateFile([0x00, 0xFF, 0xC3, 0x0A, 0x7A], Path.Combine("animaux", ".file.txt.vocabdrill-tmp"));

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("0b4d1e85", found.Id);
    }

    [Fact]
    public void EnsureId_LeftoverTemporaryFile_InsertsIdLineBeforeOriginalBytes()
    {
        _folder.CreateFolder("animaux");
        var path = _folder.CreateFile("summer\tété\nboy\tgarçon\n", Path.Combine("animaux", "file.txt"));
        _folder.CreateFile([0x00, 0xFF, 0xC3, 0x0A, 0x7A], Path.Combine("animaux", ".file.txt.vocabdrill-tmp"));

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\nsummer\tété\nboy\tgarçon\n"), File.ReadAllBytes(path));
    }

    [Fact]
    public void EnsureId_LeftoverTemporaryFile_LeavesOnlyContentFileInFolder()
    {
        var folder = _folder.CreateFolder("animaux");
        var path = _folder.CreateFile("cat\tchat\n", Path.Combine("animaux", "file.txt"));
        _folder.CreateFile([0x00, 0xFF, 0xC3, 0x0A, 0x7A], Path.Combine("animaux", ".file.txt.vocabdrill-tmp"));

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal([path], Directory.GetFileSystemEntries(folder));
    }

    [Theory]
    [InlineData(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, "01234567")]
    [InlineData(new[] { 8, 9, 10, 11, 12, 13, 14, 15 }, "89abcdef")]
    [InlineData(new[] { 7, 15, 3, 10, 9, 12, 2, 14 }, "7f3a9c2e")]
    [InlineData(new[] { 0, 0, 0, 0, 0, 0, 0, 0 }, "00000000")]
    [InlineData(new[] { 15, 15, 15, 15, 15, 15, 15, 15 }, "ffffffff")]
    public void NewId_EightRandomValuesBelowSixteen_ReturnsLowercaseHexDigitPerValue(int[] values, string expected)
    {
        var random = new ScriptedRandom(16, values);

        var id = FileIdentity.NewId(random);

        Assert.Equal(expected, id);
    }
}
