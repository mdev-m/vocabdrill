namespace VocabDrill;

internal sealed class PracticeModule
{
    private const string TipIndent = "  ";

    private readonly TimedTerminal _terminal;
    private readonly PracticeSession _session;
    private readonly Random _random;
    private readonly PracticeTimer _timer;
    private readonly PracticeColors _colors;
    private readonly Func<Exercise, Action?> _sound;
    private readonly string? _vocabulary;
    private readonly PracticeOptions _options;
    private readonly Action<long, bool> _record;
    private readonly Action<Exercise, bool>? _answered;
    private readonly Func<Action?>? _ending;
    private readonly string _notes;
    private readonly Lock _gate = new();
    private long? _stoppedSeconds;
    private bool _recorded;
    private bool _tipOnScreen;

    public PracticeModule(
        ITerminal terminal,
        IReadOnlyList<Exercise> exercises,
        string notes,
        int repetitions,
        Random random,
        TimeProvider timeProvider,
        PracticeColors colors,
        Func<Exercise, Action?> sound,
        PracticeOptions options,
        PracticeCallbacks callbacks)
    {
        _notes = notes;
        _timer = new PracticeTimer(timeProvider);
        _terminal = new TimedTerminal(terminal, this);
        _session = new PracticeSession(exercises, repetitions, options.Shuffle);
        _random = random;
        _colors = colors;
        _sound = sound;
        _vocabulary = options.DisplayVocabularyOnStart ? VocabularyTable.Text(exercises) : null;
        _options = options;
        _record = callbacks.Saved;
        _answered = callbacks.Answered;
        _ending = callbacks.Ending;
    }

    public void Run()
    {
        _terminal.Write(ThemeModule.ClearScreen);
        if (_notes.Length > 0)
        {
            _terminal.Write($"{NotesBlock(_notes)}\n");
        }

        if (_vocabulary is not null)
        {
            _terminal.Write(_vocabulary);
        }

        _timer.Start();
        _session.Next(_random);
        while (true)
        {
            switch (PracticeCurrent())
            {
                case StepResult.Ended:
                    StopEndAndRecord();
                    return;
                case StepResult.Answered when _session.IsFinished:
                    Finish();
                    return;
                case StepResult.Answered:
                    _session.Next(_random);
                    break;
            }
        }
    }

    public void Interrupt() => Record(StopTimer(), null);

    private StepResult PracticeCurrent() =>
        _session.Current.Type is ExerciseType.Pronunciation ? Listen() : Translate();

    private StepResult Translate()
    {
        var play = Play();
        _tipOnScreen = _options.AutoTips;
        _terminal.Write($"{_session.Current.Original}\n{(_options.AutoTips ? CurrentTip() : string.Empty)}{Prompt()}");
        if (PlaysAtStart)
        {
            play?.Invoke();
        }

        if (InputReader.ReadLine(_terminal, menuPrompt: false, play, TipOnRequest()) is not InputLine.Entered entered)
        {
            return EndOrRepeat();
        }

        RedrawHiddenTip(entered.Text);
        var result = _session.Answer(entered.Text);
        ShowResult(result);
        ReportAnswer(result);
        if (PlaysAfterAnswer)
        {
            play?.Invoke();
        }

        return _options.AutoPlay && result is not AnswerResult.Correct && !Continue()
            ? StepResult.Ended
            : StepResult.Answered;
    }

    private StepResult Listen()
    {
        var play = Play();
        _terminal.Write($"{_session.Current.Original}\n{CurrentTip()}{Muted(Messages.PronunciationPrompt)}");
        play?.Invoke();
        if (!InputReader.ReadContinue(_terminal, play))
        {
            return EndOrRepeat();
        }

        _terminal.Write("\n\n");
        ReportAnswer(_session.AnswerCorrectly());
        return StepResult.Answered;
    }

    private StepResult EndOrRepeat() => ConfirmExit("\n") ? StepResult.Ended : StepResult.Repeated;

    private bool PlaysAtStart => _options.AutoPlay && _options.PlayAtStart;

    private bool PlaysAfterAnswer => _options.AutoPlay && !_options.PlayAtStart;

    private bool Continue()
    {
        if (InputReader.WaitForContinue(_terminal))
        {
            return true;
        }

        return !ConfirmExit(string.Empty);
    }

    private bool ConfirmExit(string prefix)
    {
        _terminal.Write($"{prefix}{Messages.ExitSession} ");
        return InputReader.ReadYesNo(_terminal);
    }

    private string CurrentTip()
    {
        var tip = _session.Current.Tip;
        return tip.Length == 0 ? string.Empty : TipBlock(tip);
    }

    private Action? TipOnRequest()
    {
        var tip = _session.Current.Tip;
        return _options.AutoTips || tip.Length == 0 ? null : () =>
        {
            _tipOnScreen = true;
            _terminal.Write($"{ThemeModule.ClearLine}{TipAndPrompt(tip)}");
        };
    }

    private void RedrawHiddenTip(string input)
    {
        var tip = _session.Current.Tip;
        if (_tipOnScreen || tip.Length == 0)
        {
            return;
        }

        var rows = PromptLineRows(input);
        _terminal.Write($"{ThemeModule.CursorUp(rows)}\r{ThemeModule.ClearToEnd}{TipAndPrompt(tip)}{input}\n");
    }

    private string TipAndPrompt(string tip) => $"{TipBlock(tip)}{Prompt()}";

    private int PromptLineRows(string input)
    {
        var width = _terminal.Width;
        if (width <= 0)
        {
            return 1;
        }

        var length = TextLayout.Length($"{Messages.TranslationPrompt} {input}");
        return ((length - 1) / width) + 1;
    }

    private string Prompt() => $"{Muted(Messages.TranslationPrompt)} ";

    private string Muted(string text) => $"{_colors.Muted}{text}{_colors.Text}";

    private string NotesBlock(string notes) =>
        Block(_colors.Notes, WrappedLines(notes, TextLayout.Width), string.Empty);

    private string TipBlock(string tip) =>
        Block(
            $"{_colors.Muted}{ThemeModule.Italic}",
            WrappedLines(tip, TextLayout.Width - TipIndent.Length).Select(line => line.Length == 0 ? line : TipIndent + line),
            ThemeModule.ItalicOff);

    private string Block(string start, IEnumerable<string> lines, string end) =>
        $"{start}{string.Join('\n', lines)}{end}{_colors.Text}\n";

    private static IEnumerable<string> WrappedLines(string text, int width) =>
        text.Split('\n').SelectMany(line => TextLayout.Wrap(line, width));

    private Action? Play() => _sound(_session.Current);

    private void ShowResult(AnswerResult result)
    {
        var translation = _session.Current.Translation;
        var line = result switch
        {
            AnswerResult.Correct => $"{_colors.Success}{Messages.Correct}{_colors.Text}",
            AnswerResult.Wrong => $"{_colors.Error}{Messages.WrongStatus}{_colors.Text} {Messages.Skipped(translation)}",
            _ => Messages.Skipped(translation),
        };
        _terminal.Write($"{line}\n\n");
    }

    private void Finish()
    {
        var seconds = StopTimer();
        _terminal.Write($"{_colors.Success}{Messages.Congratulations}{_colors.Text}\n");
        _terminal.Write($"{Messages.PracticeTime(StatisticsModule.FormatPracticeTime(seconds))}\n");
        EndAndRecord(seconds);
        _terminal.Write($"{Messages.ReturnToMenu}\n");
        InputReader.WaitForAnyKey(_terminal);
    }

    private void ReportAnswer(AnswerResult result)
    {
        lock (_gate)
        {
            _answered?.Invoke(_session.Current, result is AnswerResult.Correct);
        }
    }

    private void StopEndAndRecord() => EndAndRecord(StopTimer());

    private void EndAndRecord(long seconds)
    {
        var write = IsRecorded() ? null : _ending?.Invoke();
        Record(seconds, write);
    }

    private bool IsRecorded()
    {
        lock (_gate)
        {
            return _recorded;
        }
    }

    private long StopTimer()
    {
        lock (_gate)
        {
            _stoppedSeconds ??= _timer.Stop();
            return _stoppedSeconds.Value;
        }
    }

    private void Record(long seconds, Action? write)
    {
        lock (_gate)
        {
            if (_recorded)
            {
                return;
            }

            write?.Invoke();
            _recorded = true;
            _record(seconds, _session.AllShown);
        }
    }

    private void KeyPressed()
    {
        lock (_gate)
        {
            _timer.KeyPressed();
        }
    }

    private enum StepResult
    {
        Repeated,
        Answered,
        Ended,
    }

    private sealed class TimedTerminal(ITerminal inner, PracticeModule module) : ITerminal
    {
        public int Width => inner.Width;

        public int Height => inner.Height;

        public ConsoleKeyInfo ReadKey()
        {
            var key = inner.ReadKey();
            module.KeyPressed();
            return key;
        }

        public void Write(string text) => inner.Write(text);
    }
}
