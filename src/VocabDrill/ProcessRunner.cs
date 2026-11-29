namespace VocabDrill;

internal sealed class ProcessRunner : IProcessRunner
{
    public bool TryRun(string fileName, IReadOnlyList<string> arguments, out string output) =>
        throw new NotImplementedException();

    public void Start(string fileName, IReadOnlyList<string> arguments) =>
        throw new NotImplementedException();
}
