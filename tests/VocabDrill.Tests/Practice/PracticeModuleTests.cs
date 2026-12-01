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

    private const string WindowNote = "Window in a house";

    private const string SummerTheory = "The French word for summer is été and it is a masculine noun: un été chaud";

    private const string Everywhere = "everywhere in the country";

    private const string DogWrongAnswer = "Dog\nEnter the translation: shien\n<E>Wrong. The correct answer is: chien<T>\n\n";

    private static readonly PracticeColors Colors = new("<T>", "<S>", "<E>", "<N>");

    private readonly ManualTimeProvider _clock = new();
    private readonly List<(long Seconds, bool Completed)> _records = [];
    private readonly List<string> _outputsAtRecord = [];
    private readonly List<string> _spoken = [];
    private readonly List<string> _outputsAtSpeak = [];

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
            + "Hello\nEnter the translation: bonjour\n<S>Great!<T>\n\n"
            + "Dog\nEnter the translation: shien\n<E>Wrong. The correct answer is: chien<T>\n\n"
            + "Cat\nEnter the translation: \nThe correct answer is: chat\n\n"
            + "Hello\nEnter the translation: ",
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

        Assert.Equal(Clear + "Cat\nEnter the translation:   \nThe correct answer is: chat\n\nCat\nEnter the translation: ", screen());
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
            Clear + "Cat\nEnter the translation: chat\n<S>Great!<T>\n\nDog\nEnter the translation: ",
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
            + "Cat\nEnter the translation: chat\n<S>Great!<T>\n\n"
            + "Cat\nEnter the translation: chat\n<S>Great!<T>\n\n"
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
            + "Cat\nEnter the translation: chat\n<S>Great!<T>\n\n"
            + "<S>CONGRATULATIONS!!!<T>\n"
            + "Practice time: 1 minute, 5 seconds\n"
            + "Press any key to return to the menu.\n",
            screen());
    }

    [Theory]
    [InlineData("chat", "<S>Great!<T>")]
    [InlineData("shat", "<E>Wrong. The correct answer is: chat<T>")]
    [InlineData("", "The correct answer is: chat")]
    public void Run_ResultLine_IsFollowedByEmptyLineBeforeNextOriginal(string answer, string resultLine)
    {
        var terminal = new ScriptedTerminal().Type(answer).Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat()], 2, new ScriptedRandom(1, 0, 0));

        module.Run();

        Assert.EndsWith(resultLine + "\n\nCat\nEnter the translation: ", screen(), StringComparison.Ordinal);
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

    [Fact]
    public void Run_IdleGapBetweenKeys_ExcludesGapFromRecordedTime()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(5)).Type("ch")
            .Do(Advance(200)).Type("at")
            .Do(Advance(3)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal([(8L, true)], _records);
    }

    [Fact]
    public void Run_KeyPressesEvery100Seconds_CountAllGaps()
    {
        var terminal = new ScriptedTerminal()
            .Do(Advance(100)).Type("c")
            .Do(Advance(100)).Type("h")
            .Do(Advance(100)).Type("a")
            .Do(Advance(100)).Type("t")
            .Do(Advance(100)).Press(Keys.Enter)
            .Press(Keys.Char('x'));
        var module = Create(terminal, [Cat()], 1, new ScriptedRandom(1, 0));

        module.Run();

        Assert.Equal([(500L, true)], _records);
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

        Assert.Equal(Clear + "Hello\nEnter the translation: bonj\nEnd this session? (y/n) ", screen());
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
            Clear + "Hello\nEnter the translation: bonj\nEnd this session? (y/n) n\nHello\nEnter the translation: ",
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
            Clear + "Hello\nEnter the translation: \nEnd this session? (y/n) n\nHello\nEnter the translation: ",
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
    public void Run_PlayKeysWithoutVoice_AnswersAsOrdinaryInput()
    {
        var terminal = new ScriptedTerminal().Type("pp").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 1, 0));

        module.Run();

        Assert.Equal(
            Clear + "Dog\nEnter the translation: pp\n<E>Wrong. The correct answer is: chien<T>\n\nCat\nEnter the translation: ",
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
    public void Run_EscThenYes_WritesExactOutputAndNothingAfterAnswer()
    {
        var terminal = new ScriptedTerminal().Type("bonj").Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Hello(), Dog()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(Clear + "Hello\nEnter the translation: bonj\nEnd this session? (y/n) y\n", terminal.Output);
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

    [Fact]
    public void Interrupt_AfterFinishStopsTimer_RecordsShownPracticeTime()
    {
        PracticeModule? module = null;
        var terminal = new ScriptedTerminal()
            .Do(Advance(30)).Type("chat")
            .Do(Advance(35)).Press(Keys.Enter)
            .Press(Keys.Char('x'))
            .AfterWriting("Practice time: 1 minute, 5 seconds", () =>
            {
                _clock.Advance(TimeSpan.FromSeconds(100));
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
        Assert.Equal(Clear + "Dog\nEnter the translation: ", output);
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
                Clear + "Cat\nEnter the translation: ",
                Clear + "Cat\nEnter the translation: chat\n<S>Great!<T>\n\nDog\nEnter the translation: ",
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
                Clear + "Hello\nEnter the translation: ",
                Clear + "Hello\nEnter the translation: bonj\nEnd this session? (y/n) n\nHello\nEnter the translation: ",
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

    [Fact]
    public void Run_AutoPlayOffWithVoice_SpeaksNothingWithoutPlayKeys()
    {
        var terminal = new ScriptedTerminal()
            .Type("chat").Press(Keys.Enter)
            .Press(Keys.Escape, Keys.Char('n'))
            .Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0, 1), _spoken.Add, autoPlay: false);

        module.Run();

        Assert.Empty(_spoken);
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
            Clear + "Cat\nEnter the translation: chat\n<S>Great!<T>\n\nDog\nEnter the translation: ",
            screen());
    }

    [Theory]
    [InlineData("shien", "<E>Wrong. The correct answer is: chien<T>")]
    [InlineData("", "The correct answer is: chien")]
    public void Run_AutoPlayWrongOrEmptyAnswer_PrintsNothingUntilContinueKey(string answer, string resultLine)
    {
        var terminal = new ScriptedTerminal().Type(answer).Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Enter, Keys.Escape, Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal(Clear + "Dog\nEnter the translation: " + answer + "\n" + resultLine + "\n\n", screen());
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
            + "Cat\nEnter the translation: ",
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
            + "Cat\nEnter the translation: ",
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
            .Do(Advance(100)).Press(Keys.Char('x'))
            .Do(Advance(100)).Press(Keys.Escape)
            .Do(Advance(5)).Press(Keys.Char('y'));
        var module = CreateAutoPlayDogThenCat(terminal);

        module.Run();

        Assert.Equal([(209L, false)], _records);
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
            + "End this session? (y/n) n\nCat\nEnter the translation: ",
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
            + "Dog\nEnter the translation: \nThe correct answer is: chien\n\n"
            + "End this session? (y/n) n\nCat\nEnter the translation: ",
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
    public void Run_DisplayVocabulary_PrintsVocabularyAfterClearBeforeFirstExercise()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Sofa(), Chair()], 1, new ScriptedRandom(2, 1), displayVocabularyOnStart: true);

        module.Run();

        Assert.Equal(Clear + Vocabulary + "a chair\nEnter the translation: ", screen());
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
            + "a sofa\nEnter the translation: un canapé\n<S>Great!<T>\n\n"
            + "a chair\nEnter the translation: ",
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
            + "a sofa\nEnter the translation: un can\nEnd this session? (y/n) n\n"
            + "a sofa\nEnter the translation: ",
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
            + "a chair\nEnter the translation: une chose\n<E>Wrong. The correct answer is: une chaise<T>\n\n"
            + "a sofa\nEnter the translation: ",
            screen());
    }

    [Fact]
    public void Run_DisplayVocabularyWithAutoPlay_SpeaksAfterVocabularyAndFirstPrompt()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Sofa(), Chair()], 2, new ScriptedRandom(2, 0), SpeakAndCapture(terminal), autoPlay: true, displayVocabularyOnStart: true);

        module.Run();

        var output = Assert.Single(_outputsAtSpeak);
        Assert.Equal(Clear + Vocabulary + "a sofa\nEnter the translation: ", output);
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
    public void Run_NotesOnScreenExample_PrintsFileNotesVocabularyAndExerciseNote()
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
            + "a cat\nEnter the translation: un chat\n<S>Great!<T>\n\n"
            + "a window\n<N>Window in a house<T>\nEnter the translation: ",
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
            Clear + "<N>Some theory about the practice<T>\n\nCat\nEnter the translation: ",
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
            + "Cat\nEnter the translation: ch\nEnd this session? (y/n) n\n"
            + "Cat\nEnter the translation: ",
            screen());
    }

    [Fact]
    public void Run_MultiLineFileNotesWithLongLine_WrapsEachLineAtEightyColumns()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [Cat(), Dog()], 2, new ScriptedRandom(2, 0), notes: "Summer words\n" + SummerTheory + " " + Everywhere);

        module.Run();

        Assert.Equal(
            Clear + "<N>Summer words\n" + SummerTheory + "\n" + Everywhere + "<T>\n\nCat\nEnter the translation: ",
            screen());
    }

    [Fact]
    public void Run_ExerciseNote_PrintsNoteBetweenOriginalAndPrompt()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(Clear + "a window\n<N>Window in a house<T>\nEnter the translation: ", screen());
    }

    [Fact]
    public void Run_ExerciseWithNoteShownAgain_PrintsNoteEachTime()
    {
        var terminal = new ScriptedTerminal().Type("une fenêtre").Press(Keys.Enter);
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow()], 2, new ScriptedRandom(1, 0, 0));

        module.Run();

        Assert.Equal(
            Clear
            + "a window\n<N>Window in a house<T>\nEnter the translation: une fenêtre\n<S>Great!<T>\n\n"
            + "a window\n<N>Window in a house<T>\nEnter the translation: ",
            screen());
    }

    [Fact]
    public void Run_ExerciseNoteEscThenNo_PrintsExerciseAgainWithNote()
    {
        var terminal = new ScriptedTerminal().Type("une fen").Press(Keys.Escape, Keys.Char('n'));
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(
            Clear
            + "a window\n<N>Window in a house<T>\nEnter the translation: une fen\nEnd this session? (y/n) n\n"
            + "a window\n<N>Window in a house<T>\nEnter the translation: ",
            screen());
    }

    [Fact]
    public void Run_MultiLineExerciseNoteWithEmptyLine_PrintsLinesAsOneNotesBlock()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow("Window in a house\n\nPlural: des fenêtres"), ACat()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(
            Clear + "a window\n<N>Window in a house\n\nPlural: des fenêtres<T>\nEnter the translation: ",
            screen());
    }

    [Fact]
    public void Run_LongExerciseNoteInWideWindow_WrapsAtEightyColumns()
    {
        var terminal = new ScriptedTerminal { Width = 120 };
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(SummerTheory + " " + Everywhere), ACat()], 2, new ScriptedRandom(2, 0));

        module.Run();

        Assert.Equal(
            Clear + "a window\n<N>" + SummerTheory + "\n" + Everywhere + "<T>\nEnter the translation: ",
            screen());
    }

    [Fact]
    public void Run_ExerciseNotesWithVocabulary_VocabularyListsOnlyOriginalsAndTranslations()
    {
        var terminal = new ScriptedTerminal();
        var screen = Capture(terminal);
        terminal.Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [ACat("Cat in a house"), AWindow()], 2, new ScriptedRandom(2, 1), displayVocabularyOnStart: true);

        module.Run();

        Assert.Equal(
            Clear
            + "================================== VOCABULARY ==================================\n"
            + "a cat     un chat\n"
            + "a window  une fenêtre\n"
            + "\n"
            + "a window\n<N>Window in a house<T>\nEnter the translation: ",
            screen());
    }

    [Fact]
    public void Run_AutoPlayExerciseWithNote_SpeaksOnlyTranslationAfterNoteAndPrompt()
    {
        var terminal = new ScriptedTerminal().Press(Keys.Escape, Keys.Char('y'));
        var module = Create(terminal, [AWindow(), ACat()], 2, new ScriptedRandom(2, 0), SpeakAndCapture(terminal), autoPlay: true, notes: FileNotes);

        module.Run();

        Assert.Equal(["une fenêtre"], _spoken);
        Assert.Equal(
            Clear + "<N>Some theory about the practice<T>\n\na window\n<N>Window in a house<T>\nEnter the translation: ",
            Assert.Single(_outputsAtSpeak));
    }

    private static Exercise ACat(string note = "") => new("a cat", "un chat", note);

    private static Exercise AWindow(string note = WindowNote) => new("a window", "une fenêtre", note);

    private static Exercise Sofa() => new("a sofa", "un canapé");

    private static Exercise Chair() => new("a chair", "une chaise");

    private static Exercise Hello() => new("Hello", "bonjour");

    private static Exercise Dog() => new("Dog", "chien");

    private static Exercise Cat() => new("Cat", "chat");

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

    private Action Advance(int seconds) => () => _clock.Advance(TimeSpan.FromSeconds(seconds));

    private PracticeModule CreateAutoPlayDogThenCat(ScriptedTerminal terminal) =>
        Create(terminal, [Dog(), Cat()], 2, new ScriptedRandom(2, 0, 1, 0), _spoken.Add, autoPlay: true);

    private PracticeModule Create(
        ScriptedTerminal terminal,
        IReadOnlyList<Exercise> exercises,
        int repetitions,
        Random random,
        Action<string>? speak = null,
        bool autoPlay = false,
        bool displayVocabularyOnStart = false,
        string notes = "")
    {
        return new PracticeModule(
            terminal,
            exercises,
            notes,
            repetitions,
            random,
            _clock,
            Colors,
            speak,
            new PracticeOptions(autoPlay, displayVocabularyOnStart),
            (seconds, completed) =>
            {
                _records.Add((seconds, completed));
                _outputsAtRecord.Add(terminal.Output);
            });
    }
}
