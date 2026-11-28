namespace VocabDrill;

internal interface ITerminal
{
    ConsoleKeyInfo ReadKey();

    void Write(string text);
}
