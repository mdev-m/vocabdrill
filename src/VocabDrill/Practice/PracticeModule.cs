namespace VocabDrill;

internal sealed class PracticeModule
{
    private readonly TimedTerminal _terminal;
    private readonly PracticeSession _session;
    private readonly Random _random;
    private readonly PracticeTimer _timer;
    private readonly PracticeColors _colors;
    private readonly Action<string>? _speak;
    private readonly string? _vocabulary;
    private readonly PracticeOptions _options;
    private readonly Action<long, bool> _record;
    private readonly string _notes;
    private readonly Lock _gate = new();
    private long? _stoppedSeconds;
    private bool _recorded;

    public PracticeModule(
        ITerminal terminal,
        IReadOnlyList<Exercise> exercises,
        string notes,
        int repetitions,
        Random random,
        TimeProvider timeProvider,
        PracticeColors colors,
        Action<string>? speak,
        PracticeOptions options,
        Action<long, bool> record)
    {
        _notes = notes;
        _timer = new PracticeTimer(timeProvider);
        _terminal = new TimedTerminal(terminal, this);
        _session = new PracticeSession(exercises, repetitions);
        _random = random;
        _colors = colors;
        _speak = speak;
        _vocabulary = options.DisplayVocabularyOnStart ? VocabularyTable.Text(exercises) : null;
        _options = options;
        _record = record;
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
            var play = Play();
            _terminal.Write($"{_session.Current.Original}\n{ExerciseNote()}{Messages.TranslationPrompt} ");
            if (_options.AutoPlay)
            {
                play?.Invoke();
            }

            var input = InputReader.ReadLine(_terminal, false, play);
            if (input is InputLine.Entered entered)
            {
                var result = _session.Answer(entered.Text);
                ShowResult(result);
                if (_options.AutoPlay && result is not AnswerResult.Correct && !Continue())
                {
                    StopAndRecord();
                    return;
                }

                if (_session.IsFinished)
                {
                    Finish();
                    return;
                }

                _session.Next(_random);
            }
            else
            {
                if (ConfirmExit("\n"))
                {
                    StopAndRecord();
                    return;
                }
            }
        }
    }

    public void Interrupt() => StopAndRecord();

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

    private string ExerciseNote()
    {
        var note = _session.Current.Note;
        return note.Length == 0 ? string.Empty : NotesBlock(note);
    }

    private string NotesBlock(string notes)
    {
        var lines = notes.Split('\n').SelectMany(line => TextLayout.Wrap(line, TextLayout.Width));
        return $"{_colors.Notes}{string.Join('\n', lines)}{_colors.Text}\n";
    }

    private Action? Play()
    {
        var speak = _speak;
        return speak is null ? null : () => speak(_session.Current.Translation);
    }

    private void ShowResult(AnswerResult result)
    {
        var translation = _session.Current.Translation;
        var line = result switch
        {
            AnswerResult.Correct => $"{_colors.Success}{Messages.Correct}{_colors.Text}",
            AnswerResult.Wrong => $"{_colors.Error}{Messages.Wrong(translation)}{_colors.Text}",
            _ => Messages.Skipped(translation),
        };
        _terminal.Write($"{line}\n\n");
    }

    private void Finish()
    {
        var seconds = StopTimer();
        _terminal.Write($"{_colors.Success}{Messages.Congratulations}{_colors.Text}\n");
        _terminal.Write($"{Messages.PracticeTime(StatisticsModule.FormatPracticeTime(seconds))}\n");
        Record(seconds);
        _terminal.Write($"{Messages.ReturnToMenu}\n");
        InputReader.WaitForAnyKey(_terminal);
    }

    private void StopAndRecord() => Record(StopTimer());

    private long StopTimer()
    {
        lock (_gate)
        {
            _stoppedSeconds ??= _timer.Stop();
            return _stoppedSeconds.Value;
        }
    }

    private void Record(long seconds)
    {
        lock (_gate)
        {
            if (_recorded)
            {
                return;
            }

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
