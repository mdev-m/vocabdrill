using System.Runtime.Versioning;
using System.Text;

namespace VocabDrill.Tests.Support;

internal sealed class TemporaryFolder : IDisposable
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly List<string> _unreadableFiles = [];

    public TemporaryFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vocabdrill-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string CreateFile(byte[] bytes, string name = "file.txt")
    {
        var path = System.IO.Path.Combine(Path, name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    public string CreateFile(string content, string name = "file.txt") =>
        CreateFile(Utf8WithoutBom.GetBytes(content), name);

    public string CreateFileWithBom(string content, string name = "file.txt") =>
        CreateFile([0xEF, 0xBB, 0xBF, .. Utf8WithoutBom.GetBytes(content)], name);

    public string CreateFolder(string name) =>
        Directory.CreateDirectory(System.IO.Path.Combine(Path, name)).FullName;

    [UnsupportedOSPlatform("windows")]
    public string CreateUnreadableFile(string content, string name = "file.txt")
    {
        var path = CreateFile(content, name);
        _unreadableFiles.Add(path);
        File.SetUnixFileMode(path, UnixFileMode.None);
        return path;
    }

    public void Dispose()
    {
        if (!OperatingSystem.IsWindows())
        {
            foreach (var path in _unreadableFiles)
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }

        Directory.Delete(Path, recursive: true);
    }
}
