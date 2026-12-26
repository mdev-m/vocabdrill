namespace VocabDrill;

internal interface IProcessRunner
{
    bool TryRun(string fileName, IReadOnlyList<string> arguments, out string output);

    Action Start(string fileName, IReadOnlyList<string> arguments);
}
