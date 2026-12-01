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

    private static readonly string[] DogFileWithScriptedNewId =
    [
        "# vocabdrill-id: 0b4d1e85\ndog\tchien\n",
        "# vocabdrill-id: c1d2e3f4\ndog\tchien\n",
    ];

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
    [InlineData("cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----")]
    [InlineData("# animals\n# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("cat\tchat\n# vocabdrill-id: 7f3a9c2e\ndog\tchien")]
    [InlineData("cat\tchat\ndog\tchien\n# vocabdrill-id: 7f3a9c2e")]
    [InlineData("# animaux\n\ncat\tchat\n# vocabdrill-id: 7f3a9c2e\n")]
    [InlineData("\n# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("----\n# vocabdrill-id: 7f3a9c2e\n----\ncat\tchat")]
    [InlineData("dog chien\n# vocabdrill-id: 7f3a9c2e")]
    [InlineData("summer\t\uFFFDt\uFFFD\n# vocabdrill-id: 7f3a9c2e")]
    public void ReadId_IdLineNotOnFirstLine_ReturnsMissing(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Missing>(result);
    }

    [Theory]
    [InlineData("cat\tchat\r\n# vocabdrill-id: 7f3a9c2e\r\ndog\tchien\r\n")]
    [InlineData("cat\tchat\r\n# vocabdrill-id: 7f3a9c2e")]
    [InlineData("cat\tchat\r\n  # vocabdrill-id: 7f3a9c2e \r\n")]
    [InlineData("cat\tchat\r\n----\r\n# vocabdrill-id: 7f3a9c2e\r\n----\r\n")]
    public void ReadId_CrlfLineEndingsAndIdLineNotOnFirstLine_ReturnsMissing(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Missing>(result);
    }

    [Theory]
    [InlineData("cat\tchat\n# vocabdrill-id: 7f3a9c2e")]
    [InlineData("# animals\n# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    public void ReadId_FileWithBomAndIdLineNotOnFirstLine_ReturnsMissing(string content)
    {
        var path = _folder.CreateFileWithBom(content);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Missing>(result);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-id: 0b4d1e85\ncat\tchat", "7f3a9c2e")]
    [InlineData("# vocabdrill-id: 0b4d1e85\ncat\tchat\n# vocabdrill-id: 7f3a9c2e", "0b4d1e85")]
    [InlineData("# vocabdrill-id: 0b4d1e85\ncat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----", "0b4d1e85")]
    public void ReadId_IdLinesOnFirstAndLaterLine_ReturnsFoundFirstLineId(string content, string expected)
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
    public void ReadId_InvalidIdLineOnFirstLineAndValidOneLater_ReturnsMissing(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.ReadId(path);

        Assert.IsType<IdResult.Missing>(result);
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
    [InlineData("# vocabdrill-id: 7f3a9c2e\r\n")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\r\ndog\tchien")]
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
    [InlineData("  # vocabdrill-id: 7f3a9c2e \r\ncat\tchat\r\n")]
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
    [InlineData("# vocabdrill-id: 7f3a9c2e\ndog chien")]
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
        var path = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\nsummer\t\uFFFDt\uFFFD");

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
    [InlineData("cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----", "# vocabdrill-id: 0b4d1e85\ncat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----")]
    [InlineData("# animals\n# vocabdrill-id: 7f3a9c2e\ncat\tchat", "# vocabdrill-id: 0b4d1e85\n# animals\n# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("----\n# vocabdrill-id: 7f3a9c2e\n----\ncat\tchat\n", "# vocabdrill-id: 0b4d1e85\n----\n# vocabdrill-id: 7f3a9c2e\n----\ncat\tchat\n")]
    [InlineData("# vocabdrill-id: 7F3A9C2E\n# vocabdrill-id: 7f3a9c2e", "# vocabdrill-id: 0b4d1e85\n# vocabdrill-id: 7F3A9C2E\n# vocabdrill-id: 7f3a9c2e")]
    [InlineData("cat\tchat\r\n----\r\n# vocabdrill-id: 7f3a9c2e\r\n----\r\n", "# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\n----\r\n# vocabdrill-id: 7f3a9c2e\r\n----\r\n")]
    [InlineData("cat\tchat\r\ndog\tchien\r\n  # vocabdrill-id: 7f3a9c2e \r\n", "# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\ndog\tchien\r\n  # vocabdrill-id: 7f3a9c2e \r\n")]
    public void EnsureId_IdLineNotOnFirstLine_InsertsNewIdLineAndKeepsLaterIdText(string content, string expected)
    {
        var path = _folder.CreateFile(content);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(Encoding.UTF8.GetBytes(expected), File.ReadAllBytes(path));
    }

    [Fact]
    public void EnsureId_FileWithBomAndIdInsideNotes_InsertsNewIdLineAfterBom()
    {
        var path = _folder.CreateFileWithBom("cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----\n");

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(
            [.. Bom, .. Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----\n")],
            File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData("cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----")]
    [InlineData("# animals\n# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    public void EnsureId_IdLineNotOnFirstLine_ReturnsFoundNewId(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("0b4d1e85", found.Id);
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
    [InlineData("  # vocabdrill-id: 7f3a9c2e \r\ncat\tchat\r\ndog\tchien\r\n")]
    [InlineData("﻿# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n----\n# vocabdrill-id: 0b4d1e85\n----")]
    public void EnsureId_FileWithId_ReturnsFoundExistingId(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        var found = Assert.IsType<IdResult.Found>(result);
        Assert.Equal("7f3a9c2e", found.Id);
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n")]
    [InlineData("  # vocabdrill-id: 7f3a9c2e \r\ncat\tchat\r\ndog\tchien\r\n")]
    [InlineData("﻿# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n----\n# vocabdrill-id: 0b4d1e85\n----")]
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
    [InlineData(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead)]
    [InlineData(UnixFileMode.UserRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite)]
    [UnsupportedOSPlatform("windows")]
    public void EnsureId_FileNotWritableByOwner_ReturnsMissing(UnixFileMode mode)
    {
        var path = _folder.CreateFile("cat\tchat\n");
        File.SetUnixFileMode(path, mode);

        var result = FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.IsType<IdResult.Missing>(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureId_FileNotWritableByOwner_LeavesBytesUnchanged()
    {
        var original = Encoding.UTF8.GetBytes("summer\tété\nboy\tgarçon\n");
        var path = _folder.CreateFile(original);
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(original, File.ReadAllBytes(path));
    }

    [Theory]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead)]
    [InlineData(UnixFileMode.UserRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite)]
    [UnsupportedOSPlatform("windows")]
    public void EnsureId_FileNotWritableByOwner_LeavesModeUnchanged(UnixFileMode mode)
    {
        var path = _folder.CreateFile("cat\tchat\n");
        File.SetUnixFileMode(path, mode);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(mode, File.GetUnixFileMode(path));
    }

    [Fact]
    public void EnsureId_SymbolicLink_ReturnsMissing()
    {
        var target = _folder.CreateFile("cat\tchat\n", "target.txt");
        var link = _folder.CreateSymbolicLink("file.txt", target);

        var result = FileIdentity.EnsureId(link, () => "0b4d1e85");

        Assert.IsType<IdResult.Missing>(result);
    }

    [Fact]
    public void EnsureId_SymbolicLink_KeepsLinkToSameTarget()
    {
        var target = _folder.CreateFile("cat\tchat\n", "target.txt");
        var link = _folder.CreateSymbolicLink("file.txt", target);

        FileIdentity.EnsureId(link, () => "0b4d1e85");

        Assert.Equal(target, new FileInfo(link).LinkTarget);
    }

    [Fact]
    public void EnsureId_SymbolicLink_LeavesBytesUnchanged()
    {
        var original = Encoding.UTF8.GetBytes("summer\tété\nboy\tgarçon\n");
        var target = _folder.CreateFile(original, "target.txt");
        var link = _folder.CreateSymbolicLink("file.txt", target);

        FileIdentity.EnsureId(link, () => "0b4d1e85");

        Assert.Equal(original, File.ReadAllBytes(link));
    }

    [Theory]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite)]
    [UnsupportedOSPlatform("windows")]
    public void EnsureId_FileWithoutId_KeepsUnixFileMode(UnixFileMode mode)
    {
        var path = _folder.CreateFile("cat\tchat\n");
        File.SetUnixFileMode(path, mode);

        FileIdentity.EnsureId(path, () => "0b4d1e85");

        Assert.Equal(mode, File.GetUnixFileMode(path));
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
        var animals = _folder.CreateFile("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "animals.txt");

        var results = FileIdentity.EnsureUniqueIds([verbs, animals], new ScriptedIds("c1d2e3f4").Next);

        Assert.Equal([new IdResult.Found("7f3a9c2e"), new IdResult.Found("0b4d1e85")], results);
    }

    [Fact]
    public void EnsureUniqueIds_DistinctIds_LeavesBytesUnchanged()
    {
        var verbsBytes = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n");
        var animalsBytes = Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\r\ndog\tchien\r\n----\r\n# vocabdrill-id: 7f3a9c2e\r\n----\r\n");
        var verbs = _folder.CreateFile(verbsBytes, "verbs.txt");
        var animals = _folder.CreateFile(animalsBytes, "animals.txt");

        FileIdentity.EnsureUniqueIds([verbs, animals], new ScriptedIds("c1d2e3f4").Next);

        Assert.Equal(verbsBytes, File.ReadAllBytes(verbs));
        Assert.Equal(animalsBytes, File.ReadAllBytes(animals));
    }

    [Fact]
    public void EnsureUniqueIds_CopyCreatedLater_ReturnsNewIdForCopyOnly()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [copy, verbs],
            new ScriptedIds("0b4d1e85").Next,
            CreatedAt((verbs, January1), (copy, February1)));

        Assert.Equal([new IdResult.Found("0b4d1e85"), new IdResult.Found("7f3a9c2e")], results);
    }

    [Fact]
    public void EnsureUniqueIds_CopyCreatedLater_ReplacesIdInCopy()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt");

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (copy, February1)));

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\n"), File.ReadAllBytes(copy));
    }

    [Fact]
    public void EnsureUniqueIds_CopyCreatedLater_LeavesOriginalBytesUnchanged()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt");

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (copy, February1)));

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
    public void EnsureUniqueIds_CopyCreatedLaterOnDisk_ReturnsNewIdForCopyOnly()
    {
        var verbs = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt", January1);
        var copy = CreateFileCreatedAt("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt", February1);

        var results = FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Found("0b4d1e85"), new IdResult.Found("7f3a9c2e")], results);
    }

    [Fact]
    public void EnsureUniqueIds_CopyCreatedLater_LeavesNoOtherFileInFolder()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt");

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (copy, February1)));

        Assert.Equal([copy, verbs], Directory.GetFileSystemEntries(_folder.Path).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EnsureUniqueIds_ThreeFilesSharingId_EarliestCreatedKeepsId()
    {
        var first = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt");
        var second = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "b.txt");
        var third = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [first, second, third],
            new ScriptedIds("0b4d1e85", "c1d2e3f4").Next,
            CreatedAt((first, March1), (second, January1), (third, February1)));

        Assert.Equal(new IdResult.Found("7f3a9c2e"), results[1]);
    }

    [Fact]
    public void EnsureUniqueIds_ThreeFilesSharingId_ReturnsDistinctNewIdsForOthers()
    {
        var first = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt");
        var second = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "b.txt");
        var third = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [first, second, third],
            new ScriptedIds("0b4d1e85", "c1d2e3f4").Next,
            CreatedAt((first, March1), (second, January1), (third, February1)));

        Assert.Equal(["0b4d1e85", "c1d2e3f4"], FoundIds(results[0], results[2]));
    }

    [Fact]
    public void EnsureUniqueIds_ThreeFilesSharingId_WritesNewIdsInInputOrder()
    {
        var first = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt");
        var second = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "b.txt");
        var third = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt");

        FileIdentity.EnsureUniqueIds(
            [first, second, third],
            new ScriptedIds("0b4d1e85", "c1d2e3f4").Next,
            CreatedAt((first, March1), (second, January1), (third, February1)));

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\n"), File.ReadAllBytes(first));
        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n"), File.ReadAllBytes(second));
        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: c1d2e3f4\ncat\tchat\n"), File.ReadAllBytes(third));
    }

    [Fact]
    public void EnsureUniqueIds_TwoDuplicateGroups_EarliestCreatedOfEachGroupKeepsId()
    {
        var a = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt");
        var b = _folder.CreateFile("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "b.txt");
        var c = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt");
        var d = _folder.CreateFile("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "d.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [a, b, c, d],
            new ScriptedIds("c1d2e3f4", "5a6b7c8d").Next,
            CreatedAt((a, February1), (b, January1), (c, January1), (d, February1)));

        Assert.Equal([new IdResult.Found("0b4d1e85"), new IdResult.Found("7f3a9c2e")], [results[1], results[2]]);
    }

    [Fact]
    public void EnsureUniqueIds_TwoDuplicateGroups_ReturnsDistinctNewIdsForOthers()
    {
        var a = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a.txt");
        var b = _folder.CreateFile("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "b.txt");
        var c = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "c.txt");
        var d = _folder.CreateFile("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "d.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [a, b, c, d],
            new ScriptedIds("c1d2e3f4", "5a6b7c8d").Next,
            CreatedAt((a, February1), (b, January1), (c, January1), (d, February1)));

        Assert.Equal(["5a6b7c8d", "c1d2e3f4"], FoundIds(results[0], results[3]));
    }

    [Fact]
    public void EnsureUniqueIds_MissingAndDuplicateInOneScan_EarliestCreatedKeepsId()
    {
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "a-verbs.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [a, copy, verbs],
            new ScriptedIds("0b4d1e85", "c1d2e3f4").Next,
            CreatedAt((a, January1), (copy, February1), (verbs, January1)));

        Assert.Equal(new IdResult.Found("7f3a9c2e"), results[2]);
    }

    [Fact]
    public void EnsureUniqueIds_MissingAndDuplicateInOneScan_ReturnsDistinctNewIds()
    {
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "a-verbs.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [a, copy, verbs],
            new ScriptedIds("0b4d1e85", "c1d2e3f4").Next,
            CreatedAt((a, January1), (copy, February1), (verbs, January1)));

        Assert.Equal(["0b4d1e85", "c1d2e3f4"], FoundIds(results[0], results[1]));
    }

    [Fact]
    public void EnsureUniqueIds_MissingAndDuplicateInOneScan_WritesNewIdsInInputOrder()
    {
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "a-verbs.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        FileIdentity.EnsureUniqueIds(
            [a, copy, verbs],
            new ScriptedIds("0b4d1e85", "c1d2e3f4").Next,
            CreatedAt((a, January1), (copy, February1), (verbs, January1)));

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\n"), File.ReadAllBytes(a));
        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: c1d2e3f4\ndog\tchien\n"), File.ReadAllBytes(copy));
        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n"), File.ReadAllBytes(verbs));
    }

    [Fact]
    public void EnsureUniqueIds_EqualCreationTimes_FirstInInputOrderKeepsId()
    {
        var animals = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "animals.txt");
        var zoo = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "zoo.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [zoo, animals],
            new ScriptedIds("0b4d1e85").Next,
            CreatedAt((animals, January1), (zoo, January1)));

        Assert.Equal([new IdResult.Found("7f3a9c2e"), new IdResult.Found("0b4d1e85")], results);
    }

    [Fact]
    public void EnsureUniqueIds_EqualCreationTimes_ReplacesIdInLaterInInputOrder()
    {
        var animals = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "animals.txt");
        var zoo = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "zoo.txt");

        FileIdentity.EnsureUniqueIds([zoo, animals], new ScriptedIds("0b4d1e85").Next, CreatedAt((animals, January1), (zoo, January1)));

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\n"), File.ReadAllBytes(animals));
        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n"), File.ReadAllBytes(zoo));
    }

    [Fact]
    public void EnsureUniqueIds_EarlierCreatedLaterInInputOrder_EarlierCreatedKeepsId()
    {
        var zoo = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "zoo.txt");
        var animals = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "animals.txt");
        var basics = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "basics.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [animals, basics, zoo],
            new ScriptedIds("0b4d1e85", "c1d2e3f4").Next,
            CreatedAt((zoo, January1), (animals, February1), (basics, February1)));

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

    [Fact]
    public void EnsureUniqueIds_NewIdForDuplicateTakenByOtherFile_ReturnsNextNewId()
    {
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt");
        var animals = _folder.CreateFile("# vocabdrill-id: 0b4d1e85\ndog\tchien\n", "animals.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [copy, animals, verbs],
            new ScriptedIds("0b4d1e85", "7f3a9c2e", "c1d2e3f4").Next,
            CreatedAt((copy, February1), (animals, February1), (verbs, January1)));

        Assert.Equal(
            [new IdResult.Found("c1d2e3f4"), new IdResult.Found("0b4d1e85"), new IdResult.Found("7f3a9c2e")],
            results);
    }

    [Fact]
    public void EnsureUniqueIds_UnreadableFileInList_ReturnsUnreadable()
    {
        var invalid = _folder.CreateFile([0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9], "invalid.txt");
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");

        var results = FileIdentity.EnsureUniqueIds([invalid, a], new ScriptedIds("0b4d1e85").Next);

        Assert.IsType<IdResult.Unreadable>(results[0]);
    }

    [Fact]
    public void EnsureUniqueIds_UnreadableFileInList_ReturnsFoundNewIdForOtherFile()
    {
        var invalid = _folder.CreateFile([0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9], "invalid.txt");
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");

        var results = FileIdentity.EnsureUniqueIds([invalid, a], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(new IdResult.Found("0b4d1e85"), results[1]);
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

    [Fact]
    public void EnsureUniqueIds_UnreadableFileWithSameIdCreatedEarlier_OtherFileKeepsId()
    {
        var invalid = _folder.CreateFile([.. IdLine, 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9], "invalid.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [invalid, verbs],
            new ScriptedIds("0b4d1e85").Next,
            CreatedAt((invalid, January1), (verbs, February1)));

        Assert.Equal([new IdResult.Unreadable(), new IdResult.Found("7f3a9c2e")], results);
    }

    [Fact]
    public void EnsureUniqueIds_UnreadableFileWithSameIdCreatedEarlier_LeavesBothFilesUnchanged()
    {
        byte[] invalidBytes = [.. IdLine, 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9];
        var verbsBytes = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n");
        var invalid = _folder.CreateFile(invalidBytes, "invalid.txt");
        var verbs = _folder.CreateFile(verbsBytes, "verbs.txt");

        FileIdentity.EnsureUniqueIds([invalid, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((invalid, January1), (verbs, February1)));

        Assert.Equal(invalidBytes, File.ReadAllBytes(invalid));
        Assert.Equal(verbsBytes, File.ReadAllBytes(verbs));
    }

    [Theory]
    [InlineData("﻿# vocabdrill-id: 7f3a9c2e\r\ncat\tchat\r\n", "﻿# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\n")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\r\ncat\tchat\r\n----\r\n# vocabdrill-id: 7f3a9c2e\r\n----\r\n", "# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\n----\r\n# vocabdrill-id: 7f3a9c2e\r\n----\r\n")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-id: 5a6b7c8d\ndog\tchien", "# vocabdrill-id: 0b4d1e85\n# vocabdrill-id: 5a6b7c8d\ndog\tchien")]
    [InlineData("  # vocabdrill-id: 7f3a9c2e \r\ndog\tchien", "  # vocabdrill-id: 0b4d1e85 \r\ndog\tchien")]
    [InlineData("\t# vocabdrill-id: 7f3a9c2e\t\ncat\tchat\n", "\t# vocabdrill-id: 0b4d1e85\t\ncat\tchat\n")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\nsummer\tété\nboy\tgarçon\n# vocabdrill-id: 7f3a9c2e\nfather\tpère", "# vocabdrill-id: 0b4d1e85\nsummer\tété\nboy\tgarçon\n# vocabdrill-id: 7f3a9c2e\nfather\tpère")]
    [InlineData("　# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "　# vocabdrill-id: 0b4d1e85\ncat\tchat\n")]
    [InlineData(" 　# vocabdrill-id: 7f3a9c2e \r\ndog\tchien", " 　# vocabdrill-id: 0b4d1e85 \r\ndog\tchien")]
    public void EnsureUniqueIds_CopyCreatedLater_ReplacesOnlyIdCharactersOfFirstLine(string content, string expected)
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile(content, "a-verbs.txt");

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (copy, February1)));

        Assert.Equal(Encoding.UTF8.GetBytes(expected), File.ReadAllBytes(copy));
    }

    [Theory]
    [InlineData("cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----", "# vocabdrill-id: 0b4d1e85\ncat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----")]
    [InlineData("# animals\n# vocabdrill-id: 7f3a9c2e\ncat\tchat", "# vocabdrill-id: 0b4d1e85\n# animals\n# vocabdrill-id: 7f3a9c2e\ncat\tchat")]
    [InlineData("cat\tchat\r\n# vocabdrill-id: 7f3a9c2e\r\n# vocabdrill-id: 7f3a9c2e\r\n", "# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\n# vocabdrill-id: 7f3a9c2e\r\n# vocabdrill-id: 7f3a9c2e\r\n")]
    [InlineData("summer\tété\nboy\tgarçon\n# vocabdrill-id: 7f3a9c2e\nfather\tpère", "# vocabdrill-id: 0b4d1e85\nsummer\tété\nboy\tgarçon\n# vocabdrill-id: 7f3a9c2e\nfather\tpère")]
    [InlineData("# vocabdrill-id: 7f3a9c2e old\n# vocabdrill-id: 7f3a9c2e\n", "# vocabdrill-id: 0b4d1e85\n# vocabdrill-id: 7f3a9c2e old\n# vocabdrill-id: 7f3a9c2e\n")]
    [InlineData("cat\tchat\r\ndog\tchien\n# vocabdrill-id: 7f3a9c2e\r\n", "# vocabdrill-id: 0b4d1e85\r\ncat\tchat\r\ndog\tchien\n# vocabdrill-id: 7f3a9c2e\r\n")]
    public void EnsureUniqueIds_SameIdTextNotOnFirstLineOfLaterFile_InsertsNewIdLineAndKeepsIdText(string content, string expected)
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile(content, "a-verbs.txt");

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (copy, February1)));

        Assert.Equal(Encoding.UTF8.GetBytes(expected), File.ReadAllBytes(copy));
    }

    [Fact]
    public void EnsureUniqueIds_IdTextInsideNotesOfOlderFile_LaterFileKeepsFirstLineId()
    {
        var a = _folder.CreateFile("cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----\n", "a.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        var results = FileIdentity.EnsureUniqueIds(
            [a, verbs],
            new ScriptedIds("0b4d1e85").Next,
            CreatedAt((a, January1), (verbs, February1)));

        Assert.Equal([new IdResult.Found("0b4d1e85"), new IdResult.Found("7f3a9c2e")], results);
    }

    [Fact]
    public void EnsureUniqueIds_IdTextInsideNotesOfOlderFile_LeavesLaterFileBytesUnchanged()
    {
        var a = _folder.CreateFile("cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----\n", "a.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        FileIdentity.EnsureUniqueIds([a, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((a, January1), (verbs, February1)));

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n"), File.ReadAllBytes(verbs));
    }

    [Fact]
    public void EnsureUniqueIds_IdTextInsideNotesOfOlderFile_InsertsNewIdLineAndKeepsNote()
    {
        var a = _folder.CreateFile("cat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----\n", "a.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ndog\tchien\n", "verbs.txt");

        FileIdentity.EnsureUniqueIds([a, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((a, January1), (verbs, February1)));

        Assert.Equal(
            Encoding.UTF8.GetBytes("# vocabdrill-id: 0b4d1e85\ncat\tchat\n----\n# vocabdrill-id: 7f3a9c2e\n----\n"),
            File.ReadAllBytes(a));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyInReadOnlyFolder_ReturnsFoundSharedIdForCopy()
    {
        var folder = _folder.CreateFolder("animaux");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", Path.Combine("animaux", "a-verbs.txt"));
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        _folder.MakeFolderReadOnly(folder);

        var results = FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((copy, February1), (verbs, January1)));

        Assert.Equal([new IdResult.Found("7f3a9c2e"), new IdResult.Found("7f3a9c2e")], results);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyInReadOnlyFolder_LeavesCopyBytesUnchanged()
    {
        var folder = _folder.CreateFolder("animaux");
        var original = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\nsummer\tété\n");
        var copy = _folder.CreateFile(original, Path.Combine("animaux", "a-verbs.txt"));
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        _folder.MakeFolderReadOnly(folder);

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((copy, February1), (verbs, January1)));

        Assert.Equal(original, File.ReadAllBytes(copy));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyInReadOnlyFolder_ReturnsFoundNewIdForOtherFileWithoutId()
    {
        var folder = _folder.CreateFolder("animaux");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", Path.Combine("animaux", "a-verbs.txt"));
        var b = _folder.CreateFile("dog\tchien\n", "b.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        _folder.MakeFolderReadOnly(folder);

        var results = FileIdentity.EnsureUniqueIds(
            [copy, b, verbs],
            new ScriptedIds("0b4d1e85", "c1d2e3f4").Next,
            CreatedAt((copy, February1), (b, February1), (verbs, January1)));

        var found = Assert.IsType<IdResult.Found>(results[1]);
        Assert.Contains(found.Id, ScriptedNewIds);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyInReadOnlyFolder_WritesIdLineToOtherFileWithoutId()
    {
        var folder = _folder.CreateFolder("animaux");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", Path.Combine("animaux", "a-verbs.txt"));
        var b = _folder.CreateFile("dog\tchien\n", "b.txt");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        _folder.MakeFolderReadOnly(folder);

        FileIdentity.EnsureUniqueIds(
            [copy, b, verbs],
            new ScriptedIds("0b4d1e85", "c1d2e3f4").Next,
            CreatedAt((copy, February1), (b, February1), (verbs, January1)));

        Assert.Contains(Encoding.UTF8.GetString(File.ReadAllBytes(b)), DogFileWithScriptedNewId);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_FileWithoutIdInReadOnlyFolder_ReturnsMissing()
    {
        var folder = _folder.CreateFolder("animaux");
        var locked = _folder.CreateFile("cat\tchat\n", Path.Combine("animaux", "a.txt"));
        var b = _folder.CreateFile("dog\tchien\n", "b.txt");
        _folder.MakeFolderReadOnly(folder);

        var results = FileIdentity.EnsureUniqueIds([locked, b], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.IsType<IdResult.Missing>(results[0]);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_FileWithoutIdInReadOnlyFolder_ReturnsFoundNewIdForOtherFile()
    {
        var folder = _folder.CreateFolder("animaux");
        var locked = _folder.CreateFile("cat\tchat\n", Path.Combine("animaux", "a.txt"));
        var b = _folder.CreateFile("dog\tchien\n", "b.txt");
        _folder.MakeFolderReadOnly(folder);

        var results = FileIdentity.EnsureUniqueIds([locked, b], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        var found = Assert.IsType<IdResult.Found>(results[1]);
        Assert.Contains(found.Id, ScriptedNewIds);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_FileWithoutIdInReadOnlyFolder_WritesIdLineToOtherFile()
    {
        var folder = _folder.CreateFolder("animaux");
        var locked = _folder.CreateFile("cat\tchat\n", Path.Combine("animaux", "a.txt"));
        var b = _folder.CreateFile("dog\tchien\n", "b.txt");
        _folder.MakeFolderReadOnly(folder);

        FileIdentity.EnsureUniqueIds([locked, b], new ScriptedIds("0b4d1e85", "c1d2e3f4").Next);

        Assert.Contains(Encoding.UTF8.GetString(File.ReadAllBytes(b)), DogFileWithScriptedNewId);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_FileWithoutIdNotWritableByOwner_ReturnsMissing()
    {
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");
        File.SetUnixFileMode(a, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

        var results = FileIdentity.EnsureUniqueIds([a], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Missing()], results);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_FileWithoutIdNotWritableByOwner_LeavesBytesUnchanged()
    {
        var original = Encoding.UTF8.GetBytes("summer\tété\nboy\tgarçon\n");
        var a = _folder.CreateFile(original, "a.txt");
        File.SetUnixFileMode(a, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

        FileIdentity.EnsureUniqueIds([a], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(original, File.ReadAllBytes(a));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_FileWithoutIdNotWritableByOwner_LeavesModeUnchanged()
    {
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");
        File.SetUnixFileMode(a, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

        FileIdentity.EnsureUniqueIds([a], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead, File.GetUnixFileMode(a));
    }

    [Fact]
    public void EnsureUniqueIds_SymbolicLinkWithoutId_ReturnsMissing()
    {
        var target = _folder.CreateFile("cat\tchat\n", "target.txt");
        var link = _folder.CreateSymbolicLink("a.txt", target);

        var results = FileIdentity.EnsureUniqueIds([link], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal([new IdResult.Missing()], results);
    }

    [Fact]
    public void EnsureUniqueIds_SymbolicLinkWithoutId_KeepsLinkToSameTarget()
    {
        var target = _folder.CreateFile("cat\tchat\n", "target.txt");
        var link = _folder.CreateSymbolicLink("a.txt", target);

        FileIdentity.EnsureUniqueIds([link], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(target, new FileInfo(link).LinkTarget);
    }

    [Fact]
    public void EnsureUniqueIds_SymbolicLinkWithoutId_LeavesBytesUnchanged()
    {
        var original = Encoding.UTF8.GetBytes("summer\tété\nboy\tgarçon\n");
        var target = _folder.CreateFile(original, "target.txt");
        var link = _folder.CreateSymbolicLink("a.txt", target);

        FileIdentity.EnsureUniqueIds([link], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(original, File.ReadAllBytes(link));
    }

    [Theory]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite)]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_FileWithoutId_KeepsUnixFileMode(UnixFileMode mode)
    {
        var a = _folder.CreateFile("cat\tchat\n", "a.txt");
        File.SetUnixFileMode(a, mode);

        FileIdentity.EnsureUniqueIds([a], new ScriptedIds("0b4d1e85").Next);

        Assert.Equal(mode, File.GetUnixFileMode(a));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyCreatedLaterNotWritableByOwner_ReturnsFoundSharedIdForCopy()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt");
        File.SetUnixFileMode(copy, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

        var results = FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (copy, February1)));

        Assert.Equal([new IdResult.Found("7f3a9c2e"), new IdResult.Found("7f3a9c2e")], results);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyCreatedLaterNotWritableByOwner_LeavesCopyBytesUnchanged()
    {
        var original = Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\nsummer\tété\n");
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile(original, "a-verbs.txt");
        File.SetUnixFileMode(copy, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (copy, February1)));

        Assert.Equal(original, File.ReadAllBytes(copy));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyCreatedLaterNotWritableByOwner_LeavesCopyModeUnchanged()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt");
        File.SetUnixFileMode(copy, UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (copy, February1)));

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead, File.GetUnixFileMode(copy));
    }

    [Fact]
    public void EnsureUniqueIds_SymbolicLinkToOriginalCreatedLater_ReturnsFoundSharedIdForBoth()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var link = _folder.CreateSymbolicLink("a-verbs.txt", verbs);

        var results = FileIdentity.EnsureUniqueIds([link, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (link, February1)));

        Assert.Equal([new IdResult.Found("7f3a9c2e"), new IdResult.Found("7f3a9c2e")], results);
    }

    [Fact]
    public void EnsureUniqueIds_SymbolicLinkToOriginalCreatedLater_KeepsLinkToOriginal()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var link = _folder.CreateSymbolicLink("a-verbs.txt", verbs);

        FileIdentity.EnsureUniqueIds([link, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (link, February1)));

        Assert.Equal(verbs, new FileInfo(link).LinkTarget);
    }

    [Fact]
    public void EnsureUniqueIds_SymbolicLinkToOriginalCreatedLater_LeavesBytesUnchanged()
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var link = _folder.CreateSymbolicLink("a-verbs.txt", verbs);

        FileIdentity.EnsureUniqueIds([link, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (link, February1)));

        Assert.Equal(Encoding.UTF8.GetBytes("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n"), File.ReadAllBytes(link));
    }

    [Theory]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead)]
    [InlineData(UnixFileMode.UserRead | UnixFileMode.UserWrite)]
    [UnsupportedOSPlatform("windows")]
    public void EnsureUniqueIds_CopyCreatedLater_KeepsUnixFileModeOfCopy(UnixFileMode mode)
    {
        var verbs = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "verbs.txt");
        var copy = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat\n", "a-verbs.txt");
        File.SetUnixFileMode(copy, mode);

        FileIdentity.EnsureUniqueIds([copy, verbs], new ScriptedIds("0b4d1e85").Next, CreatedAt((verbs, January1), (copy, February1)));

        Assert.Equal(mode, File.GetUnixFileMode(copy));
    }

    private string CreateFileCreatedAt(string content, string name, DateTime creationTime)
    {
        var path = _folder.CreateFile(content, name);
        File.SetCreationTimeUtc(path, creationTime);
        return path;
    }

    private static Func<string, DateTime> CreatedAt(params (string Path, DateTime Time)[] times)
    {
        var byPath = times.ToDictionary(entry => entry.Path, entry => entry.Time);
        return path => byPath[path];
    }

    private static string[] FoundIds(params IdResult[] results) =>
        [.. results.Select(result => Assert.IsType<IdResult.Found>(result).Id).Order(StringComparer.Ordinal)];
}
