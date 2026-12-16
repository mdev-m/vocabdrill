namespace VocabDrill;

internal sealed class AfplayPlayer(IProcessRunner runner) : IAudioPlayer
{
    private readonly IProcessRunner _runner = runner;

    public void Play(string path) => throw new NotImplementedException();
}
