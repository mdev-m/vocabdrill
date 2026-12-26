using System.Runtime.InteropServices;
using System.Text;

namespace VocabDrill;

internal static class Program
{
    private static int Main()
    {
        Console.InputEncoding = new UTF8Encoding(false);
        Console.OutputEncoding = new UTF8Encoding(false);

        ITerminal terminal;
        ISpeechEngine speech;
        IAudioPlayer audio;
        var sound = new CurrentSound();
        if (OperatingSystem.IsWindows())
        {
            terminal = new WindowsConsoleTerminal(new ConsoleTerminal());
            speech = new WindowsSpeechEngine(sound);
            audio = new WindowsAudioPlayer(sound);
        }
        else
        {
            terminal = new ConsoleTerminal();
            speech = new SayEngine(new ProcessRunner(), sound);
            audio = new AfplayPlayer(new ProcessRunner(), sound);
        }

        var app = new App(
            AppContext.BaseDirectory,
            terminal,
            speech,
            audio,
            TimeProvider.System,
            Random.Shared,
            ThemeModule.IsTrueColor(Environment.GetEnvironmentVariable("COLORTERM"), Environment.GetEnvironmentVariable("WT_SESSION")));

        void OnSignal(PosixSignalContext context)
        {
            app.HandleSignal();
            context.Cancel = false;
        }

        using var sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal);
        using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal);
        using var sighup = PosixSignalRegistration.Create(PosixSignal.SIGHUP, OnSignal);

        app.Run();
        return 0;
    }
}

internal sealed class ConsoleTerminal : ITerminal
{
    public int Width => Console.WindowWidth;

    public int Height => Console.WindowHeight;

    public ConsoleKeyInfo ReadKey() => Console.ReadKey(intercept: true);

    public void Write(string text)
    {
        Console.Out.Write(text);
        Console.Out.Flush();
    }
}
