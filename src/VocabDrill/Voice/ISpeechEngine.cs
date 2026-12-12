namespace VocabDrill;

internal interface ISpeechEngine
{
    IReadOnlyList<SystemVoice> ListVoices();

    void Speak(string voice, string text);
}
