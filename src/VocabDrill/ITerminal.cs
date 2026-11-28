namespace VocabDrill;

internal interface ITerminal
{
    int Width { get; }

    int Height { get; }

    ConsoleKeyInfo ReadKey();

    void Write(string text);
}
