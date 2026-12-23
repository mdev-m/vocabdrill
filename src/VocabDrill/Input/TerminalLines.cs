namespace VocabDrill;

internal static class TerminalLines
{
    internal static void WriteLine(this ITerminal terminal, string text) => terminal.Write(text + "\n");
}
