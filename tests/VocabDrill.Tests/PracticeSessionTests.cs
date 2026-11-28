using VocabDrill.Tests.Support;

namespace VocabDrill.Tests;

public sealed class PracticeSessionTests
{
    [Fact]
    public void Next_FreshSession_ReturnsExerciseAtRandomIndex()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var hello = new Exercise("hello", "bonjour");
        var session = new PracticeSession([cat, dog, hello], 2);

        var shown = session.Next(new ScriptedRandom(3, 1));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void Next_FreshSession_AcceptsFirstExercise()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);

        var shown = session.Next(new ScriptedRandom(2, 0));

        Assert.Same(cat, shown);
    }

    [Fact]
    public void Current_AfterNext_ReturnsPickedExercise()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);

        session.Next(new ScriptedRandom(2, 1));

        Assert.Same(dog, session.Current);
    }

    [Fact]
    public void Next_RandomRepeatsLastShown_RepeatsPickUntilDifferentExercise()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));

        var shown = session.Next(new ScriptedRandom(2, 0, 0, 1));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void Current_AfterRepeatedPick_ReturnsDifferentExercise()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));

        session.Next(new ScriptedRandom(2, 0, 0, 1));

        Assert.Same(dog, session.Current);
    }

    [Fact]
    public void Next_SingleExerciseShownLast_ReturnsSameExercise()
    {
        var cat = new Exercise("cat", "chat");
        var session = new PracticeSession([cat], 2);
        var random = new ScriptedRandom(1, 0, 0);
        session.Next(random);
        session.Answer("chien");

        var shown = session.Next(random);

        Assert.Same(cat, shown);
    }

    [Fact]
    public void Next_LastShownRemoved_PicksAmongRemainingInOriginalOrder()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var hello = new Exercise("hello", "bonjour");
        var session = new PracticeSession([cat, dog, hello], 1);
        session.Next(new ScriptedRandom(3, 1));
        session.Answer("chien");

        var shown = session.Next(new ScriptedRandom(2, 1));

        Assert.Same(hello, shown);
    }

    [Fact]
    public void Answer_CorrectBelowRepetitions_ReturnsCorrect()
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var session = new PracticeSession([cat], 3);
        session.Next(new ScriptedRandom(1, 0));

        var result = session.Answer("chat");

        Assert.Equal(AnswerResult.Correct, result);
    }

    [Fact]
    public void Answer_Correct_IncrementsSuccessAmount()
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var session = new PracticeSession([cat], 3);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chat");

        Assert.Equal(2, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_CorrectReachingRepetitions_ReturnsCorrect()
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));

        var result = session.Answer("chat");

        Assert.Equal(AnswerResult.Correct, result);
    }

    [Fact]
    public void Answer_CorrectReachingRepetitions_SetsSuccessAmountToRepetitions()
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));

        session.Answer("chat");

        Assert.Equal(2, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_CorrectReachingRepetitions_RemovesExercise()
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chat");

        var shown = session.Next(new ScriptedRandom(1, 0));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void Answer_CorrectBelowRepetitions_KeepsExercise()
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 3);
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
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var session = new PracticeSession([cat], 3);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chat");

        Assert.False(session.IsFinished);
    }

    [Fact]
    public void Answer_CorrectReachingRepetitionsForLastExercise_FinishesSession()
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var session = new PracticeSession([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chat");

        Assert.True(session.IsFinished);
    }

    [Fact]
    public void Answer_Wrong_ReturnsWrong()
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var session = new PracticeSession([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        var result = session.Answer("chien");

        Assert.Equal(AnswerResult.Wrong, result);
    }

    [Fact]
    public void Answer_Wrong_KeepsSuccessAmount()
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var session = new PracticeSession([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chien");

        Assert.Equal(1, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_WrongWithOneRepetition_KeepsExercise()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 1);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chien");

        var shown = session.Next(new ScriptedRandom(2, 1));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void Answer_WrongForLastExercise_LeavesSessionUnfinished()
    {
        var cat = new Exercise("cat", "chat");
        var session = new PracticeSession([cat], 1);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chien");

        Assert.False(session.IsFinished);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("\t")]
    public void Answer_EmptyOrWhitespace_ReturnsSkipped(string input)
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var session = new PracticeSession([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        var result = session.Answer(input);

        Assert.Equal(AnswerResult.Skipped, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("\t")]
    public void Answer_EmptyOrWhitespace_KeepsSuccessAmount(string input)
    {
        var cat = new Exercise("cat", "chat") { SuccessAmount = 1 };
        var session = new PracticeSession([cat], 2);
        session.Next(new ScriptedRandom(1, 0));

        session.Answer(input);

        Assert.Equal(1, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_EmptyForLastExercise_LeavesSessionUnfinished()
    {
        var cat = new Exercise("cat", "chat");
        var session = new PracticeSession([cat], 1);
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
        var session = new PracticeSession([exercise], 2);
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
        var session = new PracticeSession([exercise], 2);
        session.Next(new ScriptedRandom(1, 0));

        var result = session.Answer(input);

        Assert.Equal(AnswerResult.Wrong, result);
    }

    [Fact]
    public void Answer_TranslationOfOtherExercise_ReturnsWrong()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 1));

        var result = session.Answer("chat");

        Assert.Equal(AnswerResult.Wrong, result);
    }

    [Fact]
    public void Answer_CorrectForCurrent_LeavesOtherSuccessAmountsUnchanged()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);
        session.Next(new ScriptedRandom(2, 1));

        session.Answer("chien");

        Assert.Equal(0, cat.SuccessAmount);
    }

    [Fact]
    public void Answer_OneRepetitionCorrect_RemovesExercise()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var hello = new Exercise("hello", "bonjour");
        var session = new PracticeSession([cat, dog, hello], 1);
        session.Next(new ScriptedRandom(3, 0));
        session.Answer("chat");

        var shown = session.Next(new ScriptedRandom(2, 0));

        Assert.Same(dog, shown);
    }

    [Fact]
    public void IsFinished_FreshSession_ReturnsFalse()
    {
        var session = new PracticeSession([new Exercise("cat", "chat")], 1);

        Assert.False(session.IsFinished);
    }

    [Fact]
    public void IsFinished_SomeExercisesRemain_ReturnsFalse()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 1);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chat");

        Assert.False(session.IsFinished);
    }

    [Fact]
    public void IsFinished_AllExercisesAnsweredOnceWithOneRepetition_ReturnsTrue()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 1);
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("chien");

        Assert.True(session.IsFinished);
    }

    [Fact]
    public void IsFinished_AllExercisesReachRepetitions_ReturnsTrue()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var session = new PracticeSession([cat, dog], 2);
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
        var session = new PracticeSession([new Exercise("cat", "chat")], 1);

        Assert.False(session.AllShown);
    }

    [Fact]
    public void AllShown_TwoOfThreeShown_ReturnsFalse()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var hello = new Exercise("hello", "bonjour");
        var session = new PracticeSession([cat, dog, hello], 2);
        session.Next(new ScriptedRandom(3, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(3, 1));
        session.Answer("chien");

        Assert.False(session.AllShown);
    }

    [Fact]
    public void AllShown_AllThreeShownLastWithEmptyAnswer_ReturnsTrue()
    {
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var hello = new Exercise("hello", "bonjour");
        var session = new PracticeSession([cat, dog, hello], 2);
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
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var hello = new Exercise("hello", "bonjour");
        var session = new PracticeSession([cat, dog, hello], 3);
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
        var cat = new Exercise("cat", "chat");
        var dog = new Exercise("dog", "chien");
        var hello = new Exercise("hello", "bonjour");
        var session = new PracticeSession([cat, dog, hello], 1);
        session.Next(new ScriptedRandom(3, 0));
        session.Answer("chat");
        session.Next(new ScriptedRandom(2, 0));
        session.Answer("chien");
        session.Next(new ScriptedRandom(1, 0));

        session.Answer("");

        Assert.True(session.AllShown);
    }
}
