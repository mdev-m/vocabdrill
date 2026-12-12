namespace VocabDrill.Tests.Support;

internal sealed record SpeechCall(string Voice, string Text);

internal sealed class FakeSpeechEngine(params SystemVoice[] voices) : ISpeechEngine
{
    private readonly SystemVoice[] _voices = voices;

    public int ListCalls { get; private set; }

    public List<SpeechCall> SpeakCalls { get; } = [];

    public IReadOnlyList<SystemVoice> ListVoices()
    {
        ListCalls++;
        return _voices;
    }

    public void Speak(string voice, string text) => SpeakCalls.Add(new SpeechCall(voice, text));
}
