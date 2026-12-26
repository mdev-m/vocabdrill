using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace VocabDrill;

[SupportedOSPlatform("windows")]
internal sealed class WindowsAudioPlayer(CurrentSound sound) : IAudioPlayer
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndFilename = 0x00020000;

    private readonly CurrentSound _sound = sound;

    public void Play(string path) => _sound.Replace(() =>
    {
        PlayIgnoringFailure(path, SndFilename | SndAsync | SndNoDefault);
        return () => PlayIgnoringFailure(null, 0);
    });

    private static void PlayIgnoringFailure(string? path, uint flags)
    {
        try
        {
            _ = NativeMethods.PlaySound(path, IntPtr.Zero, flags);
        }
        catch (DllNotFoundException)
        {
        }
        catch (EntryPointNotFoundException)
        {
        }
    }

    private static class NativeMethods
    {
        [DllImport("winmm.dll", EntryPoint = "PlaySoundW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool PlaySound(string? pszSound, IntPtr hmod, uint fdwSound);
    }
}
