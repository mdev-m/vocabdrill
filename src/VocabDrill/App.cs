using System.Globalization;

namespace VocabDrill;

internal sealed class App(string appFolder, ITerminal terminal, IProcessRunner processes, TimeProvider timeProvider, Random random, string? colorTerm)
{
    private const int MinimumWidth = 80;

    private readonly string _appFolder = appFolder;
    private readonly ITerminal _terminal = terminal;
    private readonly IProcessRunner _processes = processes;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly Random _random = random;
    private readonly string? _colorTerm = colorTerm;
    private readonly List<string> _startupMessages = [];

    internal Config Config { get; private set; } = null!;

    internal ThemeLoad Theme { get; private set; } = null!;

    internal VoiceResolution Voice { get; private set; } = null!;

    internal IReadOnlyList<string> StartupMessages => _startupMessages;

    internal bool Start()
    {
        var config = LoadOrRestoreConfig();
        if (config is null)
        {
            return false;
        }

        Config = config;
        FillScreen();
        RequestMinimumWidth();
        ResolveVoice();
        return true;
    }

    internal void RunMenu() => throw new NotImplementedException();

    private Config? LoadOrRestoreConfig()
    {
        var config = ConfigurationModule.Load(_appFolder);
        if (config is not null)
        {
            return config;
        }

        _terminal.Write(Messages.ConfigInvalid + " ");
        if (InputReader.ReadYesNo(_terminal))
        {
            return ConfigurationModule.Restore(_appFolder);
        }

        _terminal.Write(Messages.ConfigExit);
        InputReader.WaitForEnter(_terminal);
        return null;
    }

    private void FillScreen()
    {
        Theme = ThemeModule.Load(_appFolder, Config.Theme);
        var trueColor = ThemeModule.IsTrueColor(_colorTerm);
        _terminal.Write(
            ThemeModule.Background(Theme.Theme.Background, trueColor)
            + ThemeModule.Foreground(Theme.Theme.Text, trueColor)
            + ThemeModule.ClearScreen);
        if (Theme.CustomInvalid)
        {
            _startupMessages.Add(Messages.ThemeInvalid(Config.Theme));
        }
    }

    private void RequestMinimumWidth()
    {
        if (_terminal.Width < MinimumWidth)
        {
            _terminal.Write(string.Create(CultureInfo.InvariantCulture, $"\u001b[8;{_terminal.Height};{MinimumWidth}t"));
        }
    }

    private void ResolveVoice()
    {
        Voice = VoiceModule.Resolve(_processes, Config.Voice, Config.TargetLanguage);
        if (Voice is VoiceResolution.Unavailable unavailable)
        {
            _startupMessages.Add(Messages.VoiceUnavailable(unavailable.Requested));
        }
    }
}
