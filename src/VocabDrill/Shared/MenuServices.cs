namespace VocabDrill;

internal sealed record MenuServices(string AppFolder, ITerminal Terminal, TimeProvider TimeProvider, Random Random);
