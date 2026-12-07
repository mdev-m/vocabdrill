namespace VocabDrill.Tests.Support;

internal static class Keys
{
    public static readonly ConsoleKeyInfo Enter = Special('\r', ConsoleKey.Enter);
    public static readonly ConsoleKeyInfo Backspace = Special('\b', ConsoleKey.Backspace);
    public static readonly ConsoleKeyInfo Escape = Special('\u001b', ConsoleKey.Escape);
    public static readonly ConsoleKeyInfo LeftArrow = Special('\0', ConsoleKey.LeftArrow);
    public static readonly ConsoleKeyInfo RightArrow = Special('\0', ConsoleKey.RightArrow);
    public static readonly ConsoleKeyInfo F5 = Special('\0', ConsoleKey.F5);
    public static readonly ConsoleKeyInfo CtrlR = Special('\u0012', ConsoleKey.R, control: true);

    public static TheoryData<ConsoleKeyInfo> RefreshKeys() => new() { F5, CtrlR };

    public static ConsoleKeyInfo Special(char keyChar, ConsoleKey key, bool control = false)
    {
        return new ConsoleKeyInfo(keyChar, key, false, false, control);
    }

    public static ConsoleKeyInfo Char(char keyChar)
    {
        return new ConsoleKeyInfo(keyChar, KeyFor(keyChar), char.IsUpper(keyChar), false, false);
    }

    public static ConsoleKeyInfo[] Text(string text)
    {
        return [.. text.Select(Char)];
    }

    private static ConsoleKey KeyFor(char keyChar)
    {
        return keyChar switch
        {
            >= 'a' and <= 'z' => ConsoleKey.A + (keyChar - 'a'),
            >= 'A' and <= 'Z' => ConsoleKey.A + (keyChar - 'A'),
            >= '0' and <= '9' => ConsoleKey.D0 + (keyChar - '0'),
            ' ' => ConsoleKey.Spacebar,
            _ => default,
        };
    }
}
