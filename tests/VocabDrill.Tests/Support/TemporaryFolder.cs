namespace VocabDrill.Tests.Support;

internal sealed class TemporaryFolder : IDisposable
{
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
        CreateFile(new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content), name);

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
