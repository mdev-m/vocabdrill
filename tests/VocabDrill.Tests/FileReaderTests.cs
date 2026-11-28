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

        Assert.Equal([("hello", "bonjour")], Pairs(result));
    }

    [Fact]
    public void Read_LineWithStrayWhitespaceAndDoubleTab_ReturnsTrimmedCollapsedParts()
    {
        var path = _folder.CreateFile("  I have  a dog \t\t J'ai un  chien  ");

        var result = FileReader.Read(path);

        Assert.Equal([("I have a dog", "J'ai un chien")], Pairs(result));
    }

    [Theory]
    [InlineData("cat\tchat\n\n\ndog\tchien")]
    [InlineData("cat\tchat\n   \n\ndog\tchien")]
    [InlineData("cat\tchat\n \t \n\ndog\tchien")]
    public void Read_BlankLinesBetweenExercises_ReturnsExercisesInFileOrder(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal([("cat", "chat"), ("dog", "chien")], Pairs(result));
    }

    [Theory]
    [InlineData("# animals\ncat\tchat")]
    [InlineData("   # animals\ncat\tchat")]
    public void Read_CommentLine_IsIgnored(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal([("cat", "chat")], Pairs(result));
    }

    [Fact]
    public void Read_HashInsideExerciseLine_KeepsHashInText()
    {
        var path = _folder.CreateFile("C# language\tlangage C#");

        var result = FileReader.Read(path);

        Assert.Equal([("C# language", "langage C#")], Pairs(result));
    }

    [Fact]
    public void Read_FileWithBom_ReturnsExerciseWithoutBom()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, (byte)'c', (byte)'a', (byte)'t', (byte)'\t', (byte)'c', (byte)'h', (byte)'a', (byte)'t'];
        var path = _folder.CreateFile(bytes);

        var result = FileReader.Read(path);

        Assert.Equal([("cat", "chat")], Pairs(result));
    }

    [Fact]
    public void Read_CrlfLineEndings_ReturnsExercisesWithoutCarriageReturns()
    {
        var path = _folder.CreateFile("cat\tchat\r\ndog\tchien\r\n");

        var result = FileReader.Read(path);

        Assert.Equal([("cat", "chat"), ("dog", "chien")], Pairs(result));
    }

    [Fact]
    public void Read_MultibyteUtf8Text_DecodesCharacters()
    {
        byte[] bytes = [0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xC3, 0xA9, 0x74, 0xC3, 0xA9];
        var path = _folder.CreateFile(bytes);

        var result = FileReader.Read(path);

        Assert.Equal([("summer", "été")], Pairs(result));
    }

    [Fact]
    public void Read_FileIdLine_IsIgnoredAsComment()
    {
        var path = _folder.CreateFile("# vocabdrill-id: 7f3a9c2e\ncat\tchat");

        var result = FileReader.Read(path);

        Assert.Equal([("cat", "chat")], Pairs(result));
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
        byte[] bytes = [0xEF, 0xBB, 0xBF, (byte)'c', (byte)'a', (byte)'t', (byte)'\t', (byte)'c', (byte)'h', (byte)'a', (byte)'t', (byte)'\n', (byte)'d', (byte)'o', (byte)'g', (byte)' ', (byte)'c', (byte)'h', (byte)'i', (byte)'e', (byte)'n'];
        var path = _folder.CreateFile(bytes);

        var result = FileReader.Read(path);

        Assert.Equal(2, InvalidLine(result));
    }

    [Fact]
    public void Read_FirstLineInvalidInFileWithBom_ReturnsInvalidStructureOnLine1()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, (byte)'d', (byte)'o', (byte)'g', (byte)' ', (byte)'c', (byte)'h', (byte)'i', (byte)'e', (byte)'n'];
        var path = _folder.CreateFile(bytes);

        var result = FileReader.Read(path);

        Assert.Equal(1, InvalidLine(result));
    }

    [Fact]
    public void Read_InvalidLineAfterValidExercises_ReturnsNoExercises()
    {
        var path = _folder.CreateFile("cat\tchat\ndog\tchien\nbird oiseau");

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.InvalidStructure>(result);
    }

    [Theory]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xE9, 0x74, 0xE9 })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xC3, 0xA9, 0x74, 0xC3 })]
    [InlineData(new byte[] { 0x73, 0x75, 0x6D, 0x6D, 0x65, 0x72, 0x09, 0xA9, 0x74, 0xC3, 0xA9 })]
    [InlineData(new byte[] { 0x23, 0x20, 0xE9, 0x74, 0xE9, 0x0A, 0x63, 0x61, 0x74, 0x09, 0x63, 0x68, 0x61, 0x74 })]
    public void Read_FileNotValidUtf8_ReturnsInvalidEncoding(byte[] bytes)
    {
        var path = _folder.CreateFile(bytes);

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.InvalidEncoding>(result);
    }

    private static (string Original, string Translation)[] Pairs(ReadResult result)
    {
        var exercises = Assert.IsType<ReadResult.Exercises>(result);
        return [.. exercises.Items.Select(e => (e.Original, e.Translation))];
    }

    private static int InvalidLine(ReadResult result)
    {
        var invalid = Assert.IsType<ReadResult.InvalidStructure>(result);
        return invalid.Line;
    }
}
