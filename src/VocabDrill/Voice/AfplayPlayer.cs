namespace VocabDrill;

internal sealed class AfplayPlayer(IProcessRunner runner, CurrentSound sound) : IAudioPlayer
{
    private const string AfplayPath = "/usr/bin/afplay";

    private readonly IProcessRunner _runner = runner;

    private readonly CurrentSound _sound = sound;

    public void Play(string path) =>
        _sound.Replace(() => _runner.StartIgnoringFailure(AfplayPath, [path]));
}
