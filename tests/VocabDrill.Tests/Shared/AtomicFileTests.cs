using System.Runtime.Versioning;
using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class AtomicFileTests : IDisposable
{
    private const string FileName = "words.txt";

    private const string TemporaryName = ".words.txt.vocabdrill-tmp";

    private const UnixFileMode UnusualMode =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherExecute;

    private const UnixFileMode ReadOnlyMode =
        UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead;

    private static readonly byte[] NewBytes = Encoding.UTF8.GetBytes("summer\tété\n");

    private static readonly DateTime PastTime = new(2024, 1, 15, 9, 30, 0, DateTimeKind.Utc);

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private string TemporaryPath => Path.Combine(_folder.Path, TemporaryName);

    [Fact]
    public void TryReplace_ExistingFile_ReturnsTrue()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);

        var result = AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.True(result);
    }

    [Fact]
    public void TryReplace_ExistingFile_WritesExactBytes()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.Equal(NewBytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void TryReplace_ExistingFile_LeavesNoTemporaryFile()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.False(File.Exists(TemporaryPath));
    }

    [Fact]
    public void TryReplace_LeftoverTemporaryFile_WritesExactBytes()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);
        _folder.CreateFile("dog\tchien\nbird\toiseau\nhorse\tcheval\n", TemporaryName);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.Equal(NewBytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void TryReplace_LeftoverTemporaryFile_LeavesNoTemporaryFile()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);
        _folder.CreateFile("dog\tchien\n", TemporaryName);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.False(File.Exists(TemporaryPath));
    }

    [Fact]
    public void TryReplace_TargetIsDirectory_ReturnsFalse()
    {
        var path = _folder.CreateFolder(FileName);

        var result = AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.False(result);
    }

    [Fact]
    public void TryReplace_TargetIsDirectory_DeletesTemporaryFile()
    {
        var path = _folder.CreateFolder(FileName);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.False(File.Exists(TemporaryPath));
    }

    [Fact]
    public void TryReplace_TargetIsDirectory_LeavesDirectoryUntouched()
    {
        var path = _folder.CreateFolder(FileName);
        File.WriteAllText(Path.Combine(path, "cat.txt"), "cat\tchat\n");

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.Equal([Path.Combine(path, "cat.txt")], Directory.GetFileSystemEntries(path));
    }

    [Fact]
    public void TryReplace_MissingFolder_ReturnsFalse()
    {
        var path = Path.Combine(_folder.Path, "missing", FileName);

        var result = AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.False(result);
    }

    [Fact]
    public void TryReplace_MissingFolder_CreatesNothing()
    {
        var path = Path.Combine(_folder.Path, "missing", FileName);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.Empty(Directory.GetFileSystemEntries(_folder.Path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void TryReplace_ReadOnlyFolder_ReturnsFalse()
    {
        var folder = _folder.CreateFolder("lists");
        var path = Path.Combine(folder, FileName);
        File.WriteAllText(path, "cat\tchat\n");
        _folder.MakeFolderReadOnly(folder);

        var result = AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.False(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void TryReplace_ReadOnlyFolder_CreatesNoTemporaryFile()
    {
        var folder = _folder.CreateFolder("lists");
        var path = Path.Combine(folder, FileName);
        File.WriteAllText(path, "cat\tchat\n");
        _folder.MakeFolderReadOnly(folder);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.Equal([path], Directory.GetFileSystemEntries(folder));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void TryReplace_ReadOnlyFolder_LeavesFileUnchanged()
    {
        var folder = _folder.CreateFolder("lists");
        var path = Path.Combine(folder, FileName);
        File.WriteAllText(path, "cat\tchat\n");
        _folder.MakeFolderReadOnly(folder);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.Equal("cat\tchat\n", File.ReadAllText(path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void TryReplace_ReadOnlyLeftoverTemporaryFile_KeepsLeftover()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);
        _folder.CreateFile("dog\tchien\n", TemporaryName);
        _folder.MakeFileReadOnly(TemporaryName);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.Equal("dog\tchien\n", File.ReadAllText(TemporaryPath));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void TryReplace_ReadOnlyLeftoverTemporaryFile_ReturnsFalse()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);
        _folder.CreateFile("dog\tchien\n", TemporaryName);
        _folder.MakeFileReadOnly(TemporaryName);

        var result = AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.False(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void TryReplace_KeepUnixFileMode_KeepsMode()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);
        File.SetUnixFileMode(path, UnusualMode);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.UnixFileMode);

        Assert.Equal(UnusualMode, File.GetUnixFileMode(path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void TryReplace_KeepNothing_DoesNotKeepMode()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);
        File.SetUnixFileMode(path, UnusualMode);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.NotEqual(UnusualMode, File.GetUnixFileMode(path));
    }

    [MacOSFact]
    public void TryReplace_KeepCreationTime_KeepsCreationTime()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);
        File.SetCreationTimeUtc(path, PastTime);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.CreationTime);

        Assert.Equal(PastTime, File.GetCreationTimeUtc(path));
    }

    [MacOSFact]
    public void TryReplace_KeepNothing_DoesNotKeepCreationTime()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);
        File.SetCreationTimeUtc(path, PastTime);

        AtomicFile.TryReplace(path, NewBytes, KeptMetadata.None);

        Assert.NotEqual(PastTime, File.GetCreationTimeUtc(path));
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void LacksUserWrite_ReadOnlyFile_ReturnsTrue()
    {
        _folder.CreateFile("cat\tchat\n", FileName);
        _folder.MakeFileReadOnly(FileName);

        var result = AtomicFile.LacksUserWrite(Path.Combine(_folder.Path, FileName));

        Assert.True(result);
    }

    [Fact]
    [UnsupportedOSPlatform("windows")]
    public void LacksUserWrite_UserWritableFile_ReturnsFalse()
    {
        var path = _folder.CreateFile("cat\tchat\n", FileName);
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);

        var result = AtomicFile.LacksUserWrite(path);

        Assert.False(result);
    }
}
