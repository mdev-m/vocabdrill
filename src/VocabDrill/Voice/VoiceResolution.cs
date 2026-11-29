namespace VocabDrill;

internal abstract record VoiceResolution
{
    private VoiceResolution()
    {
    }

    internal sealed record Available(string Voice) : VoiceResolution;

    internal sealed record Unavailable(string Requested) : VoiceResolution;
}
