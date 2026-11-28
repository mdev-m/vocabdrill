using System.Runtime.Versioning;
using System.Text;

namespace VocabDrill.Tests.Support;

internal sealed class TemporaryFolder : IDisposable
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly List<string> _restrictedFolders = [];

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

    public string CreateSymbolicLink(string name, string target)
    {
        var path = System.IO.Path.Combine(Path, name);
        File.CreateSymbolicLink(path, target);
        return path;
    }

    [UnsupportedOSPlatform("windows")]
    public string CreateUnreadableFile(string content, string name = "file.txt")
    {
        var path = CreateFile(content, name);
        File.SetUnixFileMode(path, UnixFileMode.None);
        return path;
    }

    [UnsupportedOSPlatform("windows")]
    public void MakeFileReadOnly(string name) =>
        File.SetUnixFileMode(System.IO.Path.Combine(Path, name), UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

    [UnsupportedOSPlatform("windows")]
    public void MakeFolderReadOnly(string folder)
    {
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        _restrictedFolders.Add(folder);
    }

    [UnsupportedOSPlatform("windows")]
    public void MakeFolderUnreadable(string folder)
    {
        File.SetUnixFileMode(folder, UnixFileMode.None);
        _restrictedFolders.Add(folder);
    }

    public void Dispose()
    {
        if (!OperatingSystem.IsWindows())
        {
            foreach (var folder in _restrictedFolders)
            {
                File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }

        Directory.Delete(Path, recursive: true);
    }
}
