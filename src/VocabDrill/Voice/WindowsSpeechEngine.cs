using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Speech.Synthesis;

namespace VocabDrill;

[SupportedOSPlatform("windows")]
internal sealed class WindowsSpeechEngine : ISpeechEngine
{
    [SuppressMessage("Globalization", "CA1304", Justification = "The culture overload filters voices to one culture; all installed voices are needed.")]
    public IReadOnlyList<SystemVoice> ListVoices()
    {
        try
        {
            using var synthesizer = new SpeechSynthesizer();
            return synthesizer.GetInstalledVoices()
                .Select(v => new SystemVoice(v.VoiceInfo.Name, WindowsVoices.LocaleOf(v.VoiceInfo.Culture.Name)))
                .ToList();
        }
        catch (Exception e) when (IsSpeechFailure(e))
        {
            return [];
        }
    }

    public void Speak(string voice, string text)
    {
        _ = Task.Run(() =>
        {
            try
            {
                using var synthesizer = new SpeechSynthesizer();
                synthesizer.SetOutputToDefaultAudioDevice();
                synthesizer.SelectVoice(voice);
                synthesizer.Speak(text);
            }
            catch (Exception e) when (IsSpeechFailure(e))
            {
            }
        });
    }

    private static bool IsSpeechFailure(Exception e) =>
        e is InvalidOperationException
            or PlatformNotSupportedException
            or COMException
            or UnauthorizedAccessException
            or ArgumentException
            or TypeInitializationException
            or FileNotFoundException
            or DllNotFoundException;
}
