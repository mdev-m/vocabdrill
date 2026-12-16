using System.Globalization;

namespace VocabDrill;

internal sealed class App(string appFolder, ITerminal terminal, ISpeechEngine speech, IAudioPlayer audio, TimeProvider timeProvider, Random random, bool trueColor)
{
    private const int MinimumWidth = 80;

    private readonly string _appFolder = appFolder;
    private readonly ITerminal _terminal = terminal;
    private readonly ISpeechEngine _speech = speech;
    private readonly IAudioPlayer _audio = audio;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly Random _random = random;
    private IReadOnlyList<MenuRow> _rows = [];
    private int _page;
    private PracticeModule? _practice;

    internal Config Config { get; private set; } = null!;

    internal ThemeLoad Theme { get; private set; } = null!;

    internal VoiceResolution Voice { get; private set; } = null!;

    private DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    internal bool Start()
    {
        var config = LoadOrRestoreConfig();
        if (config is null)
        {
            return false;
        }

        Config = config;
        ThemeModule.RestoreBuiltIns(_appFolder);
        FillScreen();
        RequestMinimumWidth();
        ResolveVoice();
        return true;
    }

    internal void RunMenu()
    {
        ShowMenu(0);
        var prompt = true;
        while (true)
        {
            if (prompt)
            {
                _terminal.Write(Messages.MenuPrompt + " ");
            }

            prompt = true;
            switch (InputReader.ReadLine(_terminal, menuPrompt: true, play: null))
            {
                case InputLine.Entered entered:
                    SelectFile(entered.Text);
                    break;
                case InputLine.PreviousPage:
                    prompt = SwitchPage(_page - 1);
                    break;
                case InputLine.NextPage:
                    prompt = SwitchPage(_page + 1);
                    break;
                case InputLine.Refresh:
                    RedrawMenu(0);
                    break;
                default:
                    if (ConfirmQuit())
                    {
                        return;
                    }

                    RedrawMenu(0);
                    break;
            }
        }
    }

    private bool ConfirmQuit()
    {
        _terminal.Write($"\n{Messages.QuitApp} ");
        return InputReader.ReadYesNo(_terminal);
    }

    internal void Run()
    {
        if (Start())
        {
            RunMenu();
        }

        WriteExitSequence();
    }

    internal void HandleSignal()
    {
        Interrupt();
        try
        {
            WriteExitSequence();
        }
        catch (IOException)
        {
        }
    }

    internal void Interrupt() => Volatile.Read(ref _practice)?.Interrupt();

    private void WriteExitSequence() => _terminal.Write(ThemeModule.Reset + ThemeModule.ClearScreen);

    private bool SwitchPage(int page)
    {
        if (!IsPage(page, MenuLayout.PageCount(_rows.Count)))
        {
            return false;
        }

        RedrawMenu(page);
        return true;
    }

    private static bool IsPage(int page, int pageCount) => page >= 0 && page < pageCount;

    private void ShowStatistics()
    {
        var records = StatisticsModule.Load(_appFolder, _timeProvider);
        var days = StatisticsModule.PracticeDays(records);
        var totalSeconds = StatisticsModule.Totals(records, Today).TotalSeconds;
        var pageCount = StatisticsScreen.PageCount(days, totalSeconds);
        var page = 0;
        DrawStatistics(days, totalSeconds, page);
        while (InputReader.ReadPageKey(_terminal) is not InputLine.Escaped and var key)
        {
            var target = key is InputLine.NextPage ? page + 1 : page - 1;
            if (IsPage(target, pageCount))
            {
                page = target;
                DrawStatistics(days, totalSeconds, page);
            }
        }

        RedrawMenu(0);
    }

    private void DrawStatistics(IReadOnlyList<DayPractice> days, long totalSeconds, int page)
    {
        _terminal.Write(ThemeModule.ClearScreen);
        foreach (var line in StatisticsScreen.Render(days, totalSeconds, page))
        {
            WriteLine(line);
        }
    }

    private void RedrawMenu(int page)
    {
        _terminal.Write(ThemeModule.ClearScreen);
        ShowMenu(page);
    }

    private void ShowMenu(int page)
    {
        _page = page;
        var statistics = StatisticsModule.Load(_appFolder, _timeProvider);
        var files = MenuBuilder.Scan(_appFolder);
        var rows = MenuBuilder.BuildRows(files, statistics, () => FileIdentity.NewId(_random));
        _rows = rows;
        var lines = MenuLayout.Render(
            rows,
            page,
            Config.FileCompletionsForSuccess,
            StatisticsModule.Totals(statistics, Today),
            MenuMessages());
        foreach (var line in lines)
        {
            WriteMenuLine(line);
        }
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

    private bool TrueColor { get; } = trueColor;

    private string Foreground(string color) => ThemeModule.Foreground(color, TrueColor);

    private void SelectFile(string input)
    {
        switch (MenuBuilder.Resolve(_rows, input))
        {
            case MenuSelection.Selected selected:
                OpenFile(selected.Row);
                break;
            case MenuSelection.Statistics:
                ShowStatistics();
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

        if (AskRepetitions() is not { } repetitions || AskShuffle() is not { } shuffle)
        {
            _terminal.Write("\n");
            return;
        }

        Practice(row, exercises, repetitions, shuffle);
    }

    private static string ReadingMessage(ReadResult result) => result switch
    {
        ReadResult.Empty => Messages.FileEmpty,
        ReadResult.InvalidStructure invalid => Messages.FileInvalidStructure(invalid.Line),
        ReadResult.NotesNotClosed notClosed => Messages.NotesNotClosed(notClosed.Line),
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
            if (InputReader.ReadLine(_terminal, menuPrompt: false, play: null) is not InputLine.Entered entered)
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

    private bool? AskShuffle()
    {
        _terminal.Write(Messages.ShufflePrompt + " ");
        return InputReader.ReadYesNoDefaultYes(_terminal);
    }

    private void Practice(MenuRow row, ReadResult.Exercises content, int repetitions, bool shuffle)
    {
        var id = FileIdentity.ReadId(row.File.Path) is IdResult.Found found ? found.Id : null;
        var colors = new PracticeColors(
            Foreground(Theme.Theme.Text),
            Foreground(Theme.Theme.Success),
            Foreground(Theme.Theme.Error),
            Foreground(Theme.Theme.Notes),
            Foreground(ThemeModule.Muted(Theme.Theme)));
        Action<string>? speak = Voice is VoiceResolution.Available available
            ? text => VoiceModule.Speak(_speech, available.Voice, text)
            : null;
        Action<long, bool> record = id is null
            ? (_, _) => { }
            : (seconds, completed) => StatisticsModule.RecordPractice(_appFolder, id, seconds, completed, Today);
        Func<Exercise, Action?> sound = exercise => speak is null
            ? null
            : () => speak(content.SpokenSide == SpokenSide.Original ? exercise.Original : exercise.Translation);
        var practice = new PracticeModule(_terminal, content.Items, content.Notes, repetitions, _random, _timeProvider, colors, sound, new PracticeOptions(Config.AutoPlay, Config.PlayAtStart, Config.DisplayVocabularyOnStart, Config.AutoTips, shuffle), record);
        Volatile.Write(ref _practice, practice);
        practice.Run();
        Volatile.Write(ref _practice, null);
        RedrawMenu(0);
    }

    private void WriteLine(string text) => _terminal.Write(text + "\n");

    private Config? LoadOrRestoreConfig()
    {
        var config = ConfigurationModule.Load(_appFolder);
        if (config is not null)
        {
            ConfigurationModule.CompleteOptionalFields(_appFolder);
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
        _terminal.Write(
            ThemeModule.Background(Theme.Theme.Background, TrueColor)
            + Foreground(Theme.Theme.Text)
            + ThemeModule.ClearScreen);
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
        Voice = VoiceModule.Resolve(_speech, Config.Voice, Config.TargetLanguage);
    }
}
