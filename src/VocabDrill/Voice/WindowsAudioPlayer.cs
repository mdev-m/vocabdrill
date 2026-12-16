using System.Runtime.Versioning;

namespace VocabDrill;

[SupportedOSPlatform("windows")]
internal sealed class WindowsAudioPlayer : IAudioPlayer
{
    public void Play(string path) => throw new NotImplementedException();
}
