using System.Text;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class FileStampsTests : IDisposable
{
    private static readonly DateTime Written = new(2026, 12, 20, 9, 15, 0, DateTimeKind.Utc);

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Of_ExistingFile_ReturnsSizeInBytes()
    {
        var path = _folder.CreateFile(Encoding.UTF8.GetBytes("cat\tchat\nsummer\tété\n"), "food.txt");

        var stamp = FileStamps.Of(path);

        Assert.Equal(22L, Assert.IsType<FileStamp>(stamp).Size);
    }

    [Fact]
    public void Of_ExistingFile_ReturnsLastWriteTimeInUtcTicks()
    {
        var path = _folder.CreateFile(Encoding.UTF8.GetBytes("cat\tchat\n"), "food.txt");
        File.SetLastWriteTimeUtc(path, Written);

        var stamp = FileStamps.Of(path);

        Assert.Equal(Written.Ticks, Assert.IsType<FileStamp>(stamp).Modified);
    }

    [Fact]
    public void Of_MissingFile_ReturnsNull()
    {
        var stamp = FileStamps.Of(Path.Combine(_folder.Path, "food.txt"));

        Assert.Null(stamp);
    }

    [Fact]
    public void Of_FileInMissingFolder_ReturnsNull()
    {
        var stamp = FileStamps.Of(Path.Combine(_folder.Path, "French", "food.txt"));

        Assert.Null(stamp);
    }
}
