using System.Globalization;
using System.Text;

namespace VocabDrill;

internal static class InputReader
{
    private const string Erase = "\b \b";
    private const char PlayKey = 'p';
    private const char TipKey = 't';

    internal static InputLine ReadLine(ITerminal terminal, bool menuPrompt, Action? play, Action? tip = null)
    {
        var text = new StringBuilder();
        KeyPair[] pairs = [new(PlayKey, play, once: false), new(TipKey, tip, once: true)];
        KeyPair? pending = null;
        while (true)
        {
            var key = terminal.ReadKey();
            var wasPending = pending;
            pending = null;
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
                case ConsoleKey.LeftArrow when menuPrompt && text.Length == 0:
                    return new InputLine.PreviousPage();
                case ConsoleKey.RightArrow when menuPrompt && text.Length == 0:
                    return new InputLine.NextPage();
                case ConsoleKey.F5 when menuPrompt:
                case ConsoleKey.R when menuPrompt && key.Modifiers.HasFlag(ConsoleModifiers.Control):
                    return new InputLine.Refresh();
                default:
                    if (IsPrintable(key.KeyChar))
                    {
                        pending = AppendOrRunPair(terminal, text, key.KeyChar, wasPending, pairs);
                    }

                    break;
            }
        }
    }

    internal static bool ReadYesNo(ITerminal terminal)
    {
        while (true)
        {
            if (EchoYesNo(terminal, terminal.ReadKey()) is { } answer)
            {
                return answer;
            }
        }
    }

    internal static bool? ReadYesNoDefaultYes(ITerminal terminal)
    {
        while (true)
        {
            var key = terminal.ReadKey();
            switch (key.Key)
            {
                case ConsoleKey.Escape:
                    return null;
                case ConsoleKey.Enter:
                    terminal.Write("\n");
                    return true;
            }

            if (EchoYesNo(terminal, key) is { } answer)
            {
                return answer;
            }
        }
    }

    internal static InputLine ReadPageKey(ITerminal terminal)
    {
        while (true)
        {
            switch (terminal.ReadKey().Key)
            {
                case ConsoleKey.Escape or ConsoleKey.Enter:
                    return new InputLine.Escaped();
                case ConsoleKey.LeftArrow:
                    return new InputLine.PreviousPage();
                case ConsoleKey.RightArrow:
                    return new InputLine.NextPage();
            }
        }
    }

    internal static void WaitForEnter(ITerminal terminal)
    {
        while (terminal.ReadKey().Key != ConsoleKey.Enter)
        {
        }
    }

    internal static bool WaitForContinue(ITerminal terminal) => ReadContinue(terminal, null);

    internal static bool ReadContinue(ITerminal terminal, Action? play)
    {
        var pending = false;
        while (true)
        {
            var key = terminal.ReadKey();
            switch (key.Key)
            {
                case ConsoleKey.Enter or ConsoleKey.Spacebar:
                    return true;
                case ConsoleKey.Escape:
                    return false;
            }

            var isPlayKey = key.KeyChar == PlayKey;
            if (pending && isPlayKey)
            {
                play?.Invoke();
            }

            pending = isPlayKey && !pending;
        }
    }

    internal static void WaitForAnyKey(ITerminal terminal)
    {
        terminal.ReadKey();
    }

    private static bool? EchoYesNo(ITerminal terminal, ConsoleKeyInfo key)
    {
        var lower = char.ToLowerInvariant(key.KeyChar);
        if (lower is not ('y' or 'n'))
        {
            return null;
        }

        terminal.Write($"{key.KeyChar}\n");
        return lower == 'y';
    }

    private static KeyPair? AppendOrRunPair(ITerminal terminal, StringBuilder text, char keyChar, KeyPair? pending, KeyPair[] pairs)
    {
        if (pending is not null && pending.Key == keyChar)
        {
            terminal.Write(Erase);
            text.Clear();
            pending.Run();
            return null;
        }

        var starting = text.Length == 0 ? Array.Find(pairs, pair => pair.CanStart(keyChar)) : null;
        text.Append(keyChar);
        terminal.Write(keyChar.ToString());
        return starting;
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

    private sealed class KeyPair(char key, Action? action, bool once)
    {
        private bool _used;

        public char Key => key;

        public bool CanStart(char keyChar) => action is not null && !_used && keyChar == key;

        public void Run()
        {
            _used = once;
            action?.Invoke();
        }
    }
}
