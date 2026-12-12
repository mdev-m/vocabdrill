using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace VocabDrill;

[SupportedOSPlatform("windows")]
internal sealed class WindowsConsoleTerminal : ITerminal
{
    private const int StdOutputHandle = -11;
    private const uint EnableVirtualTerminalProcessing = 0x0004;

    private readonly ITerminal _inner;

    public WindowsConsoleTerminal(ITerminal inner)
    {
        _inner = inner;
        EnableVirtualTerminal();
    }

    public int Width => _inner.Width;

    public int Height => _inner.Height;

    public ConsoleKeyInfo ReadKey() => _inner.ReadKey();

    public void Write(string text) => _inner.Write(text);

    private static void EnableVirtualTerminal()
    {
        var handle = NativeMethods.GetStdHandle(StdOutputHandle);
        if (NativeMethods.GetConsoleMode(handle, out var mode))
        {
            _ = NativeMethods.SetConsoleMode(handle, mode | EnableVirtualTerminalProcessing);
        }
    }

    private static class NativeMethods
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);
    }
}
