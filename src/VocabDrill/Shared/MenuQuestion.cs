namespace VocabDrill;

internal static class MenuQuestion
{
    internal static T? Ask<T>(ITerminal terminal, string prompt, Func<string, T?> parse, string invalid)
    {
        while (true)
        {
            terminal.Write(prompt + " ");
            if (InputReader.ReadLine(terminal, menuPrompt: false, play: null) is not InputLine.Entered entered)
            {
                return default;
            }

            if (parse(entered.Text) is { } value)
            {
                return value;
            }

            terminal.WriteLine(invalid);
        }
    }
}
