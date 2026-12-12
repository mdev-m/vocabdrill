namespace VocabDrill;

internal sealed class SayEngine(IProcessRunner runner) : ISpeechEngine
{
    private readonly IProcessRunner _runner = runner;

    public IReadOnlyList<SystemVoice> ListVoices() => throw new NotImplementedException();

    public void Speak(string voice, string text) => throw new NotImplementedException();
}
