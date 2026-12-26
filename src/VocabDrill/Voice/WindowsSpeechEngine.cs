using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Speech.Synthesis;

namespace VocabDrill;

[SupportedOSPlatform("windows")]
internal sealed class WindowsSpeechEngine(CurrentSound sound) : ISpeechEngine
{
    private readonly CurrentSound _sound = sound;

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

    public void Speak(string voice, string text) => _sound.Replace(() =>
    {
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = Task.Run(() => SpeakUntilFinished(voice, text, finished));
        return () => finished.TrySetResult();
    });

    private static async Task SpeakUntilFinished(string voice, string text, TaskCompletionSource finished)
    {
        try
        {
            using var synthesizer = new SpeechSynthesizer();
            synthesizer.SetOutputToDefaultAudioDevice();
            synthesizer.SelectVoice(voice);
            synthesizer.SpeakCompleted += (_, _) => finished.TrySetResult();
            if (finished.Task.IsCompleted)
            {
                return;
            }

            synthesizer.SpeakAsync(text);
            await finished.Task;
            synthesizer.SpeakAsyncCancelAll();
        }
        catch (Exception e) when (IsSpeechFailure(e))
        {
        }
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
