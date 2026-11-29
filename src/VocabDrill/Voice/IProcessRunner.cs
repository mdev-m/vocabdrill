namespace VocabDrill;

internal interface IProcessRunner
{
    bool TryRun(string fileName, IReadOnlyList<string> arguments, out string output);

    void Start(string fileName, IReadOnlyList<string> arguments);
}
