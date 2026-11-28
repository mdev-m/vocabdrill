using System.Runtime.Versioning;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class FileReaderTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Read_SingleExerciseLine_ReturnsOriginalAndTranslation()
    {
        var path = _folder.CreateFile("hello\tbonjour");

        var result = FileReader.Read(path);

        AssertExercises(result, ("hello", "bonjour"));
    }

    [Fact]
    public void Read_LineWithStrayWhitespaceAndDoubleTab_ReturnsTrimmedCollapsedParts()
    {
        var path = _folder.CreateFile("  I have  a dog \t\t J'ai un  chien  ");

        var result = FileReader.Read(path);

        AssertExercises(result, ("I have a dog", "J'ai un chien"));
    }

    [Theory]
    [InlineData("I have\u00A0\u00A0a dog\tJ'ai un chien")]
    [InlineData("I have\f\va dog\tJ'ai un chien")]
    [InlineData("I have a dog\tJ'ai\u00A0un\u00A0chien")]
    public void Read_NonSpaceWhitespaceInsidePart_CollapsesToSingleSpace(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        AssertExercises(result, ("I have a dog", "J'ai un chien"));
    }

    [Theory]
    [InlineData("cat\tchat\n\n\ndog\tchien")]
    [InlineData("cat\tchat\n   \n\ndog\tchien")]
    [InlineData("cat\tchat\n \t \n\ndog\tchien")]
    [InlineData("cat\tchat\n\u00A0\u00A0\ndog\tchien")]
    public void Read_BlankLinesBetweenExercises_ReturnsExercisesInFileOrder(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        AssertExercises(result, ("cat", "chat"), ("dog", "chien"));
    }

    [Theory]
    [InlineData("# animals\ncat\tchat")]
    [InlineData("   # animals\ncat\tchat")]
    [InlineData("\t# note\ncat\tchat")]
    [InlineData("\u00A0# note\ncat\tchat")]
    public void Read_CommentLine_IsIgnored(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        AssertExercises(result, ("cat", "chat"));
    }

    [Fact]
    public void Read_CommentedOutExerciseLine_IsIgnored()
    {
        var path = _folder.CreateFile("#cat\tchat\ndog\tchien");

        var result = FileReader.Read(path);

        AssertExercises(result, ("dog", "chien"));
    }

    [Fact]
    public void Read_HashInsideExerciseLine_KeepsHashInText()
    {
        var path = _folder.CreateFile("C# language\tlangage C#");

        var result = FileReader.Read(path);

        AssertExercises(result, ("C# language", "langage C#"));
    }

    [Fact]
    public void Read_FileWithBom_ReturnsExerciseWithoutBom()
    {
        var path = _folder.CreateFileWithBom("cat\tchat");

        var result = FileReader.Read(path);

        AssertExercises(result, ("cat", "chat"));
    }

    [Fact]
    public void Read_BomFollowedByFileIdLine_ReturnsExerciseAfterIdLine()
    {
        var path = _folder.CreateFileWithBom("# vocabdrill-id: 7f3a9c2e\ncat\tchat");

        var result = FileReader.Read(path);

        AssertExercises(result, ("cat", "chat"));
    }

    [Fact]
    public void Read_CrlfLineEndings_ReturnsExercisesWithoutCarriageReturns()
    {
        var path = _folder.CreateFile("cat\tchat\r\ndog\tchien\r\n");

        var result = FileReader.Read(path);

        AssertExercises(result, ("cat", "chat"), ("dog", "chien"));
    }

    [Fact]
    public void Read_MultibyteUtf8Text_DecodesCharacters()
    {
        byte[] bytes = [0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xC3, 0xA9, 0x74, 0xC3, 0xA9];
        var path = _folder.CreateFile(bytes);

        var result = FileReader.Read(path);

        AssertExercises(result, ("summer", "été"));
    }

    [Fact]
    public void Read_TranslationInNfd_KeepsTranslationUnnormalized()
    {
        var path = _folder.CreateFile("summer\te\u0301te\u0301");

        var result = FileReader.Read(path);

        AssertExercises(result, ("summer", "e\u0301te\u0301"));
    }

    [Fact]
    public void Read_FileIdLine_IsIgnoredAsComment()
    {
        var path = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat");

        var result = FileReader.Read(path);

        AssertExercises(result, ("cat", "chat"));
    }

    [Fact]
    public void Read_ValidFile_ReturnsExercisesWithZeroSuccessAmount()
    {
        var path = _folder.CreateFile("cat\tchat\ndog\tchien");

        var result = FileReader.Read(path);

        var exercises = Assert.IsType<ReadResult.Exercises>(result);
        Assert.Equal([0, 0], exercises.Items.Select(e => e.SuccessAmount));
    }

    [Theory]
    [InlineData("cat\tchat\ndog chien", 2)]
    [InlineData("cat\tchat\tchien", 1)]
    [InlineData("cat\t", 1)]
    public void Read_InvalidExerciseLine_ReturnsInvalidStructureOnThatLine(string content, int expectedLine)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal(expectedLine, InvalidLine(result));
    }

    [Theory]
    [InlineData("\tchat")]
    [InlineData("   \t  chat")]
    [InlineData("cat\t   ")]
    public void Read_LineWithOnlyOneNonEmptyPart_ReturnsInvalidStructureOnLine1(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal(1, InvalidLine(result));
    }

    [Fact]
    public void Read_InvalidLineAfterBlankAndCommentLines_CountsEveryPhysicalLine()
    {
        var path = _folder.CreateFile("\n# animals\n   \ndog chien");

        var result = FileReader.Read(path);

        Assert.Equal(4, InvalidLine(result));
    }

    [Fact]
    public void Read_SeveralInvalidLines_ReturnsFirstInvalidLine()
    {
        var path = _folder.CreateFile("cat\tchat\nhouse maison\ndog\tchien\nbird oiseau");

        var result = FileReader.Read(path);

        Assert.Equal(2, InvalidLine(result));
    }

    [Fact]
    public void Read_InvalidLineWithCrlfLineEndings_ReturnsInvalidStructureOnThatLine()
    {
        var path = _folder.CreateFile("cat\tchat\r\n\r\ndog chien\r\n");

        var result = FileReader.Read(path);

        Assert.Equal(3, InvalidLine(result));
    }

    [Fact]
    public void Read_InvalidLineInFileWithBom_ReturnsInvalidStructureOnThatLine()
    {
        var path = _folder.CreateFileWithBom("cat\tchat\ndog chien");

        var result = FileReader.Read(path);

        Assert.Equal(2, InvalidLine(result));
    }

    [Fact]
    public void Read_FirstLineInvalidInFileWithBom_ReturnsInvalidStructureOnLine1()
    {
        var path = _folder.CreateFileWithBom("dog chien");

        var result = FileReader.Read(path);

        Assert.Equal(1, InvalidLine(result));
    }

    [Theory]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9 })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xC3, 0xA9, 0x74, 0xC3 })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xA9, 0x74, 0xC3, 0xA9 })]
    [InlineData(new byte[] { 0x23, 0x20, 0xE9, 0x74, 0xE9, 0x0A, 0x63, 0x61, 0x74, 0x09, 0x63, 0x68, 0x61, 0x74 })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xC0, 0xAF })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xED, 0xA0, 0x80 })]
    public void Read_FileNotValidUtf8_ReturnsInvalidEncoding(byte[] bytes)
    {
        var path = _folder.CreateFile(bytes);

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.InvalidEncoding>(result);
    }

    [Theory]
    [InlineData(new byte[] { 0x64, 0x6F, 0x67, 0x20, 0x63, 0x68, 0x69, 0x65, 0x6E, 0x0A, 0x23, 0x20, 0xE9 })]
    [InlineData(new byte[] { 0x64, 0x6F, 0x67, 0x20, 0x63, 0x68, 0x69, 0x65, 0x6E, 0x0A, 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9 })]
    public void Read_InvalidLineBeforeInvalidUtf8Byte_ReturnsInvalidEncoding(byte[] bytes)
    {
        var path = _folder.CreateFile(bytes);

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.InvalidEncoding>(result);
    }

    [Fact]
    public void Read_ZeroByteFile_ReturnsEmpty()
    {
        var path = _folder.CreateFile([]);

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.Empty>(result);
    }

    [Fact]
    public void Read_BomOnly_ReturnsEmpty()
    {
        var path = _folder.CreateFile([0xEF, 0xBB, 0xBF]);

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.Empty>(result);
    }

    [Theory]
    [InlineData("# only a comment")]
    [InlineData("# animals\n   # food\n")]
    [InlineData("\n\n")]
    [InlineData("   \n \t \n")]
    [InlineData("\r\n\r\n")]
    [InlineData("# vocabdrill-id: 7f3a9c2e")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\r\n\r\n# animaux\r\n")]
    public void Read_OnlyBlankAndCommentLines_ReturnsEmpty(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.Empty>(result);
    }

    [Fact]
    public void Read_BomFollowedByBlankAndCommentLines_ReturnsEmpty()
    {
        var path = _folder.CreateFileWithBom("# vocabdrill-id: 7f3a9c2e\n\n");

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.Empty>(result);
    }

    [Fact]
    public void Read_FileDeletedAfterCreation_ReturnsNotFound()
    {
        var path = _folder.CreateFile("cat\tchat");
        File.Delete(path);

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.NotFound>(result);
    }

    [Fact]
    public void Read_FolderDeletedAfterCreation_ReturnsNotFound()
    {
        var folder = _folder.CreateFolder("animaux");
        var path = _folder.CreateFile("cat\tchat", Path.Combine("animaux", "file.txt"));
        Directory.Delete(folder, recursive: true);

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.NotFound>(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void Read_FileWithoutReadPermission_ReturnsAccessDenied()
    {
        var path = _folder.CreateUnreadableFile("cat\tchat");

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.AccessDenied>(result);
    }

    [Fact]
    public void Read_OtherIoError_ReturnsReadFailedWithExceptionMessage()
    {
        var path = _folder.CreateFile("cat\tchat");

        var result = FileReader.Read(path, _ => throw new IOException("Input/output error"));

        var failed = Assert.IsType<ReadResult.ReadFailed>(result);
        Assert.Equal("Input/output error", failed.Reason);
    }

    private static void AssertExercises(ReadResult result, params (string Original, string Translation)[] expected)
    {
        var exercises = Assert.IsType<ReadResult.Exercises>(result);
        (string Original, string Translation)[] actual = [.. exercises.Items.Select(e => (e.Original, e.Translation))];
        Assert.Equal(expected, actual, EqualityComparer<(string Original, string Translation)>.Default);
    }

    private static int InvalidLine(ReadResult result)
    {
        var invalid = Assert.IsType<ReadResult.InvalidStructure>(result);
        return invalid.Line;
    }
}
