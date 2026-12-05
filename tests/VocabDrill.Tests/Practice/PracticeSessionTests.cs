using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class PracticeSessionTests
{
    [Fact]
    public void Next_FreshSession_ReturnsExerciseAtRandomIndex()
    {
        var cat = Cat();
        var dog = Dog();
        var hello = Hello();
        var session = Shuffled([cat, dog, hello], 2);

        var shown = session.Next(new ScriptedRandom(3, 1));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void Next_FreshSession_AcceptsFirstExercise()
    {
        var cat = Cat();
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);

        var shown = session.Next(new ScriptedRandom(2, 0));

        Assert.Same(cat, shown);
    }

    [Fact]
    public void Current_AfterNext_ReturnsPickedExercise()
    {
        var cat = Cat();
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);

        session.Next(new ScriptedRandom(2, 1));

        Assert.Same(dog, session.Current);
    }

    [Fact]
    public void Next_RandomRepeatsLastShown_RepeatsPickUntilDifferentExercise()
    {
        var cat = Cat();
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));

        var shown = session.Next(new ScriptedRandom(2, 0, 0, 1));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void Next_SingleExerciseShownLast_ReturnsSameExercise()
    {
        var cat = Cat();
        var session = Shuffled([cat], 2);
        var random = new ScriptedRandom(1, 0, 0);
        session.Next(random);
        session.Answer("chien");

        var shown = session.Next(random);

        Assert.Same(cat, shown);
    }

    [Fact]
    public void Next_LastShownRemoved_PicksAmongRemainingInOriginalOrder()
    {
        var cat = Cat();
        var dog = Dog();
        var hello = Hello();
        var session = Shuffled([cat, dog, hello], 1);
        session.Next(new ScriptedRandom(3, 1));
        session.Answer("chien");

        var shown = session.Next(new ScriptedRandom(2, 1));

        Assert.Same(hello, shown);
    }

    [Fact]
    public void Answer_CorrectBelowRepetitions_ReturnsCorrect()
    {
        var cat = Cat(successAmount: 1);
        var session = Shuffled([cat], 3);
        session.Next(new ScriptedRandom(1, 0));

        var result = session.Answer("chat");

        Assert.Equal(AnswerResult.Correct, result);
    }

    [Fact]
    public void Answer_Correct_IncrementsSuccessAmount()
    {
        var cat = Cat(successAmount: 1);
        var session = Shuffled([cat], 3);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chat");

        Assert.Equal(2, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_CorrectReachingRepetitions_ReturnsCorrect()
    {
        var cat = Cat(successAmount: 1);
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));

        var result = session.Answer("chat");

        Assert.Equal(AnswerResult.Correct, result);
    }

    [Fact]
    public void Answer_CorrectReachingRepetitions_SetsSuccessAmountToRepetitions()
    {
        var cat = Cat(successAmount: 1);
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));

        session.Answer("chat");

        Assert.Equal(2, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_CorrectReachingRepetitions_RemovesExercise()
    {
        var cat = Cat(successAmount: 1);
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chat");

        var shown = session.Next(new ScriptedRandom(1, 0));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void Current_AfterCorrectAnswerRemovesExercise_ReturnsRemovedExercise()
    {
        var cat = Cat(successAmount: 1);
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));

        session.Answer("chat");

        Assert.Same(cat, session.Current);
    }

    [Fact]
    public void Answer_CorrectBelowRepetitions_KeepsExercise()
    {
        var cat = Cat(successAmount: 1);
        var dog = Dog();
        var session = Shuffled([cat, dog], 3);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(2, 1));
        session.Answer("chien");

        var shown = session.Next(new ScriptedRandom(2, 0));

        Assert.Same(cat, shown);
    }

    [Fact]
    public void Answer_CorrectBelowRepetitionsForLastExercise_LeavesSessionUnfinished()
    {
        var cat = Cat(successAmount: 1);
        var session = Shuffled([cat], 3);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chat");

        Assert.False(session.IsFinished);
    }

    [Fact]
    public void Answer_CorrectReachingRepetitionsForLastExercise_FinishesSession()
    {
        var cat = Cat(successAmount: 1);
        var session = Shuffled([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chat");

        Assert.True(session.IsFinished);
    }

    [Fact]
    public void Answer_Wrong_ReturnsWrong()
    {
        var cat = Cat(successAmount: 1);
        var session = Shuffled([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        var result = session.Answer("chien");

        Assert.Equal(AnswerResult.Wrong, result);
    }

    [Fact]
    public void Answer_Wrong_KeepsSuccessAmount()
    {
        var cat = Cat(successAmount: 1);
        var session = Shuffled([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chien");

        Assert.Equal(1, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_WrongWithOneRepetition_KeepsExercise()
    {
        var cat = Cat();
        var dog = Dog();
        var session = Shuffled([cat, dog], 1);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chien");

        var shown = session.Next(new ScriptedRandom(2, 1));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void Answer_WrongForLastExercise_LeavesSessionUnfinished()
    {
        var cat = Cat();
        var session = Shuffled([cat], 1);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chien");

        Assert.False(session.IsFinished);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("\t")]
    [InlineData("\u00A0")]
    [InlineData("\u3000")]
    [InlineData("\u00A0 \t")]
    public void Answer_EmptyOrWhitespace_ReturnsSkipped(string input)
    {
        var cat = Cat(successAmount: 1);
        var session = Shuffled([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        var result = session.Answer(input);

        Assert.Equal(AnswerResult.Skipped, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("\t")]
    [InlineData("\u00A0")]
    [InlineData("\u3000")]
    [InlineData("\u00A0 \t")]
    public void Answer_EmptyOrWhitespace_KeepsSuccessAmount(string input)
    {
        var cat = Cat(successAmount: 1);
        var session = Shuffled([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer(input);

        Assert.Equal(1, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_EmptyForLastExercise_LeavesSessionUnfinished()
    {
        var cat = Cat();
        var session = Shuffled([cat], 1);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("");

        Assert.False(session.IsFinished);
    }

    [Theory]
    [InlineData("chat", "Chat")]
    [InlineData("chat", "  chat ")]
    [InlineData("été", "été")]
    [InlineData("été", "été")]
    [InlineData("bonjour", "\tbonjour ")]
    public void Answer_MatchingAfterNormalization_ReturnsCorrect(string translation, string input)
    {
        var exercise = new Exercise("summer", translation);
        var session = Shuffled([exercise], 2);
        session.Next(new ScriptedRandom(1, 0));

        var result = session.Answer(input);

        Assert.Equal(AnswerResult.Correct, result);
    }

    [Theory]
    [InlineData("café", "cafe")]
    [InlineData("été", "ete")]
    [InlineData("garçon", "garcon")]
    public void Answer_MissingDiacritic_ReturnsWrong(string translation, string input)
    {
        var exercise = new Exercise("coffee", translation);
        var session = Shuffled([exercise], 2);
        session.Next(new ScriptedRandom(1, 0));

        var result = session.Answer(input);

        Assert.Equal(AnswerResult.Wrong, result);
    }

    [Fact]
    public void Answer_TranslationOfOtherExercise_ReturnsWrong()
    {
        var cat = Cat();
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 1));

        var result = session.Answer("chat");

        Assert.Equal(AnswerResult.Wrong, result);
    }

    [Fact]
    public void Answer_CorrectForCurrent_LeavesOtherSuccessAmountsUnchanged()
    {
        var cat = Cat();
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 1));

        session.Answer("chien");

        Assert.Equal(0, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_OneRepetitionCorrect_RemovesExercise()
    {
        var cat = Cat();
        var dog = Dog();
        var hello = Hello();
        var session = Shuffled([cat, dog, hello], 1);
        session.Next(new ScriptedRandom(3, 0));
        session.Answer("chat");

        var shown = session.Next(new ScriptedRandom(2, 0));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void IsFinished_FreshSession_ReturnsFalse()
    {
        var session = Shuffled([Cat()], 1);

        Assert.False(session.IsFinished);
    }

    [Fact]
    public void IsFinished_SomeExercisesRemain_ReturnsFalse()
    {
        var cat = Cat();
        var dog = Dog();
        var session = Shuffled([cat, dog], 1);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chat");

        Assert.False(session.IsFinished);
    }

    [Fact]
    public void IsFinished_AllExercisesAnsweredOnceWithOneRepetition_ReturnsTrue()
    {
        var cat = Cat();
        var dog = Dog();
        var session = Shuffled([cat, dog], 1);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chien");

        Assert.True(session.IsFinished);
    }

    [Fact]
    public void IsFinished_AllExercisesReachRepetitions_ReturnsTrue()
    {
        var cat = Cat();
        var dog = Dog();
        var session = Shuffled([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(2, 1));
        session.Answer("chien");
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chien");

        Assert.True(session.IsFinished);
    }

    [Fact]
    public void AllShown_FreshSession_ReturnsFalse()
    {
        var session = Shuffled([Cat()], 1);

        Assert.False(session.AllShown);
    }

    [Fact]
    public void AllShown_TwoOfThreeShown_ReturnsFalse()
    {
        var cat = Cat();
        var dog = Dog();
        var hello = Hello();
        var session = Shuffled([cat, dog, hello], 2);
        session.Next(new ScriptedRandom(3, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(3, 1));
        session.Answer("chien");

        Assert.False(session.AllShown);
    }

    [Fact]
    public void AllShown_AllThreeShownLastWithEmptyAnswer_ReturnsTrue()
    {
        var cat = Cat();
        var dog = Dog();
        var hello = Hello();
        var session = Shuffled([cat, dog, hello], 2);
        session.Next(new ScriptedRandom(3, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(3, 1));
        session.Answer("chien");
        session.Next(new ScriptedRandom(3, 2));

        session.Answer("");

        Assert.True(session.AllShown);
    }

    [Fact]
    public void AllShown_SameExerciseShownRepeatedly_ReturnsFalse()
    {
        var cat = Cat();
        var dog = Dog();
        var hello = Hello();
        var session = Shuffled([cat, dog, hello], 3);
        session.Next(new ScriptedRandom(3, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(3, 1));
        session.Answer("chien");
        session.Next(new ScriptedRandom(3, 0));
        session.Answer("chat");

        Assert.False(session.AllShown);
    }

    [Fact]
    public void AllShown_AllShownWithSomeRemoved_ReturnsTrue()
    {
        var cat = Cat();
        var dog = Dog();
        var hello = Hello();
        var session = Shuffled([cat, dog, hello], 1);
        session.Next(new ScriptedRandom(3, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chien");
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("");

        Assert.True(session.AllShown);
    }

    [Fact]
    public void Next_FileOrderFreshSession_ReturnsFirstExercise()
    {
        var cat = Cat();
        var session = InFileOrder([cat, Dog(), Sun()], 2);

        var shown = session.Next(new UnusedRandom());

        Assert.Same(cat, shown);
    }

    [Fact]
    public void Next_FileOrder_DoesNotUseRandom()
    {
        var session = InFileOrder([Cat(), Dog(), Sun()], 2);

        var exception = Record.Exception(() => Practice(session, "chat", "chien", "soleil", "chat", "chien", "soleil"));

        Assert.Null(exception);
    }

    [Fact]
    public void Next_FileOrderEveryAnswerCorrect_ShowsFileOrderRepetitionsTimes()
    {
        var session = InFileOrder([Cat(), Dog(), Sun()], 2);

        var shown = Practice(session, "chat", "chien", "soleil", "chat", "chien", "soleil");

        Assert.Equal(["cat", "dog", "sun", "cat", "dog", "sun"], shown);
    }

    [Fact]
    public void IsFinished_FileOrderEveryAnswerCorrectRepetitionsTimes_ReturnsTrue()
    {
        var session = InFileOrder([Cat(), Dog(), Sun()], 2);

        Practice(session, "chat", "chien", "soleil", "chat", "chien", "soleil");

        Assert.True(session.IsFinished);
    }

    [Fact]
    public void Next_FileOrderWrongAndEmptyAnswers_RepeatsSameExerciseUntilCorrect()
    {
        var session = InFileOrder([Cat(), Dog()], 1);

        var shown = Practice(session, "chien", "chat", "", "chien");

        Assert.Equal(["cat", "cat", "dog", "dog"], shown);
    }

    [Fact]
    public void IsFinished_FileOrderWrongAndEmptyAnswersThenCorrect_ReturnsTrue()
    {
        var session = InFileOrder([Cat(), Dog()], 1);

        Practice(session, "chien", "chat", "", "chien");

        Assert.True(session.IsFinished);
    }

    [Fact]
    public void Next_FileOrderLastExerciseWrong_RepeatsLastExercise()
    {
        var session = InFileOrder([Cat(), Dog(), Sun()], 1);

        var shown = Practice(session, "chat", "chien", "lune", "soleil");

        Assert.Equal(["cat", "dog", "sun", "sun"], shown);
    }

    [Fact]
    public void IsFinished_FileOrderLastExerciseCorrectAfterOthersRemoved_ReturnsTrue()
    {
        var session = InFileOrder([Cat(), Dog(), Sun()], 1);

        Practice(session, "chat", "chien", "lune", "soleil");

        Assert.True(session.IsFinished);
    }

    [Fact]
    public void Next_FileOrderAfterLastExercise_WrapsToFirstRemainingExercise()
    {
        var dog = Dog();
        var session = InFileOrder([Cat(successAmount: 1), dog, Sun()], 2);
        Practice(session, "chat", "chien", "soleil");

        var shown = session.Next(new UnusedRandom());

        Assert.Same(dog, shown);
    }

    [Fact]
    public void Next_FileOrderNextExerciseRemoved_SkipsToFollowingRemainingExercise()
    {
        var sun = Sun();
        var session = InFileOrder([Cat(), Dog(successAmount: 1), sun], 2);
        Practice(session, "chat", "chien", "soleil", "chat");

        var shown = session.Next(new UnusedRandom());

        Assert.Same(sun, shown);
    }

    [Fact]
    public void Next_FileOrderSingleExerciseAnsweredCorrectly_ReturnsSameExercise()
    {
        var cat = Cat();
        var session = InFileOrder([cat], 2);
        Practice(session, "chat");

        var shown = session.Next(new UnusedRandom());

        Assert.Same(cat, shown);
    }

    private static PracticeSession Shuffled(IReadOnlyList<Exercise> exercises, int repetitions) => new(exercises, repetitions, shuffle: true);

    private static PracticeSession InFileOrder(IReadOnlyList<Exercise> exercises, int repetitions) => new(exercises, repetitions, shuffle: false);

    private static List<string> Practice(PracticeSession session, params string[] answers)
    {
        var random = new UnusedRandom();
        var shown = new List<string>();
        foreach (var answer in answers)
        {
            shown.Add(session.Next(random).Original);
            session.Answer(answer);
        }

        return shown;
    }

    private static Exercise Cat(int successAmount = 0) => new("cat", "chat") { SuccessAmount = successAmount };

    private static Exercise Dog(int successAmount = 0) => new("dog", "chien") { SuccessAmount = successAmount };

    private static Exercise Sun() => new("sun", "soleil");

    private static Exercise Hello() => new("hello", "bonjour");
}
