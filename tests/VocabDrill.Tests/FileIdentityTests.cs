using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class FileIdentityTests : IDisposable
{
    private static readonly byte[] IdLine = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\n");

    private static readonly byte[] Bom = [0xEF, 0xBB, 0xBF];

    private static readonly DateTime PastTime = new(2024, 1, 15, 9, 30, 0, DateTimeKind.Utc);

    private static readonly string[] ScriptedNewIds = ["0b4d1e85", "c1d2e3f4"];

    private static readonly DateTime January1 = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime February1 = new(2024, 2, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime March1 = new(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc);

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

    [Fact]
    public void EnsureUniqueIds_EmptyList_ReturnsEmptyList()
    {
        var results = FileIdentity.EnsureUniqueIds([], new ScriptedIds("0b4d1e85").Next);

        Assert.Empty(results);
    }

    [Fact]
    public void EnsureUniqueIds_FileWithoutId_InsertsIdLineAsFirstLine()
    {
        var path = _folder.CreateFile("cat\tchat\ndog\tchien\n", "a.txt");

        FileIdentity.EnsureUniqueIds([path], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\ndog\tchien\n"), File.ReadAllBytes(path));
    }

    [Fact]
    public void EnsureUniqueIds_FileWithoutId_ReturnsFoundNewId()
    {
        var path = _folder.CreateFile("cat\tchat\n", "a.txt");

        var results = FileIdentity.EnsureUniqueIds([path], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Found("0b4d1e85")], results);
    }

    [Fact]
    public void EnsureUniqueIds_DistinctIds_ReturnsFoundExistingIdsInInputOrder()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var animals = _folder.CreateFile("dog\tchien\n# vocabdrill-id: 0b4d1e85\n", "animals.txt");

        var results = FileIdentity.EnsureUniqueIds([verbs, animals], new ScriptedIds("c1d2e3f4").Next);

        Assert.Equal([new IdResult.Found("7f3a9c2e"), new IdResult.Found("0b4d1e85")], results);
    }

    [Fact]
    public void EnsureUniqueIds_DistinctIds_LeavesBytesUnchanged()
    {
        var verbsBytes = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n");
        var animalsBytes = Encoding.UTF8.GetBytes("dog\tchien\r\n# vocabdrill-id: 0b4d1e85\r\n");
        var verbs = _folder.CreateFile(verbsBytes, "verbs.txt");
        var animals = _folder.CreateFile(animalsBytes, "animals.txt");

        FileIdentity.EnsureUniqueIds([verbs, animals], new ScriptedIds("c1d2e3f4").Next);

        Assert.Equal(verbsBytes, File.ReadAllBytes(verbs));
        Assert.Equal(animalsBytes, File.ReadAllBytes(animals));
    }

    [MacOSFact]
    public void EnsureUniqueIds_CopyCreatedLater_ReturnsNewIdForCopyOnly()
    {
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt", February1);

        var results = FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Found("0b4d1e85"), new IdResult.Found("7f3a9c2e")], results);
    }

    [MacOSFact]
    public void EnsureUniqueIds_CopyCreatedLater_ReplacesIdInCopy()
    {
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt", February1);

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\n"), File.ReadAllBytes(copy));
    }

    [MacOSFact]
    public void EnsureUniqueIds_CopyCreatedLater_LeavesOriginalBytesUnchanged()
    {
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt", February1);

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n"), File.ReadAllBytes(verbs));
    }

    [MacOSFact]
    public void EnsureUniqueIds_CopyCreatedLater_KeepsCreationTimeOfCopy()
    {
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt", February1);

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(February1, File.GetCreationTimeUtc(copy));
    }

    [MacOSFact]
    public void EnsureUniqueIds_CopyCreatedLater_LeavesNoOtherFileInFolder()
    {
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt", February1);

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([copy, verbs], Directory.GetFileSystemEntries(_folder.Path).Order(StringComparer.Ordinal));
    }

    [MacOSFact]
    public void EnsureUniqueIds_ThreeFilesSharingId_EarliestCreatedKeepsId()
    {
        var first = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt", March1);
        var second = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "b.txt", January1);
        var third = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt", February1);

        var results = FileIdentity.EnsureUniqueIds([first, second, third], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.Equal(new IdResult.Found("7f3a9c2e"), results[1]);
    }

    [MacOSFact]
    public void EnsureUniqueIds_ThreeFilesSharingId_ReturnsDistinctNewIdsForOthers()
    {
        var first = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt", March1);
        var second = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "b.txt", January1);
        var third = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt", February1);

        var results = FileIdentity.EnsureUniqueIds([first, second, third], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.Equal(["0b4d1e85", "c1d2e3f4"], FoundIds(results[0], results[2]));
    }

    [MacOSFact]
    public void EnsureUniqueIds_ThreeFilesSharingId_WritesReturnedIdsToFiles()
    {
        var first = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt", March1);
        var second = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "b.txt", January1);
        var third = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt", February1);

        var results = FileIdentity.EnsureUniqueIds([first, second, third], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.Equal(results, [FileIdentity.ReadId(first), FileIdentity.ReadId(second), FileIdentity.ReadId(third)]);
    }

    [MacOSFact]
    public void EnsureUniqueIds_TwoDuplicateGroups_EarliestCreatedOfEachGroupKeepsId()
    {
        var a = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt", February1);
        var b = CreateFileCreatedAt("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "b.txt", January1);
        var c = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt", January1);
        var d = CreateFileCreatedAt("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "d.txt", February1);

        var results = FileIdentity.EnsureUniqueIds([a, b, c, d], new ScriptedIds("c1d2e3f4", "5a6b7c8d").Next);

        Assert.Equal([new IdResult.Found("0b4d1e85"), new IdResult.Found("7f3a9c2e")], [results[1], results[2]]);
    }

    [MacOSFact]
    public void EnsureUniqueIds_TwoDuplicateGroups_ReturnsDistinctNewIdsForOthers()
    {
        var a = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt", February1);
        var b = CreateFileCreatedAt("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "b.txt", January1);
        var c = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt", January1);
        var d = CreateFileCreatedAt("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "d.txt", February1);

        var results = FileIdentity.EnsureUniqueIds([a, b, c, d], new ScriptedIds("c1d2e3f4", "5a6b7c8d").Next);

        Assert.Equal(["5a6b7c8d", "c1d2e3f4"], FoundIds(results[0], results[3]));
    }

    [MacOSFact]
    public void EnsureUniqueIds_MissingAndDuplicateInOneScan_EarliestCreatedKeepsId()
    {
        var a = CreateFileCreatedAt("cat\tchat\n", "a.txt", January1);
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "a-verbs.txt", February1);
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt", January1);

        var results = FileIdentity.EnsureUniqueIds([a, copy, verbs], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.Equal(new IdResult.Found("7f3a9c2e"), results[2]);
    }

    [MacOSFact]
    public void EnsureUniqueIds_MissingAndDuplicateInOneScan_ReturnsDistinctNewIds()
    {
        var a = CreateFileCreatedAt("cat\tchat\n", "a.txt", January1);
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "a-verbs.txt", February1);
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt", January1);

        var results = FileIdentity.EnsureUniqueIds([a, copy, verbs], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.Equal(["0b4d1e85", "c1d2e3f4"], FoundIds(results[0], results[1]));
    }

    [MacOSFact]
    public void EnsureUniqueIds_MissingAndDuplicateInOneScan_WritesReturnedIdsToFiles()
    {
        var a = CreateFileCreatedAt("cat\tchat\n", "a.txt", January1);
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "a-verbs.txt", February1);
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt", January1);

        var results = FileIdentity.EnsureUniqueIds([a, copy, verbs], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.Equal(results, [FileIdentity.ReadId(a), FileIdentity.ReadId(copy), FileIdentity.ReadId(verbs)]);
    }

    [MacOSFact]
    public void EnsureUniqueIds_EqualCreationTimes_FirstInInputOrderKeepsId()
    {
        var animals = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "animals.txt", January1);
        var zoo = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "zoo.txt", January1);

        var results = FileIdentity.EnsureUniqueIds([zoo, animals], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Found("7f3a9c2e"), new IdResult.Found("0b4d1e85")], results);
    }

    [MacOSFact]
    public void EnsureUniqueIds_EqualCreationTimes_ReplacesIdInLaterInInputOrder()
    {
        var animals = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "animals.txt", January1);
        var zoo = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "zoo.txt", January1);

        FileIdentity.EnsureUniqueIds([zoo, animals], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\n"), File.ReadAllBytes(animals));
        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n"), File.ReadAllBytes(zoo));
    }

    [MacOSFact]
    public void EnsureUniqueIds_EarlierCreatedLaterInInputOrder_EarlierCreatedKeepsId()
    {
        var zoo = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "zoo.txt", January1);
        var animals = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "animals.txt", February1);
        var basics = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "basics.txt", February1);

        var results = FileIdentity.EnsureUniqueIds([animals, basics, zoo], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.Equal(new IdResult.Found("7f3a9c2e"), results[2]);
    }

    [Fact]
    public void EnsureUniqueIds_NewIdTakenByLaterFile_ReturnsNextNewId()
    {
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        var results = FileIdentity.EnsureUniqueIds([a, verbs], new ScriptedIds("7f3a9c2e", "0b4d1e85").Next);

        Assert.Equal([new IdResult.Found("0b4d1e85"), new IdResult.Found("7f3a9c2e")], results);
    }

    [Fact]
    public void EnsureUniqueIds_NewIdTakenByEarlierFile_ReturnsNextNewId()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");
        var a = _folder.CreateFile("cat\tchat\n", "z.txt");

        var results = FileIdentity.EnsureUniqueIds([verbs, a], new ScriptedIds("7f3a9c2e", "0b4d1e85").Next);

        Assert.Equal([new IdResult.Found("7f3a9c2e"), new IdResult.Found("0b4d1e85")], results);
    }

    [Fact]
    public void EnsureUniqueIds_NewIdTakenByLaterFile_WritesNextNewId()
    {
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        FileIdentity.EnsureUniqueIds([a, verbs], new ScriptedIds("7f3a9c2e", "0b4d1e85").Next);

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\n"), File.ReadAllBytes(a));
    }

    [Fact]
    public void EnsureUniqueIds_NewIdAssignedEarlierInScan_ReturnsDistinctNewIds()
    {
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");
        var b = _folder.CreateFile("dog\tchien\n", "b.txt");

        var results = FileIdentity.EnsureUniqueIds([a, b], new ScriptedIds("0b4d1e85", "0b4d1e85", "c1d2e3f4").Next);

        Assert.Equal(["0b4d1e85", "c1d2e3f4"], FoundIds(results[0], results[1]));
    }

    [MacOSFact]
    public void EnsureUniqueIds_NewIdForDuplicateTakenByOtherFile_ReturnsNextNewId()
    {
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt", February1);
        var animals = CreateFileCreatedAt("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "animals.txt", February1);
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);

        var results = FileIdentity.EnsureUniqueIds([copy, animals, verbs], new ScriptedIds("0b4d1e85", "7f3a9c2e", "c1d2e3f4").Next);

        Assert.Equal(
            [new IdResult.Found("c1d2e3f4"), new IdResult.Found("0b4d1e85"), new IdResult.Found("7f3a9c2e")],
            results);
    }

    [Fact]
    public void EnsureUniqueIds_UnreadableFileInList_ReturnsUnreadableAndProcessesOthers()
    {
        var invalid = _folder.CreateFile([0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9], "invalid.txt");
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");

        var results = FileIdentity.EnsureUniqueIds([invalid, a], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Unreadable(), new IdResult.Found("0b4d1e85")], results);
    }

    [Fact]
    public void EnsureUniqueIds_UnreadableFileInList_LeavesItsBytesUnchanged()
    {
        byte[] original = [0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9];
        var invalid = _folder.CreateFile(original, "invalid.txt");
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");

        FileIdentity.EnsureUniqueIds([invalid, a], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(original, File.ReadAllBytes(invalid));
    }

    [Fact]
    public void EnsureUniqueIds_FileNotFoundInList_ReturnsUnreadable()
    {
        var gone = _folder.CreateFile("cat\tchat\n", "gone.txt");
        File.Delete(gone);
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        var results = FileIdentity.EnsureUniqueIds([gone, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Unreadable(), new IdResult.Found("7f3a9c2e")], results);
    }

    [MacOSFact]
    public void EnsureUniqueIds_UnreadableFileWithSameIdCreatedEarlier_OtherFileKeepsId()
    {
        var invalid = CreateFileCreatedAt([.. IdLine, 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9], "invalid.txt", January1);
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt", February1);

        var results = FileIdentity.EnsureUniqueIds([invalid, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Unreadable(), new IdResult.Found("7f3a9c2e")], results);
    }

    [MacOSFact]
    public void EnsureUniqueIds_UnreadableFileWithSameIdCreatedEarlier_LeavesBothFilesUnchanged()
    {
        byte[] invalidBytes = [.. IdLine, 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9];
        var verbsBytes = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n");
        var invalid = CreateFileCreatedAt(invalidBytes, "invalid.txt", January1);
        var verbs = CreateFileCreatedAt(verbsBytes, "verbs.txt", February1);

        FileIdentity.EnsureUniqueIds([invalid, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(invalidBytes, File.ReadAllBytes(invalid));
        Assert.Equal(verbsBytes, File.ReadAllBytes(verbs));
    }

    [MacOSTheory]
    [InlineData("﻿# vocabdrill-id: 7f3a9c2e\r\ncat\tchat\r\n", "﻿# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\n")]
    [InlineData("cat\tchat\r\n# vocabdrill-id: 7f3a9c2e\r\n# vocabdrill-id: 7f3a9c2e\r\n", "cat\tchat\r\n# vocabdrill-id: 0b4d1e85\r\n# vocabdrill-id: 7f3a9c2e\r\n")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-id: 5a6b7c8d\ndog\tchien", "# vocabdrill-id: 0b4d1e85\n# vocabdrill-id: 5a6b7c8d\ndog\tchien")]
    [InlineData("  # vocabdrill-id: 7f3a9c2e \r\ndog\tchien", "  # vocabdrill-id: 0b4d1e85 \r\ndog\tchien")]
    [InlineData("\t# vocabdrill-id: 7f3a9c2e\t\ncat\tchat\n", "\t# vocabdrill-id: 0b4d1e85\t\ncat\tchat\n")]
    [InlineData("summer\tété\nboy\tgarçon\n# vocabdrill-id: 7f3a9c2e\nfather\tpère", "summer\tété\nboy\tgarçon\n# vocabdrill-id: 0b4d1e85\nfather\tpère")]
    [InlineData("cat\t7f3a9c2e\n# vocabdrill-id: 7f3a9c2e\n", "cat\t7f3a9c2e\n# vocabdrill-id: 0b4d1e85\n")]
    [InlineData("# vocabdrill-id: 7f3a9c2e old\n# vocabdrill-id: 7F3A9C2E\n# vocabdrill-id: 7f3a9c2e\n", "# vocabdrill-id: 7f3a9c2e old\n# vocabdrill-id: 7F3A9C2E\n# vocabdrill-id: 0b4d1e85\n")]
    [InlineData("cat\tchat\n# vocabdrill-id: 7f3a9c2e", "cat\tchat\n# vocabdrill-id: 0b4d1e85")]
    [InlineData("cat\tchat\r\ndog\tchien\n# vocabdrill-id: 7f3a9c2e\r\n", "cat\tchat\r\ndog\tchien\n# vocabdrill-id: 0b4d1e85\r\n")]
    public void EnsureUniqueIds_CopyCreatedLater_ReplacesOnlyIdCharactersOfFirstIdLine(string content, string expected)
    {
        CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        var copy = CreateFileCreatedAt(content, "a-verbs.txt", February1);
        var verbs = Path.Combine(_folder.Path, "verbs.txt");

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(Encoding.UTF8.GetBytes(expected), File.ReadAllBytes(copy));
    }

    [MacOSFact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyInReadOnlyFolder_ReturnsFoundSharedIdForCopy()
    {
        var folder = _folder.CreateFolder("animaux");
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", Path.Combine("animaux", "a-verbs.txt"), February1);
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        _folder.MakeFolderReadOnly(folder);

        var results = FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Found("7f3a9c2e"), new IdResult.Found("7f3a9c2e")], results);
    }

    [MacOSFact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyInReadOnlyFolder_LeavesCopyBytesUnchanged()
    {
        var folder = _folder.CreateFolder("animaux");
        var original = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\nsummer\tété\n");
        var copy = CreateFileCreatedAt(original, Path.Combine("animaux", "a-verbs.txt"), February1);
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        _folder.MakeFolderReadOnly(folder);

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(original, File.ReadAllBytes(copy));
    }

    [MacOSFact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyInReadOnlyFolder_StillAssignsIdToOtherFileWithoutId()
    {
        var folder = _folder.CreateFolder("animaux");
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", Path.Combine("animaux", "a-verbs.txt"), February1);
        var b = CreateFileCreatedAt("dog\tchien\n", "b.txt", February1);
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        _folder.MakeFolderReadOnly(folder);

        var results = FileIdentity.EnsureUniqueIds([copy, b, verbs], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        var found = Assert.IsType<IdResult.Found>(results[1]);
        Assert.Contains(found.Id, ScriptedNewIds);
        Assert.Equal(found, FileIdentity.ReadId(b));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_FileWithoutIdInReadOnlyFolder_ReturnsMissingAndProcessesOthers()
    {
        var folder = _folder.CreateFolder("animaux");
        var locked = _folder.CreateFile("cat\tchat\n", Path.Combine("animaux", "a.txt"));
        var b = _folder.CreateFile("dog\tchien\n", "b.txt");
        _folder.MakeFolderReadOnly(folder);

        var results = FileIdentity.EnsureUniqueIds([locked, b], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.IsType<IdResult.Missing>(results[0]);
        var found = Assert.IsType<IdResult.Found>(results[1]);
        Assert.Contains(found.Id, ScriptedNewIds);
        Assert.Equal(found, FileIdentity.ReadId(b));
    }

    private string CreateFileCreatedAt(string content, string name, DateTime creationTime) =>
        CreateFileCreatedAt(Encoding.UTF8.GetBytes(content), name, creationTime);

    private string CreateFileCreatedAt(byte[] bytes, string name, DateTime creationTime)
    {
        var path = _folder.CreateFile(bytes, name);
        File.SetCreationTimeUtc(path, creationTime);
        return path;
    }

    private static string[] FoundIds(params IdResult[] results) =>
        [.. results.Select(result => Assert.IsType<IdResult.Found>(result).Id).Order(StringComparer.Ordinal)];
}
