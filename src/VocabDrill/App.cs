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

    internal void RunMenu()
    {
        var rows = ShowMenu();
        while (true)
        {
            _terminal.Write(Messages.MenuPrompt + " ");
            if (InputReader.ReadLine(_terminal, pagesEnabled: true, play: null) is not InputLine.Entered entered)
            {
                return;
            }

            SelectFile(rows, entered.Text);
        }
    }

    internal void Interrupt() => throw new NotImplementedException();

    private IReadOnlyList<MenuRow> ShowMenu()
    {
        var statistics = StatisticsModule.Load(_appFolder, _timeProvider);
        var files = MenuBuilder.Scan(_appFolder);
        var rows = MenuBuilder.BuildRows(files, statistics, () => FileIdentity.NewId(_random));
        var lines = MenuLayout.Render(
            rows,
            0,
            Config.FileCompletionsForSuccess,
            StatisticsModule.TotalPracticeSeconds(statistics),
            MenuMessages());
        foreach (var line in lines)
        {
            WriteMenuLine(line);
        }

        return rows;
    }

    private List<string> MenuMessages()
    {
        var messages = new List<string>();
        if (Theme.CustomInvalid)
        {
            messages.Add(Messages.ThemeInvalid(Config.Theme));
        }

        if (_terminal.Width < MinimumWidth)
        {
            messages.Add(Messages.NarrowWindow);
        }

        if (Voice is VoiceResolution.Unavailable unavailable)
        {
            messages.Add(Messages.VoiceUnavailable(unavailable.Requested));
        }

        return messages;
    }

    private void WriteMenuLine(MenuLine line)
    {
        var text = line.Success
            ? Foreground(Theme.Theme.Success) + line.Text + Foreground(Theme.Theme.Text)
            : line.Text;
        _terminal.Write(text + "\n");
    }

    private string Foreground(string color) => ThemeModule.Foreground(color, ThemeModule.IsTrueColor(_colorTerm));

    private void SelectFile(IReadOnlyList<MenuRow> rows, string input)
    {
        switch (MenuBuilder.Resolve(rows, input))
        {
            case MenuSelection.Selected selected:
                OpenFile(selected.Row);
                break;
            case MenuSelection.SeveralNamed several:
                WriteLine(Messages.DuplicateNames(several.Name, several.Numbers));
                break;
            default:
                WriteLine(Messages.FileNotFound);
                break;
        }
    }

    private void OpenFile(MenuRow row)
    {
        var result = FileReader.Read(row.File.Path);
        if (result is not ReadResult.Exercises exercises)
        {
            WriteLine(ReadingMessage(result));
            return;
        }

        var repetitions = AskRepetitions();
        if (repetitions is null)
        {
            _terminal.Write("\n");
            return;
        }

        Practice(row, exercises.Items, repetitions.Value);
    }

    private static string ReadingMessage(ReadResult result) => result switch
    {
        ReadResult.Empty => Messages.FileEmpty,
        ReadResult.InvalidStructure invalid => Messages.FileInvalidStructure(invalid.Line),
        ReadResult.InvalidEncoding => Messages.FileInvalidEncoding,
        ReadResult.NotFound => Messages.FileNotFound,
        ReadResult.AccessDenied => Messages.FileAccessDenied,
        _ => Messages.FileReadFailed,
    };

    private int? AskRepetitions()
    {
        while (true)
        {
            _terminal.Write(Messages.RepetitionsPrompt(Config.WordRepetitionsAmount) + " ");
            if (InputReader.ReadLine(_terminal, pagesEnabled: false, play: null) is not InputLine.Entered entered)
            {
                return null;
            }

            var repetitions = MenuBuilder.ParseRepetitions(entered.Text, Config.WordRepetitionsAmount);
            if (repetitions is not null)
            {
                return repetitions;
            }

            WriteLine(Messages.InvalidRepetitions);
        }
    }

    private static void Practice(MenuRow row, IReadOnlyList<Exercise> exercises, int repetitions) =>
        throw new NotImplementedException();

    private void WriteLine(string text) => _terminal.Write(text + "\n");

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
