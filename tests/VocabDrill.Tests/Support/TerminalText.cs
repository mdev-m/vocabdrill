namespace VocabDrill.Tests.Support;

internal static class TerminalText
{
    internal static string MoveUpAndClear(int rows) => $"\u001b[{rows}A\r\u001b[J";
}
