using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class PronunciationPracticeTests
{
    private const string Clear = "\u001b[2J\u001b[H";

    private const string Prompt = "<M>Sounds good. Press Enter or Space for next word.<T>";

    private const string CatText = "un chat (a cat)";

    private const string DogText = "un chien (a dog)";

    private const string CatTipOnScreen = "<M>\u001b[3m  un = nasal, t = silent\u001b[23m<T>\n";

    private const string CatOnScreen = CatText + "\n" + CatTipOnScreen + Prompt;

    private const string DogOnScreen = DogText + "\n" + Prompt;

    private const string TranslationPrompt = "<M>Enter the translation:<T> ";

    private const string Finished =
        "<S>CONGRATULATIONS!!!<T>\nPractice time: 0 minutes, 0 seconds\nPress any key to return to the menu.\n";

    private static readonly PracticeColors Colors = new("<T>", "<S>", "<E>", "<N>", "<M>");

    private readonly ManualTimeProvider _clock = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly FakeAudioPlayer _player = new();
    private readonly List<(long Seconds, bool Completed)> _records = [];
    private readonly List<(Exercise Exercise, bool Correct)> _answers = [];
    private readonly List<string> _spoken = [];
    private readonly List<string> _outputsAtSpeak = [];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Run_ExerciseWithTip_PrintsTipThenPromptWhateverAutoTips(bool autoTips)
    {
        EndSession();

        Run([Cat()], autoTips: autoTips);

        Assert.Equal(Clear + CatOnScreen + "\nEnd this session? (y/n) y\n", _terminal.Output);
    }

    [Fact]
    public void Run_ExerciseWithoutTip_PrintsPromptRightAfterOriginal()
    {
        EndSession();

        Run([Dog()]);

        Assert.Equal(Clear + DogOnScreen + "\nEnd this session? (y/n) y\n", _terminal.Output);
    }

    [Theory]
    [InlineData('\r', ConsoleKey.Enter)]
    [InlineData(' ', ConsoleKey.Spacebar)]
    public void Run_EnterOrSpace_PrintsEmptyLineThenNextExerciseWithoutResult(char keyChar, ConsoleKey key)
    {
        _terminal.Press(Keys.Special(keyChar, key));
        EndSession();

        Run([Cat(), Dog()]);

        Assert.Equal(Clear + CatOnScreen + "\n\n" + DogOnScreen + "\nEnd this session? (y/n) y\n", _terminal.Output);
    }

    [Fact]
    public void Run_LastExerciseContinued_PrintsCongratulations()
    {
        _terminal.Press(Keys.Enter, Keys.Char('x'));

        Run([Cat()]);

        Assert.Equal(Clear + CatOnScreen + "\n\n" + Finished, _terminal.Output);
    }

    [Fact]
    public void Run_TwoRepetitions_ShowsEachExerciseTwiceInFileOrder()
    {
        _terminal.Press(Keys.Enter, Keys.Enter, Keys.Enter, Keys.Enter, Keys.Char('x'));

        Run([Cat(), Dog()], repetitions: 2);

        Assert.Equal(
            Clear
            + CatOnScreen + "\n\n" + DogOnScreen + "\n\n"
            + CatOnScreen + "\n\n" + DogOnScreen + "\n\n"
            + Finished,
            _terminal.Output);
    }

    [Fact]
    public void Run_OriginalAndTranslationDiffer_ReportsCorrectAnswer()
    {
        var cat = new Exercise("a cat", "un chat", type: ExerciseType.Pronunciation);
        _terminal.Press(Keys.Enter, Keys.Char('x'));

        Run([cat]);

        var (exercise, correct) = Assert.Single(_answers);
        Assert.Same(cat, exercise);
        Assert.True(correct);
    }

    [Fact]
    public void Run_EveryContinue_ReportsOneCorrectAnswer()
    {
        var cat = Cat();
        var dog = Dog();
        _terminal.Press(Keys.Enter, Keys.Char(' '), Keys.Char('x'));

        Run([cat, dog]);

        Assert.Equal(2, _answers.Count);
        Assert.Same(cat, _answers[0].Exercise);
        Assert.Same(dog, _answers[1].Exercise);
        Assert.All(_answers, answer => Assert.True(answer.Correct));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Run_AnyAutoPlaySettings_PlaysOnceRightAfterPromptAndNotAfterAnswer(bool autoPlay, bool playAtStart)
    {
        _terminal.Press(Keys.Enter, Keys.Char('x'));

        Run([Cat()], speak: Speak, autoPlay: autoPlay, playAtStart: playAtStart);

        Assert.Equal(CatText, Assert.Single(_spoken));
        Assert.Equal(Clear + CatOnScreen, Assert.Single(_outputsAtSpeak));
    }

    [Fact]
    public void Run_RecordingWithVoiceDisabled_PlaysRecordingOnce()
    {
        _terminal.Press(Keys.Enter, Keys.Char('x'));

        Run([new Exercise(CatText, CatText, recording: "cat.wav", type: ExerciseType.Pronunciation)], fileExists: true);

        Assert.Equal("cat.wav", Assert.Single(_player.Played));
    }

    [Fact]
    public void Run_NextExercise_PlaysItsOwnSound()
    {
        _terminal.Press(Keys.Enter, Keys.Enter, Keys.Char('x'));

        Run([Cat(), Dog()], speak: Speak);

        Assert.Equal([CatText, DogText], _spoken);
    }

    [Fact]
    public void Run_PlayKeys_PlayAgainWithoutPrinting()
    {
        _terminal.Type("pp").Press(Keys.Enter, Keys.Char('x'));

        Run([Cat()], speak: Speak);

        Assert.Equal([CatText, CatText], _spoken);
        Assert.Equal(Clear + CatOnScreen + "\n\n" + Finished, _terminal.Output);
    }

    [Theory]
    [InlineData("chat")]
    [InlineData("tt")]
    [InlineData("pp")]
    public void Run_TypedLettersWithoutSound_EchoNothing(string typed)
    {
        _terminal.Type(typed).Press(Keys.Enter, Keys.Char('x'));

        Run([Cat()]);

        Assert.Equal(Clear + CatOnScreen + "\n\n" + Finished, _terminal.Output);
    }

    [Fact]
    public void Run_EscThenNo_PrintsSameExerciseAgain()
    {
        _terminal.Press(Keys.Escape, Keys.Char('n'));
        EndSession();

        Run([Cat(), Dog()]);

        Assert.Equal(
            Clear + CatOnScreen + "\nEnd this session? (y/n) n\n" + CatOnScreen + "\nEnd this session? (y/n) y\n",
            _terminal.Output);
    }

    [Fact]
    public void Run_EscThenNo_PlaysSoundAgain()
    {
        _terminal.Press(Keys.Escape, Keys.Char('n'));
        EndSession();

        Run([Cat()], speak: Speak);

        Assert.Equal([CatText, CatText], _spoken);
    }

    [Fact]
    public void Run_EscThenNoThenContinue_ReportsOnlyOneAnswer()
    {
        _terminal.Press(Keys.Escape, Keys.Char('n'), Keys.Enter, Keys.Char('x'));

        Run([Cat()]);

        Assert.True(Assert.Single(_answers).Correct);
    }

    [Fact]
    public void Run_ContinueThenEscThenYes_RecordsTimeWithoutCompletion()
    {
        _terminal.Do(Advance(7)).Press(Keys.Enter);
        EndSession();

        Run([Cat(), Dog(), Cat()]);

        Assert.True(Assert.Single(_answers).Correct);
        Assert.Equal([(7L, false)], _records);
    }

    [Fact]
    public void Run_IgnoredKeyBetweenGapsShorterThanSixtySeconds_CountsWholeTimeAndCompletion()
    {
        _terminal.Do(Advance(30)).Type("c").Do(Advance(35)).Press(Keys.Enter, Keys.Char('x'));

        Run([Cat()]);

        Assert.Equal([(65L, true)], _records);
    }

    [Fact]
    public void Run_MixedWithTranslationExercise_PracticesEachByItsType()
    {
        _terminal.Press(Keys.Enter).Answer("un oiseau").Press(Keys.Char('x'));

        Run([Cat(), Bird()]);

        Assert.Equal(
            Clear
            + CatOnScreen + "\n\n"
            + "a bird\n" + TranslationPrompt + "un oiseau\n<S>Great!<T>\n\n"
            + Finished,
            _terminal.Output);
    }

    [Fact]
    public void Run_MixedWithAutoPlayAfterAnswer_PlaysPronunciationAtPromptAndTranslationAfterResult()
    {
        _terminal.Press(Keys.Enter).Answer("un oiseau").Press(Keys.Char('x'));

        Run([Cat(), Bird()], speak: Speak, autoPlay: true, playAtStart: false);

        Assert.Equal([CatText, "un oiseau"], _spoken);
        Assert.Equal(Clear + CatOnScreen, _outputsAtSpeak[0]);
        Assert.EndsWith("<S>Great!<T>\n\n", _outputsAtSpeak[1], StringComparison.Ordinal);
    }

    private static Exercise Cat() => new(CatText, CatText, "un = nasal, t = silent", type: ExerciseType.Pronunciation);

    private static Exercise Dog() => new(DogText, DogText, type: ExerciseType.Pronunciation);

    private static Exercise Bird() => new("a bird", "un oiseau");

    private void EndSession() => _terminal.Press(Keys.Escape, Keys.Char('y'));

    private Action Advance(int seconds) => () => _clock.Advance(TimeSpan.FromSeconds(seconds));

    private void Speak(string text)
    {
        _spoken.Add(text);
        _outputsAtSpeak.Add(_terminal.Output);
    }

    private void Run(
        IReadOnlyList<Exercise> exercises,
        int repetitions = 1,
        Action<string>? speak = null,
        bool autoPlay = false,
        bool playAtStart = true,
        bool autoTips = false,
        bool fileExists = false) =>
        new PracticeModule(
            _terminal,
            exercises,
            string.Empty,
            repetitions,
            new UnusedRandom(),
            _clock,
            Colors,
            new ExerciseSound(_ => fileExists, _player, speak, SpokenSide.Translation).For,
            new PracticeOptions(autoPlay, playAtStart, DisplayVocabularyOnStart: false, autoTips, Shuffle: false),
            new PracticeCallbacks(
                (seconds, completed) => _records.Add((seconds, completed)),
                (exercise, correct) => _answers.Add((exercise, correct))))
        .Run();
}
