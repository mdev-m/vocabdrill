using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace VocabDrill;

internal sealed class ProcessRunner : IProcessRunner
{
    public bool TryRun(string fileName, IReadOnlyList<string> arguments, out string output)
    {
        var startInfo = CreateStartInfo(fileName, arguments);
        startInfo.RedirectStandardOutput = true;
        startInfo.StandardOutputEncoding = Encoding.UTF8;
        output = string.Empty;
        try
        {
            using var process = Process.Start(startInfo)!;
            output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    public void Start(string fileName, IReadOnlyList<string> arguments)
    {
        using var process = Process.Start(CreateStartInfo(fileName, arguments));
    }

    private static ProcessStartInfo CreateStartInfo(string fileName, IReadOnlyList<string> arguments)
    {
        var startInfo = new ProcessStartInfo(fileName) { UseShellExecute = false };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return startInfo;
    }
}
