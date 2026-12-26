using System.ComponentModel;

namespace VocabDrill;

internal static class ProcessLaunch
{
    public static Action? StartIgnoringFailure(this IProcessRunner runner, string fileName, IReadOnlyList<string> arguments)
    {
        try
        {
            return runner.Start(fileName, arguments);
        }
        catch (Exception exception) when (IsFailure(exception))
        {
            return null;
        }
    }

    public static bool IsFailure(Exception exception) => exception is Win32Exception or InvalidOperationException;
}
