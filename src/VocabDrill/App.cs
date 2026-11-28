namespace VocabDrill;

internal sealed class App(string appFolder, ITerminal terminal, IProcessRunner processes, TimeProvider timeProvider, Random random, string? colorTerm)
{
    private readonly string _appFolder = appFolder;
    private readonly ITerminal _terminal = terminal;
    private readonly IProcessRunner _processes = processes;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly Random _random = random;
    private readonly string? _colorTerm = colorTerm;

    internal Config Config => throw new NotImplementedException();

    internal ThemeLoad Theme => throw new NotImplementedException();

    internal VoiceResolution Voice => throw new NotImplementedException();

    internal IReadOnlyList<string> StartupMessages => throw new NotImplementedException();

    internal bool Start() => throw new NotImplementedException();
}
