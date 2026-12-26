using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class FileReaderTests : IDisposable
{
    private static readonly string CatListPath = Path.Combine("content", "French", "cat", "cat.txt");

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
    [InlineData("# vocabdrill-speak: original\ncat\tchat")]
    [InlineData("# vocabdrill-speak: translation\ncat\tchat")]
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
    [InlineData("---\na cat\tun chat", 1)]
    [InlineData("-----\nTheory\n-----\na cat\tun chat", 1)]
    [InlineData("a b\n----\nTheory", 1)]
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
    [InlineData(new byte[] { 0x2D, 0x2D, 0x2D, 0x2D, 0x0A, 0xE9, 0x74, 0xE9 })]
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
    [InlineData("# vocabdrill-speak: original")]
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
    public void Read_OtherIoError_ReturnsReadFailed()
    {
        var path = _folder.CreateFile("cat\tchat");

        var result = FileReader.Read(path, _ => throw new IOException("Input/output error"));

        Assert.IsType<ReadResult.ReadFailed>(result);
    }

    [Theory]
    [InlineData("----\nSome theory\n----\na cat\tun chat", "Some theory")]
    [InlineData("  ---- \nTheory\n----\na cat\tun chat", "Theory")]
    [InlineData("\t----\t\nTheory\n----\na cat\tun chat", "Theory")]
    [InlineData("----\n----\na cat\tun chat", "")]
    [InlineData("----\r\nSome theory\r\n----\r\na cat\tun chat\r\n", "Some theory")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n----\nSome theory\n----\na cat\tun chat", "Some theory")]
    [InlineData("# animals\n\n----\nSome theory\n----\n\na cat\tun chat", "Some theory")]
    [InlineData("----\nA\n----\n----\nB\n----\na cat\tun chat", "A\n\nB")]
    [InlineData("----\nA\n----\n\n# animals\n----\nB\n----\na cat\tun chat", "A\n\nB")]
    [InlineData("----\nfirst\tpremier\n----\na cat\tun chat", "first\tpremier")]
    [InlineData("----\n# not a comment\n----\na cat\tun chat", "# not a comment")]
    [InlineData("----\nsummer\nété\n----\na cat\tun chat", "summer\nété")]
    [InlineData("a cat\tun chat\na window\tune fenêtre\n----\nWindow in a house\n----", "")]
    [InlineData("----\n----\n----\nA\n----\na cat\tun chat", "A")]
    [InlineData("----\nA\n----\n----\n----\na cat\tun chat", "A")]
    [InlineData("  ----\r\nSome theory\r\n  ----  \r\na cat\tun chat\r\n", "Some theory")]
    [InlineData("----\n# vocabdrill-speak: original\n----\ncat\tchat", "# vocabdrill-speak: original")]
    [InlineData("# vocabdrill-audio: cat.wav\n----\nTheory\n----\ncat\tchat", "Theory")]
    [InlineData("----\n# vocabdrill-audio: cat.wav\n----\ncat\tchat", "# vocabdrill-audio: cat.wav")]
    public void Read_FileWithNotesBlocks_ReturnsFileNotesFromBlocksAboveFirstExercise(string content, string expectedNotes)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal(expectedNotes, FileNotes(result));
    }

    [Fact]
    public void Read_FileWithBomAndNotesBlockFirst_ReturnsFileNotes()
    {
        var path = _folder.CreateFileWithBom("----\nSome theory\n----\na cat\tun chat");

        var result = FileReader.Read(path);

        Assert.Equal("Some theory", FileNotes(result));
    }

    [Fact]
    public void Read_FileNotesBlockAboveFirstExercise_ReturnsExerciseWithoutTip()
    {
        var path = _folder.CreateFile("----\nSome theory\n----\na cat\tun chat");

        var result = FileReader.Read(path);

        AssertExercisesWithTips(result, ("a cat", "un chat", ""));
    }

    [Theory]
    [InlineData("a cat\tun chat\n----\nA pet\n----", "A pet")]
    [InlineData("a cat\tun chat\n----\n# not a comment\n\ntwo\twords\n----", "# not a comment\n\ntwo\twords")]
    [InlineData("a cat\tun chat\n----\nA\n----\n----\nB\n----", "A\n\nB")]
    [InlineData("a cat\tun chat\n----\nA\n----\n\n# animals\n----\nB\n----", "A\n\nB")]
    [InlineData("a cat\tun chat\n----\nA pet  \t\n----", "A pet")]
    [InlineData("a cat\tun chat\n----\nA\n   \nB\n----", "A\n\nB")]
    [InlineData("a cat\tun chat\n----\n\n  \nA pet\n\n\t\n----", "A pet")]
    [InlineData("a cat\tun chat\n----\n  a black cat\n----", "  a black cat")]
    [InlineData("a cat\tun chat\n----\n\tun chat noir\n----", "\tun chat noir")]
    [InlineData("a cat\tun chat\n----\n---\n-----\n----", "---\n-----")]
    [InlineData("a cat\tun chat\n----\n----", "")]
    [InlineData("a cat\tun chat\n----\n\n   \n----", "")]
    [InlineData("a cat\tun chat\n ----  \nA pet\n\t----\n", "A pet")]
    [InlineData("a cat\tun chat\r\n----\r\nA\r\n\r\nB\r\n----\r\n", "A\n\nB")]
    [InlineData("a cat\tun chat\n----\nun été, un garçon\n----", "un été, un garçon")]
    [InlineData("a cat\tun chat\n----\n----\n----\nA pet\n----", "A pet")]
    [InlineData("a cat\tun chat\n----\nA pet\n----\n----\n----", "A pet")]
    [InlineData("a cat\tun chat\r\n----\r\n  \r\nA pet\r\n----", "A pet")]
    [InlineData("a cat\tun chat\r\n  ----\r\nA pet\r\n  ----  \r\n", "A pet")]
    public void Read_NotesBlockBelowOnlyExercise_ReturnsTipOfExercise(string content, string expectedTip)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        AssertExercisesWithTips(result, ("a cat", "un chat", expectedTip));
    }

    [Fact]
    public void Read_NotesBlockAfterLastExercise_AttachesTipToLastExercise()
    {
        var path = _folder.CreateFile("a cat\tun chat\na window\tune fenêtre\n----\nWindow in a house\n----");

        var result = FileReader.Read(path);

        AssertExercisesWithTips(result, ("a cat", "un chat", ""), ("a window", "une fenêtre", "Window in a house"));
    }

    [Fact]
    public void Read_NotesBlockBetweenExercises_AttachesTipToExerciseAbove()
    {
        var path = _folder.CreateFile("a cat\tun chat\n----\nA pet\n----\na window\tune fenêtre");

        var result = FileReader.Read(path);

        AssertExercisesWithTips(result, ("a cat", "un chat", "A pet"), ("a window", "une fenêtre", ""));
    }

    [Fact]
    public void Read_NotesBlockAfterBlankAndCommentLinesBelowExercise_AttachesTipToExerciseAbove()
    {
        var path = _folder.CreateFile("a cat\tun chat\n\n# animals\n----\nA pet\n----\n\na window\tune fenêtre");

        var result = FileReader.Read(path);

        AssertExercisesWithTips(result, ("a cat", "un chat", "A pet"), ("a window", "une fenêtre", ""));
    }

    [Fact]
    public void Read_FileNotesAndExerciseNotes_KeepsThemApart()
    {
        var path = _folder.CreateFile("----\nSome theory\n----\na cat\tun chat\n----\nA pet\n----\na window\tune fenêtre");

        var result = FileReader.Read(path);

        AssertExercisesWithTips(result, ("a cat", "un chat", "A pet"), ("a window", "une fenêtre", ""));
    }

    [Theory]
    [InlineData("----\nOnly theory\n----")]
    [InlineData("----\n----")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n----\nOnly theory\n----\n")]
    [InlineData("----\r\nfirst\tpremier\r\n----\r\n")]
    [InlineData("----\nA\n----\n\n# animals\n----\nB\n----\n")]
    public void Read_OnlyNotesBlankAndCommentLines_ReturnsEmpty(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.IsType<ReadResult.Empty>(result);
    }

    [Theory]
    [InlineData("a cat\tun chat\n----\nWindow in a house", 2)]
    [InlineData("----\nTheory", 1)]
    [InlineData("----", 1)]
    [InlineData("  ----  \nTheory", 1)]
    [InlineData("a cat\tun chat\n----\nA\n----\n----\nB", 5)]
    [InlineData("a cat\tun chat\n----\ndog chien", 2)]
    [InlineData("a cat\tun chat\n----\n---\n-----\n", 2)]
    [InlineData("a cat\tun chat\r\n----\r\nA pet\r\n", 2)]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n\n----\nTheory\n", 3)]
    public void Read_NotesBlockWithoutClosingDelimiter_ReturnsNotesNotClosedOnOpeningLine(string content, int expectedLine)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        var notClosed = Assert.IsType<ReadResult.NotesNotClosed>(result);
        Assert.Equal(expectedLine, notClosed.Line);
    }

    [Fact]
    public void Read_NotesBlockWithoutClosingDelimiterInFileWithBom_ReturnsNotesNotClosedOnOpeningLine()
    {
        var path = _folder.CreateFileWithBom("----\nTheory");

        var result = FileReader.Read(path);

        var notClosed = Assert.IsType<ReadResult.NotesNotClosed>(result);
        Assert.Equal(1, notClosed.Line);
    }

    [Theory]
    [InlineData("----\nTheory\n----\ndog chien", 4)]
    [InlineData("a cat\tun chat\n----\nA pet\n----\ndog chien", 5)]
    [InlineData("a cat\tun chat\r\n----\r\nA pet\r\n----\r\ndog chien\r\n", 5)]
    public void Read_InvalidLineAfterClosedNotesBlock_ReturnsInvalidStructureOnThatLine(string content, int expectedLine)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal(expectedLine, InvalidLine(result));
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-speak: original\ncat\tchat")]
    [InlineData("# vocabdrill-speak: original\ncat\tchat")]
    [InlineData("  # vocabdrill-speak: original  \ncat\tchat")]
    [InlineData("\t# vocabdrill-speak: original\t\ncat\tchat")]
    [InlineData("# vocabdrill-speak: translation\n# vocabdrill-speak: original\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\r\n# vocabdrill-speak: original\r\ncat\tchat\r\n")]
    [InlineData("# animals\n\n# vocabdrill-speak: original\n\ncat\tchat\ndog\tchien")]
    [InlineData("----\nSome theory\n----\n# vocabdrill-speak: original\ncat\tchat")]
    public void Read_SpeakOriginalLineAboveFirstExercise_ReturnsSpokenSideOriginal(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal(SpokenSide.Original, SpokenSideOf(result));
    }

    [Fact]
    public void Read_BomFollowedBySpeakOriginalLine_ReturnsSpokenSideOriginal()
    {
        var path = _folder.CreateFileWithBom("# vocabdrill-speak: original\ncat\tchat");

        var result = FileReader.Read(path);

        Assert.Equal(SpokenSide.Original, SpokenSideOf(result));
    }

    [Theory]
    [InlineData("cat\tchat")]
    [InlineData("# vocabdrill-speak: translation\ncat\tchat")]
    [InlineData("# vocabdrill-speak: original\n# vocabdrill-speak: translation\ncat\tchat")]
    [InlineData("# vocabdrill-speak: Original\ncat\tchat")]
    [InlineData("# vocabdrill-speak: both\ncat\tchat")]
    [InlineData("# vocabdrill-speak:  original\ncat\tchat")]
    [InlineData("cat\tchat\n# vocabdrill-speak: original")]
    [InlineData("cat\tchat\n# vocabdrill-speak: original\ndog\tchien")]
    [InlineData("----\n# vocabdrill-speak: original\n----\ncat\tchat")]
    [InlineData("cat\tchat\n----\n# vocabdrill-speak: original\n----")]
    public void Read_NoSpeakOriginalLineAboveFirstExercise_ReturnsSpokenSideTranslation(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal(SpokenSide.Translation, SpokenSideOf(result));
    }

    [Theory]
    [InlineData("# vocabdrill-type: pronunciation\nun chat (a cat)\tun chat (a cat)")]
    [InlineData("  # vocabdrill-type: pronunciation \t\nun chat (a cat)\tun chat (a cat)")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\r\n# vocabdrill-type: pronunciation\r\nun chat (a cat)\tun chat (a cat)\r\n")]
    [InlineData("# animals\n\n# vocabdrill-type: pronunciation\n\nun chat (a cat)\tun chat (a cat)")]
    [InlineData("----\nSome theory\n----\n# vocabdrill-type: pronunciation\nun chat (a cat)\tun chat (a cat)")]
    [InlineData("# vocabdrill-type: translation\n# vocabdrill-type: pronunciation\nun chat (a cat)\tun chat (a cat)")]
    [InlineData("# vocabdrill-type: pronunciation\n# vocabdrill-type: writing\nun chat (a cat)\tun chat (a cat)")]
    [InlineData("# vocabdrill-type: pronunciation\nun chat (a cat)\tun chat (a cat)\n# vocabdrill-type: translation")]
    public void Read_TypePronunciationLineAboveFirstExercise_ReturnsTypePronunciation(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal([ExerciseType.Pronunciation], TypesOf(result));
    }

    [Fact]
    public void Read_BomFollowedByTypePronunciationLine_ReturnsTypePronunciation()
    {
        var path = _folder.CreateFileWithBom("# vocabdrill-type: pronunciation\nun chat (a cat)\tun chat (a cat)");

        var result = FileReader.Read(path);

        Assert.Equal([ExerciseType.Pronunciation], TypesOf(result));
    }

    [Fact]
    public void Read_TypePronunciationLineAboveSeveralExercises_SetsTypeOfEveryExercise()
    {
        var path = _folder.CreateFile(
            "# vocabdrill-type: pronunciation\nun chat (a cat)\tun chat (a cat)\n\nun chien (a dog)\tun chien (a dog)\nl'été (summer)\tl'été (summer)");

        var result = FileReader.Read(path);

        Assert.Equal([ExerciseType.Pronunciation, ExerciseType.Pronunciation, ExerciseType.Pronunciation], TypesOf(result));
    }

    [Theory]
    [InlineData("cat\tchat")]
    [InlineData("un chat (a cat)\tun chat (a cat)")]
    [InlineData("# vocabdrill-type: translation\ncat\tchat")]
    [InlineData("# vocabdrill-type: pronunciation\n# vocabdrill-type: translation\ncat\tchat")]
    [InlineData("# vocabdrill-type: Pronunciation\ncat\tchat")]
    [InlineData("# vocabdrill-type: PRONUNCIATION\ncat\tchat")]
    [InlineData("# vocabdrill-type: writing\ncat\tchat")]
    [InlineData("# vocabdrill-type: reading\ncat\tchat")]
    [InlineData("# vocabdrill-type: listening\ncat\tchat")]
    [InlineData("# vocabdrill-type:\ncat\tchat")]
    [InlineData("# vocabdrill-type:pronunciation\ncat\tchat")]
    [InlineData("# vocabdrill-type:  pronunciation\ncat\tchat")]
    [InlineData("# vocabdrill-type: pronunciation please\ncat\tchat")]
    [InlineData("#vocabdrill-type: pronunciation\ncat\tchat")]
    [InlineData("cat\tchat\n# vocabdrill-type: pronunciation")]
    [InlineData("----\n# vocabdrill-type: pronunciation\n----\ncat\tchat")]
    [InlineData("cat\tchat\n----\n# vocabdrill-type: pronunciation\n----")]
    public void Read_NoTypePronunciationLineAboveFirstExercise_ReturnsTypeTranslation(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal([ExerciseType.Translation], TypesOf(result));
    }

    [Fact]
    public void Read_TypePronunciationLineBetweenExercises_KeepsTypeTranslationOfEveryExercise()
    {
        var path = _folder.CreateFile("cat\tchat\n# vocabdrill-type: pronunciation\ndog\tchien");

        var result = FileReader.Read(path);

        Assert.Equal([ExerciseType.Translation, ExerciseType.Translation], TypesOf(result));
    }

    [Theory]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-speak: original\n# vocabdrill-type: pronunciation\ncat\tchat")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-type: pronunciation\n# vocabdrill-speak: original\ncat\tchat")]
    public void Read_TypeAndSpeakLinesInAnyOrder_ReturnsBothTypeAndSpokenSide(string content)
    {
        var path = _folder.CreateFile(content);

        var result = FileReader.Read(path);

        Assert.Equal([ExerciseType.Pronunciation], TypesOf(result));
        Assert.Equal(SpokenSide.Original, SpokenSideOf(result));
    }

    [Fact]
    public void Read_TypeLineBetweenAudioLineAndExercise_ReturnsBothTypeAndRecording()
    {
        var result = ReadCatList("# vocabdrill-audio: cat.wav\n# vocabdrill-type: pronunciation\ncat\tchat");

        Assert.Equal([ExerciseType.Pronunciation], TypesOf(result));
        Assert.Equal(CatListRecording("cat.wav"), Assert.Single(Recordings(result)));
    }

    [Fact]
    public void Read_AudioLineAboveExercise_ReturnsRecordingInFolderOfContentFile()
    {
        var result = ReadCatList("# vocabdrill-audio: cat.wav\ncat\tchat");

        Assert.Equal(CatListRecording("cat.wav"), Assert.Single(Recordings(result)));
    }

    [Theory]
    [InlineData("# vocabdrill-audio: a.wav\n\n# x\ncat\tchat", "a.wav")]
    [InlineData("# vocabdrill-audio: a.wav\n# vocabdrill-audio: b.wav\ncat\tchat", "b.wav")]
    [InlineData("# vocabdrill-audio: cat.Wav\ncat\tchat", "cat.Wav")]
    [InlineData("# vocabdrill-audio: cat.wav\r\ncat\tchat\r\n", "cat.wav")]
    [InlineData("# vocabdrill-audio: cat.wav\n----\nTheory\n----\ncat\tchat", "cat.wav")]
    [InlineData("# vocabdrill-id: 7f3a9c2e\n# vocabdrill-speak: original\n# vocabdrill-audio: cat.wav\ncat\tchat", "cat.wav")]
    [InlineData("# vocabdrill-audio: été.wav\nsummer\tété", "été.wav")]
    [InlineData("# vocabdrill-audio:cat.wav\ncat\tchat", "cat.wav")]
    [InlineData("# vocabdrill-audio: .wav\ncat\tchat", ".wav")]
    public void Read_ValidAudioLineAboveOnlyExercise_ReturnsNamedRecording(string content, string expectedName)
    {
        var result = ReadCatList(content);

        Assert.Equal(CatListRecording(expectedName), Assert.Single(Recordings(result)));
    }

    [Theory]
    [InlineData("  # vocabdrill-audio:   my cat.WAV  \ncat\tchat", "my cat.WAV")]
    [InlineData("\t# vocabdrill-audio:\tcat.wav\t\ncat\tchat", "cat.wav")]
    public void Read_AudioLineWithSurroundingWhitespace_ReturnsRecordingWithTrimmedName(string content, string expectedName)
    {
        var result = ReadCatList(content);

        Assert.Equal(CatListRecording(expectedName), Assert.Single(Recordings(result)));
    }

    [Fact]
    public void Read_FileWithBomFollowedByAudioLine_ReturnsRecording()
    {
        var result = FileReader.Read(CatListPath, _ => [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("# vocabdrill-audio: cat.wav\ncat\tchat")]);

        Assert.Equal(CatListRecording("cat.wav"), Assert.Single(Recordings(result)));
    }

    [Fact]
    public void Read_AudioLineAboveFirstOfTwoExercises_SetsRecordingOfFirstOnly()
    {
        var result = ReadCatList("# vocabdrill-audio: a.wav\n\n# x\ncat\tchat\ndog\tchien");

        Assert.Equal([CatListRecording("a.wav"), ""], Recordings(result), StringComparer.Ordinal);
    }

    [Fact]
    public void Read_AudioLineBetweenNotesBlocksBelowExercise_SetsRecordingOfNextExercise()
    {
        var result = ReadCatList("cat\tchat\n----\nNote\n----\n# vocabdrill-audio: dog.wav\n----\nNote\n----\ndog\tchien");

        Assert.Equal(["", CatListRecording("dog.wav")], Recordings(result), StringComparer.Ordinal);
    }

    [Fact]
    public void Read_AudioLinesAboveEachExercise_SetsEachRecording()
    {
        var result = ReadCatList("# vocabdrill-audio: cat.wav\ncat\tchat\n# vocabdrill-audio: dog.wav\ndog\tchien");

        Assert.Equal([CatListRecording("cat.wav"), CatListRecording("dog.wav")], Recordings(result), StringComparer.Ordinal);
    }

    [Theory]
    [InlineData("cat\tchat")]
    [InlineData("# vocabdrill-audio: cat.mp3\ncat\tchat")]
    [InlineData("# vocabdrill-audio: sounds/cat.wav\ncat\tchat")]
    [InlineData("# vocabdrill-audio: ..\\cat.wav\ncat\tchat")]
    [InlineData("# vocabdrill-audio: /cat.wav\ncat\tchat")]
    [InlineData("# vocabdrill-audio: \\cat.wav\ncat\tchat")]
    [InlineData("# vocabdrill-audio:\ncat\tchat")]
    [InlineData("# vocabdrill-audio:   \ncat\tchat")]
    [InlineData("# vocabdrill-audio: .wav.mp3\ncat\tchat")]
    [InlineData("# Vocabdrill-Audio: cat.wav\ncat\tchat")]
    [InlineData("#vocabdrill-audio: cat.wav\ncat\tchat")]
    [InlineData("cat\tchat\n# vocabdrill-audio: cat.wav")]
    [InlineData("----\n# vocabdrill-audio: cat.wav\n----\ncat\tchat")]
    public void Read_NoValidAudioLineAboveExercise_ReturnsEmptyRecording(string content)
    {
        var result = ReadCatList(content);

        Assert.Equal("", Assert.Single(Recordings(result)));
    }

    [Theory]
    [InlineData("# vocabdrill-audio: a.wav\n# vocabdrill-audio: cat.mp3\ncat\tchat")]
    [InlineData("# vocabdrill-audio: a.wav\n# vocabdrill-audio: sounds/cat.wav\ncat\tchat")]
    [InlineData("# vocabdrill-audio: a.wav\n# vocabdrill-audio: ..\\cat.wav\ncat\tchat")]
    [InlineData("# vocabdrill-audio: a.wav\n# vocabdrill-audio:\ncat\tchat")]
    [InlineData("# vocabdrill-audio: a.wav\n# Vocabdrill-Audio: cat.wav\ncat\tchat")]
    [InlineData("# vocabdrill-audio: a.wav\n----\n# vocabdrill-audio: cat.wav\n----\ncat\tchat")]
    public void Read_IgnoredAudioLineAfterValidAudioLine_KeepsValidRecording(string content)
    {
        var result = ReadCatList(content);

        Assert.Equal(CatListRecording("a.wav"), Assert.Single(Recordings(result)));
    }

    [Fact]
    public void Read_AudioLineBelowLastExercise_LeavesRecordingOfExerciseAbove()
    {
        var result = ReadCatList("# vocabdrill-audio: a.wav\ncat\tchat\n# vocabdrill-audio: b.wav");

        Assert.Equal(CatListRecording("a.wav"), Assert.Single(Recordings(result)));
    }

    private static void AssertExercises(ReadResult result, params (string Original, string Translation)[] expected)
    {
        var exercises = Assert.IsType<ReadResult.Exercises>(result);
        (string Original, string Translation)[] actual = [.. exercises.Items.Select(e => (e.Original, e.Translation))];
        Assert.Equal(expected, actual, EqualityComparer<(string Original, string Translation)>.Default);
    }

    private static void AssertExercisesWithTips(
        ReadResult result,
        params (string Original, string Translation, string Tip)[] expected)
    {
        var exercises = Assert.IsType<ReadResult.Exercises>(result);
        (string Original, string Translation, string Tip)[] actual =
            [.. exercises.Items.Select(e => (e.Original, e.Translation, e.Tip))];
        Assert.Equal(expected, actual, EqualityComparer<(string Original, string Translation, string Tip)>.Default);
    }

    private static string FileNotes(ReadResult result) => Assert.IsType<ReadResult.Exercises>(result).Notes;

    private static SpokenSide SpokenSideOf(ReadResult result) => Assert.IsType<ReadResult.Exercises>(result).SpokenSide;

    private static ExerciseType[] TypesOf(ReadResult result) =>
        [.. Assert.IsType<ReadResult.Exercises>(result).Items.Select(e => e.Type)];

    private static string CatListRecording(string name) => Path.Combine("content", "French", "cat", name);

    private static ReadResult ReadCatList(string content) =>
        FileReader.Read(CatListPath, _ => Encoding.UTF8.GetBytes(content));

    private static string[] Recordings(ReadResult result) =>
        [.. Assert.IsType<ReadResult.Exercises>(result).Items.Select(e => e.Recording)];

    private static int InvalidLine(ReadResult result)
    {
        var invalid = Assert.IsType<ReadResult.InvalidStructure>(result);
        return invalid.Line;
    }
}
