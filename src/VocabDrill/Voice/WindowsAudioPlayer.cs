using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace VocabDrill;

[SupportedOSPlatform("windows")]
internal sealed class WindowsAudioPlayer : IAudioPlayer
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndFilename = 0x00020000;

    public void Play(string path)
    {
        try
        {
            _ = NativeMethods.PlaySound(path, IntPtr.Zero, SndFilename | SndAsync | SndNoDefault);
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
        internal static extern bool PlaySound(string pszSound, IntPtr hmod, uint fdwSound);
    }
}
