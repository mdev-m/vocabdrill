using System.Globalization;
using System.Text;

namespace VocabDrill;

internal static class InputReader
{
    private const string Erase = "\b \b";
    private const char PlayKey = 'p';

    internal static InputLine ReadLine(ITerminal terminal, bool pagesEnabled, Action? play, Action? tip = null)
    {
        var text = new StringBuilder();
        var playPending = false;
        while (true)
        {
            var key = terminal.ReadKey();
            var wasPlayPending = playPending;
            playPending = false;
            switch (key.Key)
            {
                case ConsoleKey.Enter:
                    terminal.Write("\n");
                    return new InputLine.Entered(text.ToString());
                case ConsoleKey.Escape:
                    return new InputLine.Escaped();
                case ConsoleKey.Backspace:
                    RemoveLastTextElement(terminal, text);
                    break;
                case ConsoleKey.LeftArrow when pagesEnabled && text.Length == 0:
                    return new InputLine.PreviousPage();
                case ConsoleKey.RightArrow when pagesEnabled && text.Length == 0:
                    return new InputLine.NextPage();
                default:
                    if (IsPrintable(key.KeyChar))
                    {
                        playPending = AppendOrPlay(terminal, text, key.KeyChar, wasPlayPending, play);
                    }

                    break;
            }
        }
    }

    internal static bool ReadYesNo(ITerminal terminal)
    {
        while (true)
        {
            var answer = terminal.ReadKey().KeyChar;
            var lower = char.ToLowerInvariant(answer);
            if (lower is 'y' or 'n')
            {
                terminal.Write($"{answer}\n");
                return lower == 'y';
            }
        }
    }

    internal static void WaitForEnter(ITerminal terminal)
    {
        while (terminal.ReadKey().Key != ConsoleKey.Enter)
        {
        }
    }

    internal static bool WaitForContinue(ITerminal terminal)
    {
        while (true)
        {
            switch (terminal.ReadKey().Key)
            {
                case ConsoleKey.Enter or ConsoleKey.Spacebar:
                    return true;
                case ConsoleKey.Escape:
                    return false;
            }
        }
    }

    internal static void WaitForAnyKey(ITerminal terminal)
    {
        terminal.ReadKey();
    }

    private static bool AppendOrPlay(ITerminal terminal, StringBuilder text, char keyChar, bool playPending, Action? play)
    {
        if (playPending && keyChar == PlayKey && play is not null)
        {
            terminal.Write(Erase);
            text.Clear();
            play();
            return false;
        }

        var startsPlay = text.Length == 0 && keyChar == PlayKey && play is not null;
        text.Append(keyChar);
        terminal.Write(keyChar.ToString());
        return startsPlay;
    }

    private static void RemoveLastTextElement(ITerminal terminal, StringBuilder text)
    {
        if (text.Length == 0)
        {
            return;
        }

        var elements = StringInfo.ParseCombiningCharacters(text.ToString());
        text.Length = elements[^1];
        terminal.Write(Erase);
    }

    private static bool IsPrintable(char keyChar)
    {
        return !char.IsControl(keyChar);
    }
}
