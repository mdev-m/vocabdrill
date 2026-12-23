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
    private readonly MenuServices _services = new(appFolder, terminal, timeProvider, random);
    private PracticeModule? _practice;
    private SmartDatabase? _database;

    internal Config Config { get; private set; } = null!;

    internal ThemeLoad Theme { get; private set; } = null!;

    internal VoiceResolution Voice { get; private set; } = null!;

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

    internal void RunMenu() => new FileMenuScreen(_services, Chrome, Config, Practice).Run();

    private MenuChrome Chrome => new(MenuMessages, WriteMenuLine, LeaveMenu);

    private bool LeaveMenu() => Config.Mode == AppMode.Both || ConfirmQuit();

    private bool ConfirmQuit()
    {
        _terminal.Write($"\n{Messages.QuitApp} ");
        return InputReader.ReadYesNo(_terminal);
    }

    internal void Run()
    {
        if (Start())
        {
            RunByMode();
        }

        _database?.Dispose();
        WriteExitSequence();
    }

    private void RunByMode()
    {
        switch (Config.Mode)
        {
            case AppMode.Simple:
                RunMenu();
                break;
            case AppMode.Smart:
                EnterSmartMode();
                break;
            default:
                RunModeScreen();
                break;
        }
    }

    private void RunModeScreen()
    {
        while (true)
        {
            DrawModeScreen();
            var mode = ReadMode();
            if (mode == AppMode.Simple)
            {
                RunMenu();
            }
            else if (mode == AppMode.Smart)
            {
                if (!EnterSmartMode())
                {
                    return;
                }
            }
            else if (ConfirmQuit())
            {
                return;
            }
        }
    }

    private void DrawModeScreen()
    {
        _terminal.Write(ThemeModule.ClearScreenAndScrollback);
        foreach (var line in ModeScreen.Render(StartupMessages()))
        {
            _terminal.WriteLine(line);
        }
    }

    private AppMode? ReadMode()
    {
        while (true)
        {
            _terminal.Write(Messages.ModePrompt + " ");
            if (InputReader.ReadLine(_terminal, menuPrompt: false, play: null) is not InputLine.Entered entered)
            {
                return null;
            }

            if (ModeScreen.Parse(entered.Text) is { } mode)
            {
                return mode;
            }

            _terminal.WriteLine(Messages.InvalidMode);
        }
    }

    private bool EnterSmartMode()
    {
        if (OpenDatabaseOnce() is not { } database)
        {
            return false;
        }

        new SmartMenuScreen(_services, Chrome, database, Config.SuccessRateForSuccess).Run();
        return true;
    }

    private SmartDatabase? OpenDatabaseOnce()
    {
        _database ??= OpenDatabase();
        if (_database is null)
        {
            _terminal.Write(Messages.DatabaseNewer);
            InputReader.WaitForEnter(_terminal);
        }

        return _database;
    }

    private SmartDatabase? OpenDatabase() =>
        SmartDatabase.Open(_appFolder, _timeProvider) is DatabaseOpen.Opened opened ? opened.Database : null;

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

    private List<string> MenuMessages() => Config.Mode == AppMode.Both ? [] : StartupMessages();

    private List<string> StartupMessages()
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
        _terminal.WriteLine(text);
    }

    private bool TrueColor { get; } = trueColor;

    private string Foreground(string color) => ThemeModule.Foreground(color, TrueColor);

    private void Practice(FilePractice request)
    {
        var content = request.Content;
        var id = FileIdentity.ReadId(request.Row.File.Path) is IdResult.Found found ? found.Id : null;
        RunPractice(new PracticeRequest(content.Items, content.Notes, request.Setup, _ => content.SpokenSide, new PracticeCallbacks(PracticeRecorder(id))));
    }

    private void RunPractice(PracticeRequest request)
    {
        var colors = new PracticeColors(
            Foreground(Theme.Theme.Text),
            Foreground(Theme.Theme.Success),
            Foreground(Theme.Theme.Error),
            Foreground(Theme.Theme.Notes),
            Foreground(ThemeModule.Muted(Theme.Theme)));
        Action<string>? speak = Voice is VoiceResolution.Available available
            ? text => VoiceModule.Speak(_speech, available.Voice, text)
            : null;
        Action? Sound(Exercise exercise) => new ExerciseSound(File.Exists, _audio, speak, request.SpokenSide(exercise)).For(exercise);
        var options = new PracticeOptions(Config.AutoPlay, Config.PlayAtStart, Config.DisplayVocabularyOnStart, Config.AutoTips, request.Setup.Shuffle);
        var practice = new PracticeModule(_terminal, request.Exercises, request.Notes, request.Setup.Repetitions, _random, _timeProvider, colors, Sound, options, request.Callbacks);
        Volatile.Write(ref _practice, practice);
        practice.Run();
        Volatile.Write(ref _practice, null);
    }

    private Action<long, bool> PracticeRecorder(string? id)
    {
        if (id is null)
        {
            return (_, _) => { };
        }

        return (seconds, completed) => StatisticsModule.RecordPractice(_appFolder, id, seconds, completed, _timeProvider.LocalToday());
    }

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
