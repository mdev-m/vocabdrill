namespace VocabDrill.Tests.Support;

internal sealed class FakeAudioPlayer : IAudioPlayer
{
    public List<string> Played { get; } = [];

    public Action? OnPlay { get; set; }

    public void Play(string path)
    {
        Played.Add(path);
        OnPlay?.Invoke();
    }
}
