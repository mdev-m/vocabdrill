using System.ComponentModel;

namespace VocabDrill;

internal static class ProcessLaunch
{
    public static void StartIgnoringFailure(this IProcessRunner runner, string fileName, IReadOnlyList<string> arguments)
    {
        try
        {
            runner.Start(fileName, arguments);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
        }
    }
}
