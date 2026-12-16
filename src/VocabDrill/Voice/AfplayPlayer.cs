namespace VocabDrill;

internal sealed class AfplayPlayer(IProcessRunner runner) : IAudioPlayer
{
    private const string AfplayPath = "/usr/bin/afplay";

    private readonly IProcessRunner _runner = runner;

    public void Play(string path) => _runner.StartIgnoringFailure(AfplayPath, [path]);
}
