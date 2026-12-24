using System.Collections.Concurrent;
using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class PracticeModuleTests
{
    private const string Clear = "\u001b[2J\u001b[H";

    private const string Vocabulary =
        "================================== VOCABULARY ==================================\n"
        + "a sofa   un canapé\n"
        + "a chair  une chaise\n"
        + "\n";

    private const string FileNotes = "Some theory about the practice";

    private const string WindowTip = "Window in a house";

    private const string WindowTipOnScreen = "<M>\u001b[3m  Window in a house\u001b[23m<T>\n";

    private const string TranslationPrompt = "<M>Enter the translation:<T> ";

    private const string ClearLine = "\r\u001b[2K";

    private const string TipOnTt = "t\b \b" + ClearLine + WindowTipOnScreen + TranslationPrompt;

    private const string DogWrongAnswer = "Dog\n<M>Enter the translation:<T> shien\n<E>Wrong.<T> The correct answer is: chien\n\n";

    private static readonly PracticeColors Colors = new("<T>", "<S>", "<E>", "<N>", "<M>");

    private static readonly TimeSpan CallbackTimeout = TimeSpan.FromSeconds(10);

    private readonly ManualTimeProvider _clock = new();
    private readonly List<(long Seconds, bool Completed)> _records = [];
    private readonly List<string> _outputsAtRecord = [];
    private readonly List<string> _spoken = [];
    private readonly List<string> _outputsAtSpeak = [];
    private readonly FakeAudioPlayer _player = new();
    private readonly List<(Exercise Exercise, bool Correct)> _answers = [];
    private readonly List<string> _outputsAtAnswer = [];
    private readonly List<string> _outputsAtEnding = [];

    [Fact]
    public void Run_ExampleTranscript_WritesPromptsInputsAndResults()
    {
        var terminal = new ScriptedTerminal()
            .Type("bonjour").Press(Keys.Enter)
            .Type("shien").Press(Keys.Enter)
            .Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog(), Cat()], 2, new ScriptedRandom(3, 0, 1, 2, 0));

        module.Run();

        Assert.Equal(
            Clear
            + "Hello\n<M>Enter the translation:<T> bonjour\n<S>Great!<T>\n\n"
            + "Dog\n<M>Enter the translation:<T> shien\n<E>Wrong.<T> The correct answer is: chien\n\n"
            + "Cat\n<M>Enter the translation:<T> \nThe correct answer is: chat\n\n"
            + "Hello\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_ShuffleOff_FollowsFileOrder()
    {
        var terminal = new ScriptedTerminal()
            .Type("chien").Press(Keys.Enter)
            .Type("chat").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 1, new UnusedRandom(), shuffle: false);

        module.Run();

        Assert.Equal(
            Clear
            + "Cat\n<M>Enter the translation:<T> chien\n<E>Wrong.<T> The correct answer is: chat\n\n"
            + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n"
            + "Dog\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_ShuffleOffEscThenNo_PrintsSameExerciseAgain()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 1, new UnusedRandom(), shuffle: false);

        module.Run();

        Assert.Equal(
            Clear + "Cat\n<M>Enter the translation:<T> \nEnd this session? (y/n) n\nCat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_ShuffleOffEscThenNoOnRepeatedExercise_FollowsFileOrderAfterCorrectAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("chien").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('n'))
            .Type("chat").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 1, new UnusedRandom(), shuffle: false);

        module.Run();

        Assert.Equal(
            Clear
            + "Cat\n<M>Enter the translation:<T> chien\n<E>Wrong.<T> The correct answer is: chat\n\n"
            + "Cat\n<M>Enter the translation:<T> \nEnd this session? (y/n) n\n"
            + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n"
            + "Dog\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_WhitespaceOnlyAnswer_ShowsCorrectAnswerWithoutWrong()
    {
        var terminal = new ScriptedTerminal().Type("  ").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0, 0));

        module.Run();

        Assert.Equal(Clear + "Cat\n<M>Enter the translation:<T>   \nThe correct answer is: chat\n\nCat\n<M>Enter the translation:<T> ", screen());
    }

    [Fact]
    public void Run_ArrowKeysOnEmptyInput_AreIgnored()
    {
        var terminal = new ScriptedTerminal()
            .Press(Keys.LeftArrow, Keys.RightArrow)
            .Type("chat").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(
            Clear + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\nDog\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_SingleExerciseTwoRepetitions_ShowsSameExerciseUntilRemoved()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Type("chat").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 2, new ScriptedRandom(1, 0, 0));

        module.Run();

        Assert.StartsWith(
            Clear
            + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n"
            + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n"
            + "<S>CONGRATULATIONS!!!<T>\n",
            screen(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_LastExerciseRemoved_PrintsCongratulationsPracticeTimeAndReturnPrompt()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(30)).Type("chat")
            .Do(Advance(35)).Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal(
            Clear
            + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n"
            + "<S>CONGRATULATIONS!!!<T>\n"
            + "Practice time: 1 minute, 5 seconds\n"
            + "Press any key to return to the menu.\n",
            screen());
    }

    [Theory]
    [InlineData("chat", "<S>Great!<T>")]
    [InlineData("shat", "<E>Wrong.<T> The correct answer is: chat")]
    [InlineData("", "The correct answer is: chat")]
    public void Run_ResultLine_IsFollowedByEmptyLineBeforeNextOriginal(string answer, string resultLine)
    {
        var terminal = new ScriptedTerminal().Type(answer).Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat()], 2, new ScriptedRandom(1, 0, 0));

        module.Run();

        Assert.EndsWith(resultLine + "\n\nCat\n<M>Enter the translation:<T> ", screen(), StringComparison.Ordinal);
    }

    [Fact]
    public void Run_LastExerciseRemoved_RecordsTimeAndCompletionOnce()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(30)).Type("chat")
            .Do(Advance(35)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal([(65L, true)], _records);
    }

    [Fact]
    public void Run_LastExerciseRemoved_RecordsAfterPracticeTimeAndBeforeReturnPrompt()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(30)).Type("chat")
            .Do(Advance(35)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        var output = Assert.Single(_outputsAtRecord);
        Assert.EndsWith("<S>CONGRATULATIONS!!!<T>\nPractice time: 1 minute, 5 seconds\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ReturnPrompt_ReadsOneKeyAndReturns()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Char('q'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal(0, terminal.RemainingKeys);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(100)]
    [InlineData(200)]
    public void Run_IdleGapBetweenKeys_ExcludesGapFromRecordedTime(int idleSeconds)
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(5)).Type("ch")
            .Do(Advance(idleSeconds)).Type("at")
            .Do(Advance(3)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal([(8L, true)], _records);
    }

    [Fact]
    public void Run_KeyPressesEvery59Seconds_CountAllGaps()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(59)).Type("c")
            .Do(Advance(59)).Type("h")
            .Do(Advance(59)).Type("a")
            .Do(Advance(59)).Type("t")
            .Do(Advance(59)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal([(295L, true)], _records);
    }

    [Fact]
    public void Run_TimeBeforeRun_IsNotCounted()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(5)).Type("chat").Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));
        _clock.Advance(TimeSpan.FromSeconds(100));

        module.Run();

        Assert.Equal([(5L, true)], _records);
    }

    [Fact]
    public void Run_EscWhileTyping_AsksExitQuestionOnNewLine()
    {
        var terminal = new ScriptedTerminal().Type("bonj").Press(Keys.Escape);
        var screen = Capture(terminal);
        terminal.Press(Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(Clear + "Hello\n<M>Enter the translation:<T> bonj\nEnd this session? (y/n) ", screen());
    }

    [Fact]
    public void Run_EscThenNo_PrintsSameExerciseAgain()
    {
        var terminal = new ScriptedTerminal().Type("bonj").Press(Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(
            Clear + "Hello\n<M>Enter the translation:<T> bonj\nEnd this session? (y/n) n\nHello\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_EscThenNo_StartsWithEmptyInput()
    {
        var hello = Hello();
        var terminal = new ScriptedTerminal()
            .Type("bonj").Press(Keys.Escape, Keys.Char('n'))
            .Type("bonjour").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [hello, Dog()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(1, hello.SuccessAmount);
    }

    [Fact]
    public void Run_EscThenNo_KeepsSuccessAmount()
    {
        var hello = Hello();
        hello.SuccessAmount = 1;
        var terminal = new ScriptedTerminal()
            .Type("bonjour").Press(Keys.Escape, Keys.Char('n'))
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [hello, Dog()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(1, hello.SuccessAmount);
    }

    [Fact]
    public void Run_ExitQuestionOtherKeys_AreIgnored()
    {
        var terminal = new ScriptedTerminal()
            .Press(Keys.Escape, Keys.Char('x'), Keys.Escape, Keys.Enter, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(
            Clear + "Hello\n<M>Enter the translation:<T> \nEnd this session? (y/n) n\nHello\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_EscThenYesTwoOfThreeShown_RecordsTimeWithoutCompletion()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(4)).Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog(), Cat()], 2, new ScriptedRandom(3, 0, 1));

        module.Run();

        Assert.Equal([(4L, false)], _records);
    }

    [Fact]
    public void Run_EscThenYesAllThreeShown_RecordsTimeWithCompletion()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(4)).Type("bonjour").Press(Keys.Enter)
            .Type("chien").Press(Keys.Enter)
            .Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog(), Cat()], 2, new ScriptedRandom(3, 0, 1, 2, 0));

        module.Run();

        Assert.Equal([(4L, true)], _records);
    }

    [Fact]
    public void Run_EscThenYes_ReturnsWithoutCongratulations()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.DoesNotContain("CONGRATULATIONS!!!", terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_PlayKeysWithVoice_SpeaksCurrentTranslation()
    {
        var terminal = new ScriptedTerminal()
            .Type("pp")
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 1), _spoken.Add);

        module.Run();

        Assert.Equal(["chien"], _spoken);
    }

    [Fact]
    public void Run_PlayKeysWithSpokenSideOriginal_SpeaksCurrentOriginal()
    {
        var terminal = new ScriptedTerminal()
            .Type("pp")
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 1), _spoken.Add, spokenSide: SpokenSide.Original);

        module.Run();

        Assert.Equal(["Dog"], _spoken);
    }

    [Fact]
    public void Run_PlayKeysWithSpokenSideOriginalAndParentheses_PassesRawOriginal()
    {
        var terminal = new ScriptedTerminal()
            .Type("pp")
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [new Exercise("Vous avez (you have)", "z")], 2, new ScriptedRandom(1, 0), _spoken.Add, spokenSide: SpokenSide.Original);

        module.Run();

        Assert.Equal(["Vous avez (you have)"], _spoken);
    }

    [Fact]
    public void Run_PlayKeysWithSpokenSideTranslationAndParentheses_PassesRawTranslation()
    {
        var terminal = new ScriptedTerminal()
            .Type("pp")
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [new Exercise("the lead (metal)", "le plomb (Pb)")], 2, new ScriptedRandom(1, 0), _spoken.Add, spokenSide: SpokenSide.Translation);

        module.Run();

        Assert.Equal(["le plomb (Pb)"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayWithSpokenSideOriginal_SpeaksCurrentOriginalAtStart()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 1), _spoken.Add, autoPlay: true, spokenSide: SpokenSide.Original);

        module.Run();

        Assert.Equal(["Dog"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerWithSpokenSideOriginal_SpeaksOriginalAfterAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat()], 2, new ScriptedRandom(1, 0, 0), _spoken.Add, autoPlay: true, playAtStart: false, spokenSide: SpokenSide.Original);

        module.Run();

        Assert.Equal(["Cat"], _spoken);
    }

    [Fact]
    public void Run_PlayKeysWithExistingRecordingAndVoiceDisabled_PlaysRecording()
    {
        var terminal = new ScriptedTerminal()
            .Type("pp")
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [RecordedCat()], 2, new ScriptedRandom(1, 0), fileExists: path => path == "cat.wav");

        module.Run();

        Assert.Equal(["cat.wav"], _player.Played);
    }

    [Fact]
    public void Run_PlayKeysWithExistingRecordingAndVoiceDisabled_ErasesPlayKeys()
    {
        var terminal = new ScriptedTerminal().Type("pp").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [RecordedCat(), Dog()], 2, new ScriptedRandom(2, 0, 1), fileExists: path => path == "cat.wav");

        module.Run();

        Assert.Equal(
            Clear + "Cat\n<M>Enter the translation:<T> p\b \b\nThe correct answer is: chat\n\nDog\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoPlayWithExistingRecordingAndVoiceDisabled_PlaysRecordingAtStart()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [RecordedCat()], 2, new ScriptedRandom(1, 0), autoPlay: true, fileExists: path => path == "cat.wav");

        module.Run();

        Assert.Equal(["cat.wav"], _player.Played);
    }

    [Fact]
    public void Run_RecordingCreatedBeforeEscThenNo_PlaysRecordingOnPlayKeysAfterReprint()
    {
        var exists = false;
        var terminal = new ScriptedTerminal()
            .Do(() => exists = true)
            .Press(Keys.Escape, Keys.Char('n'))
            .Type("pp")
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [RecordedCat()], 2, new ScriptedRandom(1, 0), fileExists: path => exists && path == "cat.wav");

        module.Run();

        Assert.Equal(["cat.wav"], _player.Played);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerWithExistingRecording_PlaysRecordingOnceAfterResultLineAndEmptyLine()
    {
        List<string> outputsAtPlay = [];
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        _player.OnPlay = () => outputsAtPlay.Add(terminal.Output);
        var module = Create(terminal, [RecordedCat()], 2, new ScriptedRandom(1, 0, 0), autoPlay: true, playAtStart: false, fileExists: path => path == "cat.wav");

        module.Run();

        Assert.Equal([Clear + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n"], outputsAtPlay);
    }

    [Fact]
    public void Run_PlayKeysWithMissingRecordingAndVoiceDisabled_AnswersAsOrdinaryInput()
    {
        var terminal = new ScriptedTerminal().Type("pp").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [RecordedCat(), Dog()], 2, new ScriptedRandom(2, 0, 1), fileExists: _ => false);

        module.Run();

        Assert.Equal(
            Clear + "Cat\n<M>Enter the translation:<T> pp\n<E>Wrong.<T> The correct answer is: chat\n\nDog\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_PlayKeysWithoutVoice_AnswersAsOrdinaryInput()
    {
        var terminal = new ScriptedTerminal().Type("pp").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 1, 0));

        module.Run();

        Assert.Equal(
            Clear + "Dog\n<M>Enter the translation:<T> pp\n<E>Wrong.<T> The correct answer is: chien\n\nCat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Interrupt_DuringInput_RecordsTimeAndShownStateAtInterruptOnly()
    {
        PracticeModule? module = null;
        var terminal = new ScriptedTerminal()
            .Do(Advance(10)).Type("ch")
            .Do(Advance(7)).Do(() => module!.Interrupt())
            .Do(Advance(50)).Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal([(17L, false)], _records);
    }

    [Fact]
    public void Interrupt_Twice_RecordsOnce()
    {
        PracticeModule? module = null;
        var terminal = new ScriptedTerminal()
            .Do(Advance(10)).Type("ch")
            .Do(() => module!.Interrupt())
            .Do(() => module!.Interrupt())
            .Press(Keys.Escape, Keys.Char('y'));
        module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal([(10L, false)], _records);
    }

    [Fact]
    public void Interrupt_BeforeFinish_FinishDoesNotRecordAgain()
    {
        PracticeModule? module = null;
        var terminal = new ScriptedTerminal()
            .Do(Advance(10)).Type("chat")
            .Do(() => module!.Interrupt())
            .Do(Advance(20)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal([(10L, true)], _records);
    }

    [Fact]
    public void Interrupt_AfterRunFinished_DoesNotRecordAgain()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(9)).Type("chat").Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));
        module.Run();

        module.Interrupt();

        Assert.Equal([(9L, true)], _records);
    }

    [Fact]
    public async Task Interrupt_WhileAnsweredCallbackRuns_SavesOnlyAfterCallbackReturns()
    {
        using var answering = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var events = new ConcurrentQueue<string>();
        var terminal = new ScriptedTerminal().Type("chat").Press(Keys.Enter).Press(Keys.Escape, Keys.Char('y'));
        var module = Create(
            terminal,
            [Cat(), Dog()],
            1,
            new UnusedRandom(),
            shuffle: false,
            saved: (_, _) => events.Enqueue("saved"),
            answered: (_, _) =>
            {
                answering.Set();
                release.Wait(CallbackTimeout);
                events.Enqueue("answered");
            });
        var run = Task.Run(module.Run);
        Assert.True(answering.Wait(CallbackTimeout));

        var interrupt = Task.Run(module.Interrupt);
        var firstDone = await Task.WhenAny(interrupt, Task.Delay(TimeSpan.FromMilliseconds(500)));
        release.Set();
        await Task.WhenAll(run, interrupt).WaitAsync(CallbackTimeout);

        Assert.NotSame(interrupt, firstDone);
        Assert.Equal(["answered", "saved"], events);
    }

    [Fact]
    public void Run_LastExerciseRemovedWithEnding_RunsEndingBetweenPracticeTimeAndReturnPrompt()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(30)).Type("chat")
            .Do(Advance(35)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0), ending: WriteEnding(terminal));

        module.Run();

        Assert.Equal(
            Clear
            + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n"
            + "<S>CONGRATULATIONS!!!<T>\n"
            + "Practice time: 1 minute, 5 seconds\n"
            + "ENDING\n"
            + "Press any key to return to the menu.\n",
            terminal.Output);
    }

    [Fact]
    public void Run_LastExerciseRemovedWithEnding_RunsEndingOnce()
    {
        var terminal = new ScriptedTerminal().Type("chat").Press(Keys.Enter).Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0), ending: WriteEnding(terminal));

        module.Run();

        Assert.Single(_outputsAtEnding);
    }

    [Fact]
    public void Run_LastExerciseRemovedWithEnding_RecordsAfterEnding()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(30)).Type("chat")
            .Do(Advance(35)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0), ending: WriteEnding(terminal));

        module.Run();

        var output = Assert.Single(_outputsAtRecord);
        Assert.EndsWith("Practice time: 1 minute, 5 seconds\nENDING\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_LastExerciseRemovedWithSlowEnding_RecordsFinishTimeAfterEnding()
    {
        var events = new List<string>();
        var terminal = new ScriptedTerminal()
            .Do(Advance(30)).Type("chat")
            .Do(Advance(35)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0), saved: SaveEvent(events), ending: SlowEnding(events));

        module.Run();

        Assert.Equal(["ended", "saved 65 True"], events);
    }

    [Fact]
    public void Run_EscThenYesWithEnding_RunsEndingAfterExitAnswer()
    {
        var terminal = new ScriptedTerminal().Type("bonj").Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0), ending: WriteEnding(terminal));

        module.Run();

        Assert.Equal(Clear + "Hello\n<M>Enter the translation:<T> bonj\nEnd this session? (y/n) y\nENDING\n", terminal.Output);
    }

    [Fact]
    public void Run_EscThenYesWithEnding_RecordsAfterEnding()
    {
        var terminal = new ScriptedTerminal().Do(Advance(4)).Type("bonj").Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0), ending: WriteEnding(terminal));

        module.Run();

        var output = Assert.Single(_outputsAtRecord);
        Assert.EndsWith("End this session? (y/n) y\nENDING\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_EscThenYesWithSlowEnding_RecordsTimeAtExitAnswerAfterEnding()
    {
        var events = new List<string>();
        var terminal = new ScriptedTerminal().Do(Advance(4)).Type("bonj").Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0), saved: SaveEvent(events), ending: SlowEnding(events));

        module.Run();

        Assert.Equal(["ended", "saved 4 False"], events);
    }

    [Fact]
    public void Run_EscThenNoWithEnding_RunsEndingOnlyAtFinish()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(5)).Press(Keys.Escape, Keys.Char('n'))
            .Type("bonjour").Press(Keys.Enter)
            .Type("chien").Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Hello(), Dog()], 1, new UnusedRandom(), shuffle: false, ending: WriteEnding(terminal));

        module.Run();

        var output = Assert.Single(_outputsAtEnding);
        Assert.EndsWith("<S>CONGRATULATIONS!!!<T>\nPractice time: 0 minutes, 5 seconds\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_AutoPlayEscThenYesDuringPauseWithEnding_RunsEndingAfterExitAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("shien").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Dog(), Cat()], 2, new ScriptedRandom(2, 0, 1, 0), _spoken.Add, autoPlay: true, ending: WriteEnding(terminal));

        module.Run();

        var output = Assert.Single(_outputsAtEnding);
        Assert.EndsWith("End this session? (y/n) y\n", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Interrupt_DuringInputWithEnding_DoesNotRunEnding()
    {
        PracticeModule? module = null;
        var terminal = new ScriptedTerminal()
            .Do(Advance(10)).Type("ch")
            .Do(() => module!.Interrupt())
            .Press(Keys.Escape, Keys.Char('y'));
        module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0), ending: WriteEnding(terminal));

        module.Run();

        Assert.Empty(_outputsAtEnding);
    }

    [Fact]
    public void Interrupt_BeforeFinishWithEnding_DoesNotRunEnding()
    {
        PracticeModule? module = null;
        var terminal = new ScriptedTerminal()
            .Type("chat")
            .Do(() => module!.Interrupt())
            .Press(Keys.Enter)
            .Press(Keys.Char('x'));
        module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0), ending: WriteEnding(terminal));

        module.Run();

        Assert.Empty(_outputsAtEnding);
    }

    [Fact]
    public async Task Interrupt_WhileEndingRuns_RecordsWithoutWaitingForEnding()
    {
        using var ending = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var events = new ConcurrentQueue<string>();
        var terminal = new ScriptedTerminal().Do(Advance(9)).Type("chat").Press(Keys.Enter).Press(Keys.Char('x'));
        var module = Create(
            terminal,
            [Cat()],
            1,
            new UnusedRandom(),
            shuffle: false,
            saved: (seconds, completed) => events.Enqueue($"saved {seconds} {completed}"),
            ending: () =>
            {
                ending.Set();
                release.Wait(CallbackTimeout);
                events.Enqueue("ended");
                return null;
            });
        var run = Task.Run(module.Run);
        Assert.True(ending.Wait(CallbackTimeout));

        try
        {
            await Task.Run(module.Interrupt).WaitAsync(CallbackTimeout);
        }
        finally
        {
            release.Set();
        }

        await run.WaitAsync(CallbackTimeout);
        Assert.Equal(["saved 9 True", "ended"], events);
    }

    [Fact]
    public void Run_LastExerciseRemovedWithEndingWrite_RunsWriteAfterQuestionAndBeforeRecord()
    {
        var events = new List<string>();
        var terminal = new ScriptedTerminal().Type("chat").Press(Keys.Enter).Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0), saved: SaveEvent(events), ending: AskThenWrite(events));

        module.Run();

        Assert.Equal(["asked", "written", "saved 0 True"], events);
    }

    [Fact]
    public void Run_EscThenYesWithEndingWrite_RunsWriteAfterQuestionAndBeforeRecord()
    {
        var events = new List<string>();
        var terminal = new ScriptedTerminal().Do(Advance(4)).Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0), saved: SaveEvent(events), ending: AskThenWrite(events));

        module.Run();

        Assert.Equal(["asked", "written", "saved 4 False"], events);
    }

    [Fact]
    public void Interrupt_DuringEndingQuestion_SkipsEndingWrite()
    {
        PracticeModule? module = null;
        var events = new List<string>();
        var terminal = new ScriptedTerminal().Do(Advance(9)).Type("chat").Press(Keys.Enter).Press(Keys.Char('x'));
        module = Create(
            terminal,
            [Cat()],
            1,
            new UnusedRandom(),
            shuffle: false,
            saved: SaveEvent(events),
            ending: () =>
            {
                module!.Interrupt();
                return () => events.Add("written");
            });

        module.Run();

        Assert.Equal(["saved 9 True"], events);
    }

    [Fact]
    public async Task Interrupt_WhileEndingWriteRuns_RecordsAfterWrite()
    {
        using var writing = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var events = new ConcurrentQueue<string>();
        var terminal = new ScriptedTerminal().Type("chat").Press(Keys.Enter).Press(Keys.Char('x'));
        var module = Create(
            terminal,
            [Cat()],
            1,
            new UnusedRandom(),
            shuffle: false,
            saved: (_, _) => events.Enqueue("saved"),
            ending: () => () =>
            {
                writing.Set();
                release.Wait(CallbackTimeout);
                events.Enqueue("written");
            });
        var run = Task.Run(module.Run);
        Assert.True(writing.Wait(CallbackTimeout));

        var interrupt = Task.Run(module.Interrupt);
        var firstDone = await Task.WhenAny(interrupt, Task.Delay(TimeSpan.FromMilliseconds(200)));
        release.Set();
        await Task.WhenAll(run, interrupt).WaitAsync(CallbackTimeout);

        Assert.NotSame(interrupt, firstDone);
        Assert.Equal(["written", "saved"], events);
    }

    [Fact]
    public void Run_EscThenYes_WritesExactOutputAndNothingAfterAnswer()
    {
        var terminal = new ScriptedTerminal().Type("bonj").Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(Clear + "Hello\n<M>Enter the translation:<T> bonj\nEnd this session? (y/n) y\n", terminal.Output);
    }

    [Fact]
    public void Run_PlayKeysOnSecondExercise_SpeaksSecondTranslation()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Type("pp")
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0, 1), _spoken.Add);

        module.Run();

        Assert.Equal(["chien"], _spoken);
    }

    [Fact]
    public void Interrupt_DuringFinishScreen_RecordsFinishValuesOnce()
    {
        PracticeModule? module = null;
        var terminal = new ScriptedTerminal()
            .Do(Advance(9)).Type("chat").Press(Keys.Enter)
            .Do(Advance(40)).Do(() => module!.Interrupt())
            .Press(Keys.Char('x'));
        module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal([(9L, true)], _records);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(100)]
    public void Interrupt_AfterFinishStopsTimer_RecordsShownPracticeTime(int secondsBeforeInterrupt)
    {
        PracticeModule? module = null;
        var terminal = new ScriptedTerminal()
            .Do(Advance(30)).Type("chat")
            .Do(Advance(35)).Press(Keys.Enter)
            .Press(Keys.Char('x'))
            .AfterWriting("Practice time: 1 minute, 5 seconds", () =>
            {
                _clock.Advance(TimeSpan.FromSeconds(secondsBeforeInterrupt));
                module!.Interrupt();
            });
        module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal([(65L, true)], _records);
    }

    [Fact]
    public void Run_AutoPlayWithVoice_SpeaksCurrentTranslationWithoutPlayKeys()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 1), _spoken.Add, autoPlay: true);

        module.Run();

        Assert.Equal(["chien"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayWithVoice_SpeaksAfterPromptAndBeforeReadingInput()
    {
        var terminal = new ScriptedTerminal().Type("ch").Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 1), SpeakAndCapture(terminal), autoPlay: true);

        module.Run();

        var output = Assert.Single(_outputsAtSpeak);
        Assert.Equal(Clear + "Dog\n<M>Enter the translation:<T> ", output);
    }

    [Fact]
    public void Run_AutoPlayWithVoice_SpeaksEachPrintedExercise()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0, 1), _spoken.Add, autoPlay: true);

        module.Run();

        Assert.Equal(["chat", "chien"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayWithVoice_SpeaksNextExerciseAfterItsPrompt()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0, 1), SpeakAndCapture(terminal), autoPlay: true);

        module.Run();

        Assert.Equal(
            [
                Clear + "Cat\n<M>Enter the translation:<T> ",
                Clear + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\nDog\n<M>Enter the translation:<T> ",
            ],
            _outputsAtSpeak);
    }

    [Fact]
    public void Run_AutoPlayEscThenNo_SpeaksReprintedExerciseAgain()
    {
        var terminal = new ScriptedTerminal()
            .Type("bonj").Press(Keys.Escape, Keys.Char('n'))
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0), _spoken.Add, autoPlay: true);

        module.Run();

        Assert.Equal(["bonjour", "bonjour"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayEscThenNo_SpeaksAfterReprintedPrompt()
    {
        var terminal = new ScriptedTerminal()
            .Type("bonj").Press(Keys.Escape, Keys.Char('n'))
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0), SpeakAndCapture(terminal), autoPlay: true);

        module.Run();

        Assert.Equal(
            [
                Clear + "Hello\n<M>Enter the translation:<T> ",
                Clear + "Hello\n<M>Enter the translation:<T> bonj\nEnd this session? (y/n) n\nHello\n<M>Enter the translation:<T> ",
            ],
            _outputsAtSpeak);
    }

    [Fact]
    public void Run_AutoPlayEscThenYes_DoesNotSpeakAgain()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0), _spoken.Add, autoPlay: true);

        module.Run();

        Assert.Equal(["bonjour"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayLastExerciseRemoved_DoesNotSpeakAfterFinish()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0), _spoken.Add, autoPlay: true);

        module.Run();

        Assert.Equal(["chat"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayAndPlayKeys_SpeaksAgainOnPlayKeys()
    {
        var terminal = new ScriptedTerminal()
            .Type("pp")
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 1), _spoken.Add, autoPlay: true);

        module.Run();

        Assert.Equal(["chien", "chien"], _spoken);
    }

    [Theory]
    [InlineData(true, "", new string[0])]
    [InlineData(false, "", new string[0])]
    [InlineData(true, "pp", new[] { "chat" })]
    [InlineData(false, "pp", new[] { "chat" })]
    public void Run_AutoPlayOffWithVoice_SpeaksOnlyOnPlayKeys(bool playAtStart, string playKeys, string[] expectedSpoken)
    {
        var terminal = new ScriptedTerminal()
            .Type(playKeys)
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('n'))
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0, 1), _spoken.Add, autoPlay: false, playAtStart: playAtStart);

        module.Run();

        Assert.Equal(expectedSpoken, _spoken);
    }

    [Fact]
    public void Run_AutoPlayWithoutVoice_PrintsExercisesAndAnswersNormally()
    {
        var terminal = new ScriptedTerminal().Type("chat").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0, 1), autoPlay: true);

        module.Run();

        Assert.Equal(
            Clear + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\nDog\n<M>Enter the translation:<T> ",
            screen());
    }

    [Theory]
    [InlineData("shien", "<E>Wrong.<T> The correct answer is: chien")]
    [InlineData("", "The correct answer is: chien")]
    public void Run_AutoPlayWrongOrEmptyAnswer_PrintsNothingUntilContinueKey(string answer, string resultLine)
    {
        var terminal = new ScriptedTerminal().Type(answer).Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Enter, Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(Clear + "Dog\n<M>Enter the translation:<T> " + answer + "\n" + resultLine + "\n\n", screen());
    }

    [Fact]
    public void Run_AutoPlayWithoutVoiceWrongAnswer_PrintsNothingUntilContinueKey()
    {
        var terminal = new ScriptedTerminal().Type("shien").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Enter, Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Dog(), Cat()], 2, new ScriptedRandom(2, 0, 1, 0), autoPlay: true);

        module.Run();

        Assert.Equal(Clear + DogWrongAnswer, screen());
    }

    [Theory]
    [InlineData('\r', ConsoleKey.Enter)]
    [InlineData(' ', ConsoleKey.Spacebar)]
    public void Run_AutoPlayWrongAnswerThenContinueKey_PrintsNextExerciseWithEmptyInput(char keyChar, ConsoleKey key)
    {
        var terminal = new ScriptedTerminal().Type("shien").Press(Keys.Enter, Keys.Special(keyChar, key));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(
            Clear
            + DogWrongAnswer
            + "Cat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoPlayOtherKeysDuringPause_AreIgnored()
    {
        var terminal = new ScriptedTerminal()
            .Type("shien").Press(Keys.Enter)
            .Type("ch").Press(Keys.Backspace, Keys.LeftArrow, Keys.RightArrow, Keys.Special('\t', ConsoleKey.Tab), Keys.Char('n'))
            .Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(
            Clear
            + DogWrongAnswer
            + "Cat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoPlayWrongAnswer_SpeaksNextExerciseOnlyAfterContinueKey()
    {
        List<string>? spokenBeforeContinue = null;
        var terminal = new ScriptedTerminal()
            .Type("shien").Press(Keys.Enter)
            .Do(() => spokenBeforeContinue = [.. _spoken])
            .Press(Keys.Enter, Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(["chien"], spokenBeforeContinue);
    }

    [Fact]
    public void Run_AutoPlayWrongAnswerThenContinueKey_SpeaksNextExercise()
    {
        var terminal = new ScriptedTerminal()
            .Type("shien").Press(Keys.Enter, Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(["chien", "chat"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayEscDuringPause_AsksExitQuestion()
    {
        var terminal = new ScriptedTerminal().Type("shien").Press(Keys.Enter, Keys.Escape);
        var screen = Capture(terminal);
        terminal.Press(Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(
            Clear + DogWrongAnswer + "End this session? (y/n) ",
            screen());
    }

    [Fact]
    public void Run_AutoPlayEscThenYesDuringPause_WritesNothingAfterAnswer()
    {
        var terminal = new ScriptedTerminal().Type("shien").Press(Keys.Enter, Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(
            Clear + DogWrongAnswer + "End this session? (y/n) y\n",
            terminal.Output);
    }

    [Fact]
    public void Run_AutoPlayEscThenYesDuringPause_DoesNotSpeakNextExercise()
    {
        var terminal = new ScriptedTerminal().Type("shien").Press(Keys.Enter, Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(["chien"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayEscThenYesDuringPause_RecordsTimeWithoutCompletionOnce()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(4)).Type("shien").Press(Keys.Enter)
            .Do(Advance(6)).Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal([(10L, false)], _records);
    }

    [Fact]
    public void Run_AutoPlayKeyPressesDuringPause_CountForPracticeTime()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(4)).Type("shien").Press(Keys.Enter)
            .Do(Advance(55)).Press(Keys.Char('x'))
            .Do(Advance(55)).Press(Keys.Escape)
            .Do(Advance(5)).Press(Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal([(119L, false)], _records);
    }

    [Fact]
    public void Run_AutoPlayEscThenNoDuringPause_PrintsNextExerciseWithoutReprintingResult()
    {
        var terminal = new ScriptedTerminal().Type("shien").Press(Keys.Enter, Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(
            Clear
            + DogWrongAnswer
            + "End this session? (y/n) n\nCat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoPlayEscThenNoDuringPause_SpeaksNextExercise()
    {
        var terminal = new ScriptedTerminal()
            .Type("shien").Press(Keys.Enter, Keys.Escape, Keys.Char('n'))
            .Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(["chien", "chat"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayEmptyAnswerEscThenNoDuringPause_PrintsNextExerciseWithoutReprintingResult()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Enter, Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(
            Clear
            + "Dog\n<M>Enter the translation:<T> \nThe correct answer is: chien\n\n"
            + "End this session? (y/n) n\nCat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoPlayEscThenYesDuringPauseAfterEveryExerciseShown_RecordsTimeWithCompletion()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(4)).Type("shat").Press(Keys.Enter)
            .Do(Advance(6)).Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0), _spoken.Add, autoPlay: true);

        module.Run();

        Assert.Equal([(10L, true)], _records);
    }

    [Fact]
    public void Interrupt_DuringAutoPlayPause_RecordsTimeAtInterruptOnce()
    {
        PracticeModule? module = null;
        var terminal = new ScriptedTerminal()
            .Do(Advance(4)).Type("shien").Press(Keys.Enter)
            .Do(Advance(6)).Do(() => module!.Interrupt())
            .Do(Advance(50)).Press(Keys.Escape, Keys.Char('y'));
        module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal([(10L, false)], _records);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerExercisePrinted_SpeaksNothing()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayAfterAnswerCat(terminal, 2, new ScriptedRandom(1, 0), _spoken.Add);

        module.Run();

        Assert.Empty(_spoken);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerEscThenNo_SpeaksNothing()
    {
        var terminal = new ScriptedTerminal()
            .Type("ch").Press(Keys.Escape, Keys.Char('n'))
            .Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayAfterAnswerCat(terminal, 2, new ScriptedRandom(1, 0), _spoken.Add);

        module.Run();

        Assert.Empty(_spoken);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerCorrect_SpeaksAfterResultLineAndEmptyLine()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayAfterAnswerCat(terminal, 2, new ScriptedRandom(1, 0, 0), SpeakAndCapture(terminal));

        module.Run();

        Assert.Equal([Clear + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n"], _outputsAtSpeak);
    }

    [Theory]
    [InlineData("shat", "<E>Wrong.<T> The correct answer is: chat")]
    [InlineData("", "The correct answer is: chat")]
    public void Run_AutoPlayAfterAnswerWrongOrEmpty_SpeaksAfterResultLineBeforeContinueKey(string answer, string resultLine)
    {
        List<string>? outputsBeforeContinue = null;
        var terminal = new ScriptedTerminal()
            .Type(answer).Press(Keys.Enter)
            .Do(() => outputsBeforeContinue = [.. _outputsAtSpeak])
            .Press(Keys.Enter, Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayAfterAnswerCat(terminal, 2, new ScriptedRandom(1, 0, 0), SpeakAndCapture(terminal));

        module.Run();

        Assert.Equal([Clear + "Cat\n<M>Enter the translation:<T> " + answer + "\n" + resultLine + "\n\n"], outputsBeforeContinue);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerCatChatExample_SpeaksChatOnceAfterEachAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Type("shat").Press(Keys.Enter, Keys.Enter)
            .Press(Keys.Enter, Keys.Enter)
            .Type("ch").Press(Keys.Escape, Keys.Char('n'))
            .Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayAfterAnswerCat(terminal, 2, new ScriptedRandom(1, 0, 0, 0, 0), _spoken.Add);

        module.Run();

        Assert.Equal(["chat", "chat", "chat"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerLastExerciseRemoved_SpeaksBeforeCongratulations()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = CreateAutoPlayAfterAnswerCat(terminal, 1, new ScriptedRandom(1, 0), SpeakAndCapture(terminal));

        module.Run();

        Assert.Equal([Clear + "Cat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n"], _outputsAtSpeak);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerPlayKeys_SpeaksOnlyOnPlayKeys()
    {
        var terminal = new ScriptedTerminal()
            .Type("pp")
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 1), _spoken.Add, autoPlay: true, playAtStart: false);

        module.Run();

        Assert.Equal(["chien"], _spoken);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerEscThenNoDuringPause_SpeaksNextExerciseOnlyAfterItsAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("shien").Press(Keys.Enter, Keys.Escape, Keys.Char('n'))
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Dog(), Cat()], 2, new ScriptedRandom(2, 0, 1, 0), SpeakAndCapture(terminal), autoPlay: true, playAtStart: false);

        module.Run();

        Assert.Equal(
            [
                Clear + DogWrongAnswer,
                Clear + DogWrongAnswer + "End this session? (y/n) n\nCat\n<M>Enter the translation:<T> chat\n<S>Great!<T>\n\n",
            ],
            _outputsAtSpeak);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerWithoutVoiceWrongAnswer_PrintsResultAndWaitsForContinueKey()
    {
        var terminal = new ScriptedTerminal().Type("shien").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Enter, Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Dog(), Cat()], 2, new ScriptedRandom(2, 0, 1, 0), autoPlay: true, playAtStart: false);

        module.Run();

        Assert.Equal(Clear + DogWrongAnswer, screen());
    }

    [Fact]
    public void Run_DisplayVocabulary_PrintsVocabularyAfterClearBeforeFirstExercise()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Sofa(), Chair()], 1, new ScriptedRandom(2, 1), displayVocabularyOnStart: true);

        module.Run();

        Assert.Equal(Clear + Vocabulary + "a chair\n<M>Enter the translation:<T> ", screen());
    }

    [Fact]
    public void Run_DisplayVocabularyAnswerThenNextExercise_PrintsVocabularyOnlyOnce()
    {
        var terminal = new ScriptedTerminal().Type("un canapé").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Sofa(), Chair()], 2, new ScriptedRandom(2, 0, 1), displayVocabularyOnStart: true);

        module.Run();

        Assert.Equal(
            Clear + Vocabulary
            + "a sofa\n<M>Enter the translation:<T> un canapé\n<S>Great!<T>\n\n"
            + "a chair\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_DisplayVocabularyEscThenNo_ReprintsExerciseWithoutVocabulary()
    {
        var terminal = new ScriptedTerminal().Type("un can").Press(Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Sofa(), Chair()], 2, new ScriptedRandom(2, 0), displayVocabularyOnStart: true);

        module.Run();

        Assert.Equal(
            Clear + Vocabulary
            + "a sofa\n<M>Enter the translation:<T> un can\nEnd this session? (y/n) n\n"
            + "a sofa\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_DisplayVocabularyAutoPlayPauseThenSpace_PrintsNextExerciseWithoutVocabulary()
    {
        var terminal = new ScriptedTerminal().Type("une chose").Press(Keys.Enter, Keys.Char(' '));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Sofa(), Chair()], 2, new ScriptedRandom(2, 1, 0), autoPlay: true, displayVocabularyOnStart: true);

        module.Run();

        Assert.Equal(
            Clear + Vocabulary
            + "a chair\n<M>Enter the translation:<T> une chose\n<E>Wrong.<T> The correct answer is: une chaise\n\n"
            + "a sofa\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_DisplayVocabularyWithAutoPlay_SpeaksAfterVocabularyAndFirstPrompt()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Sofa(), Chair()], 2, new ScriptedRandom(2, 0), SpeakAndCapture(terminal), autoPlay: true, displayVocabularyOnStart: true);

        module.Run();

        var output = Assert.Single(_outputsAtSpeak);
        Assert.Equal(Clear + Vocabulary + "a sofa\n<M>Enter the translation:<T> ", output);
    }

    [Fact]
    public void Run_DisplayVocabularyTimeBeforeFirstExercise_IsNotPracticeTime()
    {
        var terminal = new ScriptedTerminal()
            .AfterWriting("VOCABULARY", Advance(100))
            .Do(Advance(5)).Type("chat").Press(Keys.Enter, Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0), displayVocabularyOnStart: true);

        module.Run();

        Assert.Equal([(5L, true)], _records);
    }

    [Fact]
    public void Run_NotesOnScreenExampleAutoTips_PrintsFileNotesVocabularyAndTip()
    {
        var terminal = new ScriptedTerminal()
            .Type("un chat").Press(Keys.Enter)
            .Type("une fenetre").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [ACat(), AWindow()], 2, new ScriptedRandom(2, 0, 1, 0), displayVocabularyOnStart: true, autoTips: true, notes: FileNotes);

        module.Run();

        Assert.Equal(
            Clear
            + "<N>Some theory about the practice<T>\n"
            + "\n"
            + "================================== VOCABULARY ==================================\n"
            + "a cat     un chat\n"
            + "a window  une fenêtre\n"
            + "\n"
            + "a cat\n<M>Enter the translation:<T> un chat\n<S>Great!<T>\n\n"
            + "a window\n<M>\u001b[3m  Window in a house\u001b[23m<T>\n<M>Enter the translation:<T> une fenetre\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n"
            + "a cat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_NotesOnScreenExampleAutoTipsFalse_PrintsExerciseWithoutTip()
    {
        var terminal = new ScriptedTerminal().Type("un chat").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [ACat(), AWindow()], 2, new ScriptedRandom(2, 0, 1), displayVocabularyOnStart: true, notes: FileNotes);

        module.Run();

        Assert.Equal(
            Clear
            + "<N>Some theory about the practice<T>\n"
            + "\n"
            + "================================== VOCABULARY ==================================\n"
            + "a cat     un chat\n"
            + "a window  une fenêtre\n"
            + "\n"
            + "a cat\n<M>Enter the translation:<T> un chat\n<S>Great!<T>\n\n"
            + "a window\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_FileNotesWithoutVocabulary_PrintsNotesAndEmptyLineBeforeFirstExercise()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0), notes: FileNotes);

        module.Run();

        Assert.Equal(
            Clear + "<N>Some theory about the practice<T>\n\nCat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_FileNotesEscThenNo_DoesNotPrintFileNotesAgain()
    {
        var terminal = new ScriptedTerminal().Type("ch").Press(Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0), notes: FileNotes);

        module.Run();

        Assert.Equal(
            Clear + "<N>Some theory about the practice<T>\n\n"
            + "Cat\n<M>Enter the translation:<T> ch\nEnd this session? (y/n) n\n"
            + "Cat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_MultiLineFileNotesWithLongLine_WrapsEachLineAtEightyColumns()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0), notes: "Summer words\n" + NotesText.SummerTheory + " " + NotesText.Everywhere);

        module.Run();

        Assert.Equal(
            Clear + "<N>Summer words\n" + NotesText.SummerTheory + "\n" + NotesText.Everywhere + "<T>\n\nCat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoTipsExerciseWithTip_PrintsTipBetweenOriginalAndPrompt()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), autoTips: true);

        module.Run();

        Assert.Equal(Clear + "a window\n" + WindowTipOnScreen + "<M>Enter the translation:<T> ", screen());
    }

    [Fact]
    public void Run_AutoTipsFalseExerciseWithTip_PrintsNoTip()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), autoTips: false);

        module.Run();

        Assert.Equal(Clear + "a window\n<M>Enter the translation:<T> ", screen());
    }

    [Fact]
    public void Run_AutoTipsExerciseWithoutTip_PrintsPromptRightAfterOriginal()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [ACat(), AWindow()], 2, new ScriptedRandom(2, 0), autoTips: true);

        module.Run();

        Assert.Equal(Clear + "a cat\n<M>Enter the translation:<T> ", screen());
    }

    [Fact]
    public void Run_AutoTipsExerciseShownAgain_PrintsTipEachTime()
    {
        var terminal = new ScriptedTerminal().Type("une fenêtre").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow()], 2, new ScriptedRandom(1, 0, 0), autoTips: true);

        module.Run();

        Assert.Equal(
            Clear
            + "a window\n" + WindowTipOnScreen + "<M>Enter the translation:<T> une fenêtre\n<S>Great!<T>\n\n"
            + "a window\n" + WindowTipOnScreen + "<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoTipsEscThenNo_PrintsExerciseAgainWithTip()
    {
        var terminal = new ScriptedTerminal().Type("une fen").Press(Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), autoTips: true);

        module.Run();

        Assert.Equal(
            Clear
            + "a window\n" + WindowTipOnScreen + "<M>Enter the translation:<T> une fen\nEnd this session? (y/n) n\n"
            + "a window\n" + WindowTipOnScreen + "<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoTipsFalseEscThenNo_PrintsExerciseAgainWithoutTip()
    {
        var terminal = new ScriptedTerminal().Type("une fen").Press(Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), autoTips: false);

        module.Run();

        Assert.Equal(
            Clear
            + "a window\n<M>Enter the translation:<T> une fen\nEnd this session? (y/n) n\n"
            + "a window\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoTipsDoubleT_AnswersAsOrdinaryInput()
    {
        var terminal = new ScriptedTerminal().Type("tt").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0, 1), autoTips: true);

        module.Run();

        Assert.Equal(
            Clear
            + "a window\n" + WindowTipOnScreen + "<M>Enter the translation:<T> tt\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n"
            + "a cat\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoTipsMultiLineTipWithEmptyLine_IndentsEachTextLine()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow("Window in a house\n\nPlural: des fenêtres"), ACat()], 2, new ScriptedRandom(2, 0), autoTips: true);

        module.Run();

        Assert.Equal(
            Clear + "a window\n<M>\u001b[3m  Window in a house\n\n  Plural: des fenêtres\u001b[23m<T>\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoTipsTipLineWithLeadingSpaces_KeepsThemAfterIndent()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [ACat("  un chat noir"), AWindow()], 2, new ScriptedRandom(2, 0), autoTips: true);

        module.Run();

        Assert.Equal(
            Clear + "a cat\n<M>\u001b[3m    un chat noir\u001b[23m<T>\n<M>Enter the translation:<T> ",
            screen());
    }

    [Theory]
    [InlineData(" eve", "  " + NotesText.SummerTheory + " eve")]
    [InlineData(" today", "  " + NotesText.SummerTheory + "\n  today")]
    public void Run_AutoTipsLongTipInWideWindow_WrapsAtSeventyEightColumnsAndIndentsEveryLine(string ending, string expectedLines)
    {
        var terminal = new ScriptedTerminal { Width = 120 };
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(NotesText.SummerTheory + ending), ACat()], 2, new ScriptedRandom(2, 0), autoTips: true);

        module.Run();

        Assert.Equal(
            Clear + "a window\n<M>\u001b[3m" + expectedLines + "\u001b[23m<T>\n<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoTipsWithVocabulary_VocabularyListsOnlyOriginalsAndTranslations()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [ACat("Cat in a house"), AWindow()], 2, new ScriptedRandom(2, 1), displayVocabularyOnStart: true, autoTips: true);

        module.Run();

        Assert.Equal(
            Clear
            + "================================== VOCABULARY ==================================\n"
            + "a cat     un chat\n"
            + "a window  une fenêtre\n"
            + "\n"
            + "a window\n" + WindowTipOnScreen + "<M>Enter the translation:<T> ",
            screen());
    }

    [Fact]
    public void Run_AutoPlayAutoTipsExerciseWithTip_SpeaksOnlyTranslationAfterTipAndPrompt()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), SpeakAndCapture(terminal), autoPlay: true, autoTips: true, notes: FileNotes);

        module.Run();

        Assert.Equal(["une fenêtre"], _spoken);
        Assert.Equal(
            Clear + "<N>Some theory about the practice<T>\n\na window\n" + WindowTipOnScreen + "<M>Enter the translation:<T> ",
            Assert.Single(_outputsAtSpeak));
    }

    [Fact]
    public void Run_TtAtEmptyPrompt_ClearsPromptLineAndPrintsTipThenPromptAgain()
    {
        var terminal = new ScriptedTerminal().Type("tt");
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(Clear + "a window\n" + TranslationPrompt + TipOnTt, screen());
    }

    [Theory]
    [InlineData("une fenêtre", "<S>Great!<T>")]
    [InlineData("une fenetre", "<E>Wrong.<T> The correct answer is: une fenêtre")]
    [InlineData("", "The correct answer is: une fenêtre")]
    public void Run_TtThenAnswer_PrintsAnswerAfterRepeatedPrompt(string answer, string resultLine)
    {
        var terminal = new ScriptedTerminal().Type("tt").Type(answer).Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + TipOnTt + answer + "\n" + resultLine + "\n\n"
            + "a cat\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_TtTwice_AnswersSecondTtAsOrdinaryInput()
    {
        var terminal = new ScriptedTerminal().Type("tttt").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + TipOnTt + "tt\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n"
            + "a cat\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_TtThenEscThenNo_PrintsExerciseAgainWithoutTip()
    {
        var terminal = new ScriptedTerminal().Type("tt").Press(Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + TipOnTt + "\nEnd this session? (y/n) n\n"
            + "a window\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_TtAfterEscThenNo_ShowsTipAgain()
    {
        var terminal = new ScriptedTerminal().Type("tt").Press(Keys.Escape, Keys.Char('n')).Type("tt");
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + TipOnTt + "\nEnd this session? (y/n) n\n"
            + "a window\n" + TranslationPrompt + TipOnTt,
            screen());
    }

    [Fact]
    public void Run_TtWhenExerciseIsPrintedAgain_ShowsTipAgain()
    {
        var terminal = new ScriptedTerminal().Type("tt").Type("une fenêtre").Press(Keys.Enter).Type("tt");
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow()], 2, new ScriptedRandom(1, 0, 0));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + TipOnTt + "une fenêtre\n<S>Great!<T>\n\n"
            + "a window\n" + TranslationPrompt + TipOnTt,
            screen());
    }

    [Fact]
    public void Run_TtExerciseWithoutTip_AnswersAsOrdinaryInput()
    {
        var terminal = new ScriptedTerminal().Type("tt").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [ACat(), AWindow()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(
            Clear + "a cat\n" + TranslationPrompt + "tt\n"
            + "<E>Wrong.<T> The correct answer is: un chat\n\n"
            + "a window\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_AutoPlayTt_ShowsTipWithoutSpeakingAgain()
    {
        var terminal = new ScriptedTerminal().Type("tt");
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), _spoken.Add, autoPlay: true);

        module.Run();

        Assert.Equal(Clear + "a window\n" + TranslationPrompt + TipOnTt, screen());
        Assert.Equal(["une fenêtre"], _spoken);
    }

    [Fact]
    public void Run_TtThenPlayKeys_SpeaksTranslation()
    {
        var terminal = new ScriptedTerminal().Type("ttpp").Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), _spoken.Add);

        module.Run();

        Assert.Equal(["une fenêtre"], _spoken);
    }

    [Fact]
    public void Run_TtMultiLineTip_PrintsIndentedTipBlockAfterClearedLine()
    {
        var terminal = new ScriptedTerminal().Type("tt");
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow("Window in a house\n\nPlural: des fenêtres"), ACat()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + "t\b \b" + ClearLine
            + "<M>\u001b[3m  Window in a house\n\n  Plural: des fenêtres\u001b[23m<T>\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_NotesOnScreenExampleAutoTipsFalseWithTt_PrintsTipInPlaceOfPrompt()
    {
        var terminal = new ScriptedTerminal()
            .Type("un chat").Press(Keys.Enter)
            .Type("tt").Type("une fenetre").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [ACat(), AWindow()], 2, new ScriptedRandom(2, 0, 1, 0), displayVocabularyOnStart: true, notes: FileNotes);

        module.Run();

        Assert.Equal(
            Clear
            + "<N>Some theory about the practice<T>\n"
            + "\n"
            + "================================== VOCABULARY ==================================\n"
            + "a cat     un chat\n"
            + "a window  une fenêtre\n"
            + "\n"
            + "a cat\n" + TranslationPrompt + "un chat\n<S>Great!<T>\n\n"
            + "a window\n" + TranslationPrompt + "t\b \b" + ClearLine + WindowTipOnScreen + TranslationPrompt + "une fenetre\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n"
            + "a cat\n" + TranslationPrompt,
            screen());
    }

    [Theory]
    [InlineData("une fenêtre", "<S>Great!<T>")]
    [InlineData("une fenetre", "<E>Wrong.<T> The correct answer is: une fenêtre")]
    [InlineData("", "The correct answer is: une fenêtre")]
    public void Run_AnswerWithHiddenTip_RedrawsTipPromptAndAnswerBeforeResult(string answer, string resultLine)
    {
        var terminal = new ScriptedTerminal().Type(answer).Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + answer + "\n"
            + TerminalText.MoveUpAndClear(1) + WindowTipOnScreen + TranslationPrompt + answer + "\n"
            + resultLine + "\n\n"
            + "a cat\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_AnswerWithHiddenTipAfterEscThenNo_RedrawsTipAgain()
    {
        var terminal = new ScriptedTerminal()
            .Type("tt").Press(Keys.Escape, Keys.Char('n'))
            .Type("une fenetre").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + TipOnTt + "\nEnd this session? (y/n) n\n"
            + "a window\n" + TranslationPrompt + "une fenetre\n"
            + TerminalText.MoveUpAndClear(1) + WindowTipOnScreen + TranslationPrompt + "une fenetre\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n"
            + "a cat\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_ShuffleOffWrongAnswerWithHiddenTipThenSameExerciseAgain_RedrawsTipAfterEachAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("une fenetre").Press(Keys.Enter)
            .Type("une fenêtre").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 1, new UnusedRandom(), shuffle: false);

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + "une fenetre\n"
            + TerminalText.MoveUpAndClear(1) + WindowTipOnScreen + TranslationPrompt + "une fenetre\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n"
            + "a window\n" + TranslationPrompt + "une fenêtre\n"
            + TerminalText.MoveUpAndClear(1) + WindowTipOnScreen + TranslationPrompt + "une fenêtre\n"
            + "<S>Great!<T>\n\n"
            + "a cat\n" + TranslationPrompt,
            screen());
    }

    [Theory]
    [InlineData(30, "une fen", 1)]
    [InlineData(30, "une fenê", 2)]
    [InlineData(30, "une fên", 1)]
    [InlineData(30, "une fenêtre une fenêtre une fenêtre u", 2)]
    [InlineData(30, "une fenêtre une fenêtre une fenêtre un", 3)]
    [InlineData(10, "une fenetre", 4)]
    [InlineData(0, "une fenêtre une fenêtre une fenêtre un", 1)]
    public void Run_AnswerWithHiddenTipInWindowOfWidth_MovesCursorUpOverPromptLineRows(int width, string answer, int rows)
    {
        var terminal = new ScriptedTerminal { Width = width }.Type(answer).Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + answer + "\n"
            + TerminalText.MoveUpAndClear(rows) + WindowTipOnScreen + TranslationPrompt + answer + "\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n"
            + "a cat\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_AnswerWithHiddenMultiLineTip_RedrawsWholeTipBlock()
    {
        var terminal = new ScriptedTerminal().Type("une fenetre").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow("Window in a house\n\nPlural: des fenêtres"), ACat()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + "une fenetre\n"
            + TerminalText.MoveUpAndClear(1) + "<M>\u001b[3m  Window in a house\n\n  Plural: des fenêtres\u001b[23m<T>\n"
            + TranslationPrompt + "une fenetre\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n"
            + "a cat\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_NotesOnScreenExampleAutoTipsFalseWithoutTt_InsertsTipAbovePromptAfterAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("un chat").Press(Keys.Enter)
            .Type("une fenetre").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [ACat(), AWindow()], 2, new ScriptedRandom(2, 0, 1, 0), displayVocabularyOnStart: true, notes: FileNotes);

        module.Run();

        Assert.Equal(
            Clear
            + "<N>Some theory about the practice<T>\n"
            + "\n"
            + "================================== VOCABULARY ==================================\n"
            + "a cat     un chat\n"
            + "a window  une fenêtre\n"
            + "\n"
            + "a cat\n" + TranslationPrompt + "un chat\n<S>Great!<T>\n\n"
            + "a window\n" + TranslationPrompt + "une fenetre\n"
            + TerminalText.MoveUpAndClear(1) + WindowTipOnScreen + TranslationPrompt + "une fenetre\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n"
            + "a cat\n" + TranslationPrompt,
            screen());
    }

    [Fact]
    public void Run_AutoPlayAnswerWithHiddenTip_RedrawsTipWithoutSpeakingAgain()
    {
        var terminal = new ScriptedTerminal().Type("une fenetre").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), _spoken.Add, autoPlay: true);

        module.Run();

        Assert.Equal(["une fenêtre"], _spoken);
        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + "une fenetre\n"
            + TerminalText.MoveUpAndClear(1) + WindowTipOnScreen + TranslationPrompt + "une fenetre\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n",
            screen());
    }

    [Fact]
    public void Run_AutoPlayAfterAnswerWithHiddenTip_SpeaksOnceAfterRedrawnResult()
    {
        var terminal = new ScriptedTerminal().Type("une fenetre").Press(Keys.Enter, Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), SpeakAndCapture(terminal), autoPlay: true, playAtStart: false);

        module.Run();

        Assert.Equal(
            Clear + "a window\n" + TranslationPrompt + "une fenetre\n"
            + TerminalText.MoveUpAndClear(1) + WindowTipOnScreen + TranslationPrompt + "une fenetre\n"
            + "<E>Wrong.<T> The correct answer is: une fenêtre\n\n",
            Assert.Single(_outputsAtSpeak));
    }

    [Theory]
    [InlineData("chat", true)]
    [InlineData("chien", false)]
    [InlineData("", false)]
    public void Run_Answer_ReportsExerciseAndWhetherCorrect(string answer, bool correct)
    {
        var cat = RunCatAnswerThenQuit(answer);

        var (exercise, reported) = Assert.Single(_answers);
        Assert.Same(cat, exercise);
        Assert.Equal(correct, reported);
    }

    [Theory]
    [InlineData("chat", "<S>Great!<T>")]
    [InlineData("chien", "<E>Wrong.<T> The correct answer is: chat")]
    [InlineData("", "The correct answer is: chat")]
    public void Run_Answer_ReportsRightAfterResultLine(string answer, string resultLine)
    {
        RunCatAnswerThenQuit(answer);

        Assert.Equal(
            Clear + "Cat\n" + TranslationPrompt + answer + "\n" + resultLine + "\n\n",
            Assert.Single(_outputsAtAnswer));
    }

    [Fact]
    public void Run_WhitespaceOnlyAnswer_ReportsWrong()
    {
        RunCatAnswerThenQuit("   ");

        Assert.False(Assert.Single(_answers).Correct);
    }

    [Fact]
    public void Run_ThreeAnswers_ReportsEachAnswerOnceInOrder()
    {
        var hello = Hello();
        var dog = Dog();
        var cat = Cat();
        var terminal = new ScriptedTerminal()
            .Type("bonjour").Press(Keys.Enter)
            .Type("shien").Press(Keys.Enter)
            .Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [hello, dog, cat], 2, new ScriptedRandom(3, 0, 1, 2, 0));

        module.Run();

        Assert.Equal(3, _answers.Count);
        Assert.Same(hello, _answers[0].Exercise);
        Assert.Same(dog, _answers[1].Exercise);
        Assert.Same(cat, _answers[2].Exercise);
        Assert.Equal([true, false, false], _answers.Select(answer => answer.Correct));
    }

    [Fact]
    public void Run_EscThenNoBeforeAnswer_ReportsOnlyTheAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("bonj").Press(Keys.Escape, Keys.Char('n'))
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.True(Assert.Single(_answers).Correct);
    }

    [Fact]
    public void Run_TtThenAnswer_ReportsOnlyTheAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("tt").Type("une fenêtre").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.True(Assert.Single(_answers).Correct);
    }

    [Fact]
    public void Run_HiddenTipShownAfterAnswer_ReportsAfterResultLineBelowTip()
    {
        var terminal = new ScriptedTerminal()
            .Type("une fenêtre").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0, 1));

        module.Run();

        Assert.EndsWith(
            WindowTipOnScreen + TranslationPrompt + "une fenêtre\n<S>Great!<T>\n\n",
            Assert.Single(_outputsAtAnswer),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_LastCorrectAnswer_ReportsBeforeCongratulations()
    {
        var terminal = new ScriptedTerminal().Type("chat").Press(Keys.Enter).Press(Keys.Enter);
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal(Clear + "Cat\n" + TranslationPrompt + "chat\n<S>Great!<T>\n\n", Assert.Single(_outputsAtAnswer));
    }

    [Fact]
    public void Run_WrongAnswerThenEscYesInAutoPlayPause_ReportsTheWrongAnswer()
    {
        var terminal = new ScriptedTerminal()
            .Type("chien").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0), _spoken.Add, autoPlay: true, playAtStart: false);

        module.Run();

        Assert.False(Assert.Single(_answers).Correct);
    }

    [Fact]
    public void Run_AutoPlayAfterAnswer_ReportsAnswerBeforeSpeaking()
    {
        var answersAtSpeak = new List<int>();
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayAfterAnswerCat(terminal, 2, new ScriptedRandom(1, 0, 0), _ => answersAtSpeak.Add(_answers.Count));

        module.Run();

        Assert.Equal([1], answersAtSpeak);
    }

    private static Exercise ACat(string tip = "") => new("a cat", "un chat", tip);

    private static Exercise AWindow(string tip = WindowTip) => new("a window", "une fenêtre", tip);

    private static Exercise Sofa() => new("a sofa", "un canapé");

    private static Exercise Chair() => new("a chair", "une chaise");

    private static Exercise Hello() => new("Hello", "bonjour");

    private static Exercise Dog() => new("Dog", "chien");

    private static Exercise Cat() => new("Cat", "chat");

    private static Exercise RecordedCat() => new("Cat", "chat", recording: "cat.wav");

    private static Func<string> Capture(ScriptedTerminal terminal)
    {
        string? output = null;
        terminal.Do(() => output = terminal.Output);
        return () => output ?? throw new InvalidOperationException("The screen was not captured.");
    }

    private Action<string> SpeakAndCapture(ScriptedTerminal terminal) => translation =>
    {
        _spoken.Add(translation);
        _outputsAtSpeak.Add(terminal.Output);
    };

    private Exercise RunCatAnswerThenQuit(string answer)
    {
        var cat = Cat();
        var terminal = new ScriptedTerminal().Type(answer).Press(Keys.Enter).Press(Keys.Escape, Keys.Char('y'));
        Create(terminal, [cat, Dog()], 2, new ScriptedRandom(2, 0, 1)).Run();
        return cat;
    }

    private Action Advance(int seconds) => () => _clock.Advance(TimeSpan.FromSeconds(seconds));

    private PracticeModule CreateAutoPlayDogThenCat(ScriptedTerminal terminal) =>
        Create(terminal, [Dog(), Cat()], 2, new ScriptedRandom(2, 0, 1, 0), _spoken.Add, autoPlay: true);

    private PracticeModule CreateAutoPlayAfterAnswerCat(ScriptedTerminal terminal, int repetitions, Random random, Action<string> speak) =>
        Create(terminal, [Cat()], repetitions, random, speak, autoPlay: true, playAtStart: false);

    private PracticeModule Create(
        ScriptedTerminal terminal,
        IReadOnlyList<Exercise> exercises,
        int repetitions,
        Random random,
        Action<string>? speak = null,
        bool autoPlay = false,
        bool playAtStart = true,
        bool displayVocabularyOnStart = false,
        bool autoTips = false,
        string notes = "",
        bool shuffle = true,
        SpokenSide spokenSide = SpokenSide.Translation,
        Func<string, bool>? fileExists = null,
        Action<long, bool>? saved = null,
        Action<Exercise, bool>? answered = null,
        Func<Action?>? ending = null)
    {
        return new PracticeModule(
            terminal,
            exercises,
            notes,
            repetitions,
            random,
            _clock,
            Colors,
            new ExerciseSound(fileExists ?? (_ => false), _player, speak, spokenSide).For,
            new PracticeOptions(autoPlay, playAtStart, displayVocabularyOnStart, autoTips, shuffle),
            new PracticeCallbacks(
                saved ?? ((seconds, completed) =>
                {
                    _records.Add((seconds, completed));
                    _outputsAtRecord.Add(terminal.Output);
                }),
                answered ?? ((exercise, correct) =>
                {
                    _answers.Add((exercise, correct));
                    _outputsAtAnswer.Add(terminal.Output);
                }),
                ending));
    }

    private static Action<long, bool> SaveEvent(List<string> events) => (seconds, completed) => events.Add($"saved {seconds} {completed}");

    private static Func<Action?> AskThenWrite(List<string> events) => () =>
    {
        events.Add("asked");
        return () => events.Add("written");
    };

    private Func<Action?> SlowEnding(List<string> events) => () =>
    {
        _clock.Advance(TimeSpan.FromSeconds(40));
        events.Add("ended");
        return null;
    };

    private Func<Action?> WriteEnding(ScriptedTerminal terminal) => () =>
    {
        _outputsAtEnding.Add(terminal.Output);
        terminal.Write("ENDING\n");
        return null;
    };
}
