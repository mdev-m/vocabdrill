using VocabDrill.Tests.Support;
using static VocabDrill.Tests.Support.AppScreens;

namespace VocabDrill.Tests;

public sealed class AppPracticeTypeTests : IDisposable
{
    private const string TypeLine = "# vocabdrill-type: pronunciation";

    private const string Chat = "un chat (a cat)";

    private const string Chien = "un chien (a dog)";

    private const string Oiseau = "un oiseau (a bird)";

    private const string Hibou = "un hibou (an owl)";

    private const string TypeList = "1. Translation\n2. Pronunciation\n3. Combined\n\n";

    private const string TypePrompt = "Enter a practice type number: ";

    private const string SharesPrompt = "Enter the share of each type: ";

    private const string InvalidShares = "Invalid input. Example: 1-30, 2-70.\n";

    private const string CriterionPrompt = "Enter a criterion number (1): ";

    private const string VocabulariesPrompt = "Enter vocabulary numbers: ";

    private const string CategoriesPrompt = "Enter category numbers (all): ";

    private const string NoWords = "No words to practice.\n";

    private const string AllCriteria =
        "1. Recommended: a mix of weak, long unpracticed, new, and well-known words\n"
        + "2. Weakest: words with the lowest success rate, new words excluded\n"
        + "3. Least practiced: words with the fewest answers, new words excluded\n"
        + "4. Not practiced for long: words with the oldest last practice, new words excluded\n"
        + "5. New only: words you do not know yet\n"
        + "6. Review known: well-known words not practiced for the longest time\n"
        + "7. Chosen vocabularies: words taken evenly from the vocabularies you list\n"
        + "\n";

    private const string PronunciationCriteria =
        "1. Least practiced: words with the fewest answers, new words excluded\n"
        + "2. Not practiced for long: words with the oldest last practice, new words excluded\n"
        + "3. New only: words you do not know yet\n"
        + "4. Chosen vocabularies: words taken evenly from the vocabularies you list\n"
        + "\n";

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private readonly ManualTimeProvider _clock = new();

    public AppPracticeTypeTests() => _folder.WriteAppConfig("Smart", displayVocabularyOnStart: "false");

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Run_NewPracticeOnlyPronunciationExercises_ListsFourCriteriaWithoutTypeStep()
    {
        AddSounds("sounds.txt", "0b4d1e85", Chat);
        EnterSteps().Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput("-c\n\n" + PronunciationCriteria + CriterionPrompt + MenuClear);
    }

    [Fact]
    public void Run_NewPracticeTranslationExercisesOnlyInArchive_ListsFourCriteriaWithoutTypeStep()
    {
        AddSounds("sounds.txt", "0b4d1e85", Chat);
        _folder.AddContentFile("Archive/animals.txt", "7f3a9c2e", "cat\tchat");
        EnterSteps().Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput("-c\n\n" + PronunciationCriteria + CriterionPrompt + MenuClear);
    }

    [Fact]
    public void Run_NewPracticeTwoTypes_KeepsMenuThenListsTypesAndCombined()
    {
        AddOneWordOfEachType();
        EnterSteps().Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput(SmartCommands + SmartPrompt + "-c\n\n" + TypeList + TypePrompt + MenuClear);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("4")]
    [InlineData("x")]
    public void Run_NewPracticeInvalidType_PrintsNumberRangeAndPromptsAgain(string type)
    {
        AddOneWordOfEachType();
        EnterSteps(type).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput(TypePrompt + type + "\nInvalid input. Enter a number from 1 to 3.\n" + TypePrompt + MenuClear);
    }

    [Theory]
    [InlineData("1", AllCriteria)]
    [InlineData(" 2 ", PronunciationCriteria)]
    public void Run_NewPracticeType_ListsCriteriaOfThatType(string type, string criteria)
    {
        AddOneWordOfEachType();
        EnterSteps(type).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput(TypePrompt + type + "\n\n" + criteria + CriterionPrompt + MenuClear);
    }

    [Fact]
    public void Run_NewPracticeCombined_AsksSharesThenListsAllCriteria()
    {
        AddOneWordOfEachType();
        EnterSteps("3", "1-70, 2").Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput(TypePrompt + "3\n" + SharesPrompt + "1-70, 2\n\n" + AllCriteria + CriterionPrompt + MenuClear);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1, 2-50")]
    [InlineData("3-50")]
    public void Run_NewPracticeInvalidShares_PrintsExampleAndPromptsAgain(string shares)
    {
        AddOneWordOfEachType();
        EnterSteps("3", shares).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput(SharesPrompt + shares + "\n" + InvalidShares + SharesPrompt + MenuClear);
    }

    [Theory]
    [InlineData(TypePrompt)]
    [InlineData(SharesPrompt, "3")]
    [InlineData(CriterionPrompt, "2")]
    [InlineData(CriterionPrompt, "3", "1-70, 2")]
    public void Run_NewPracticeEscAtStep_ShowsSmartMenu(string prompt, params string[] answers)
    {
        AddOneWordOfEachType();
        EnterSteps(answers).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(TypePrompt, _terminal.Output, StringComparison.Ordinal);
        AssertOutput(prompt + MenuClear + Welcome);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("5")]
    public void Run_NewPracticePronunciationInvalidCriterion_PrintsNumberRangeAndPromptsAgain(string criterion)
    {
        AddOneWordOfEachType();
        EnterSteps("2", criterion).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput(CriterionPrompt + criterion + "\nInvalid input. Enter a number from 1 to 4.\n" + CriterionPrompt + MenuClear);
    }

    [Theory]
    [InlineData("", CategoriesPrompt)]
    [InlineData("1", CategoriesPrompt)]
    [InlineData("3", CategoriesPrompt)]
    [InlineData("4", VocabulariesPrompt)]
    public void Run_NewPracticePronunciationCriterion_AsksCategoriesOrVocabularies(string criterion, string prompt)
    {
        AddOneWordOfEachType();
        EnterSteps("2", criterion).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput(PronunciationCriteria + CriterionPrompt + criterion + "\n" + prompt + MenuClear);
    }

    [Theory]
    [InlineData("", Chien, Oiseau, Chat)]
    [InlineData("1", Chien, Oiseau, Chat)]
    [InlineData("2", Chat, Oiseau, Chien)]
    [InlineData("3", Hibou)]
    public void Run_NewPracticePronunciationCriterion_PracticesPronunciationWordsInCriterionOrder(string criterion, params string[] words)
    {
        AddPracticedWordsOfEachType();
        StartPractice("2", criterion, "", "20").Press([.. words.Select(_ => Keys.Enter)]);
        FinishWithoutSaving();

        CreateApp().Run();

        AssertPracticed([.. words.Select(Heard)]);
    }

    [Fact]
    public void Run_NewPracticeTranslation_PracticesOnlyTranslationWords()
    {
        AddPracticedWordsOfEachType();
        StartPractice("1", "3", "", "20").Answer("chien", "chat", "oiseau");
        FinishWithoutSaving();

        CreateApp().Run();

        AssertPracticed(Correct("dog", "chien"), Correct("cat", "chat"), Correct("bird", "oiseau"));
    }

    [Fact]
    public void Run_NewPracticePronunciationChosenVocabularies_PracticesOnlyTheirPronunciationWords()
    {
        AddOneWordOfEachType();
        StartPractice("2", "4", "1, 2", "20").Press(Keys.Enter);
        FinishWithoutSaving();

        CreateApp().Run();

        AssertPracticed(Heard(Chat));
    }

    [Fact]
    public void Run_NewPracticeCombinedFirstShareLarger_PracticesTranslationWordsThenPronunciationWords()
    {
        AddPracticedWordsOfEachType();
        StartPractice("3", "1-70, 2", "3", "", "3").Answer("chien", "chat").Press(Keys.Enter);
        FinishWithoutSaving();

        CreateApp().Run();

        AssertPracticed(Correct("dog", "chien"), Correct("cat", "chat"), Heard(Chien));
    }

    [Fact]
    public void Run_NewPracticeCombinedPronunciationShareFirstInInput_KeepsOrderOfTypeList()
    {
        AddPracticedWordsOfEachType();
        StartPractice("3", "2-70, 1", "3", "", "3").Answer("chien").Press(Keys.Enter, Keys.Enter);
        FinishWithoutSaving();

        CreateApp().Run();

        AssertPracticed(Correct("dog", "chien"), Heard(Chien), Heard(Oiseau));
    }

    [Fact]
    public void Run_NewPracticeCombinedTypeWithFewerWordsThanShare_DoesNotMoveShortfallToOtherType()
    {
        AddPracticedAnimals();
        AddSounds("sounds.txt", "0b4d1e85", Chat);
        _folder.AddDays(_clock, (Chat, "2026-07-10", 1, 0));
        StartPractice("3", "1-50, 2", "3", "", "4").Answer("chien", "chat").Press(Keys.Enter);
        FinishWithoutSaving();

        CreateApp().Run();

        AssertPracticed(Correct("dog", "chien"), Correct("cat", "chat"), Heard(Chat));
    }

    [Fact]
    public void Run_NewPracticeCombinedSameTranslationInBothTypes_PracticesBothWords()
    {
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "a cat\tun chat");
        AddSounds("sounds.txt", "0b4d1e85", "un chat");
        StartPractice("3", "1-50, 2", "5", "", "2").Answer("un chat").Press(Keys.Enter);
        FinishWithoutSaving();

        CreateApp().Run();

        AssertPracticed(Correct("a cat", "un chat"), Heard("un chat"));
    }

    [Fact]
    public void Run_NewPracticeCombinedChosenVocabularies_PracticesTheirWordsByTypeFirst()
    {
        AddOneWordOfEachType();
        _folder.AddContentFile("food.txt", "c1d2e3f4", "bread\tpain");
        StartPractice("3", "1-50, 2", "7", "3, 1", "20").Answer("chat").Press(Keys.Enter);
        FinishWithoutSaving();

        CreateApp().Run();

        AssertPracticed(Correct("cat", "chat"), Heard(Chat));
    }

    [Fact]
    public void Run_NewPracticeCombinedCategories_PracticesTheirWordsByTypeThenByCategoryInInputOrder()
    {
        _folder.AddContentFile("French/animals.txt", "7f3a9c2e", "cat\tchat");
        AddSounds("French/sounds.txt", "0b4d1e85", Chat);
        _folder.AddContentFile("Nature/birds.txt", "a1b2c3d4", "owl\thibou");
        AddSounds("Nature/calls.txt", "c1d2e3f4", Hibou);
        _folder.AddContentFile("food.txt", "d4c3b2a1", "bread\tpain");
        StartPractice("3", "1-50, 2", "5", "2, 1", "20").Answer("hibou", "chat").Press(Keys.Enter, Keys.Enter);
        FinishWithoutSaving();

        CreateApp().Run();

        AssertPracticed(Correct("owl", "hibou"), Correct("cat", "chat"), Heard(Hibou), Heard(Chat));
    }

    [Fact]
    public void Run_NewPracticePronunciationEmptySelection_AsksCriterionOfSameTypeAgain()
    {
        AddOneWordOfEachType();
        StartPractice("2", "1", "", "20").Type("5").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        AssertOutput(NoWords + CriterionPrompt + "5\nInvalid input. Enter a number from 1 to 4.\n" + CriterionPrompt + MenuClear);
    }

    [Fact]
    public void Run_NewPracticeCombinedEmptySelectionThenOtherCriterion_KeepsShares()
    {
        AddOneWordOfEachType();
        StartPractice("3", "1-50, 2", "2", "", "20");
        EnterPracticeSetup("5", "", "20").Answer("chat").Press(Keys.Enter);
        FinishWithoutSaving();

        CreateApp().Run();

        AssertOutput(NoWords + CriterionPrompt + "5\n" + CategoriesPrompt);
        AssertPracticed(Correct("cat", "chat"), Heard(Chat));
    }

    [Theory]
    [InlineData("Translation", "1", "5", "", "20")]
    [InlineData("Pronunciation", "2", "3", "", "20")]
    [InlineData("Combined", "3", "1-50, 2", "5", "", "20")]
    [InlineData("Pronunciation", "3", "2", "5", "", "20")]
    public void Run_NewPracticeEnded_SavesSessionWithTypeOfItsWords(string expected, params string[] answers)
    {
        AddOneWordOfEachType();
        StartPractice(answers).Press(Keys.Escape, Keys.Char('y'), Keys.Char('n')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(TypePrompt, _terminal.Output, StringComparison.Ordinal);
        Assert.Equal(expected, Assert.Single(_folder.StoredSessions()).ExerciseType);
    }

    [Theory]
    [InlineData("2", "Pronunciation")]
    [InlineData("3", "Combined")]
    public void Run_StoredVocabularyEnded_SavesSessionWithTypeOfItsWords(string vocabulary, string expected)
    {
        AddOneWordOfEachType();
        _folder.AddCombined(_clock, ("cat", 1), (Chat, 2));
        _terminal.Type(vocabulary).Press(Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char('n'), Keys.Escape, Keys.Char('y')).QuitMenu();

        CreateApp().Run();

        Assert.Equal(expected, Assert.Single(_folder.StoredSessions()).ExerciseType);
    }

    private static string Correct(string original, string translation) =>
        original + "\n" + TranslationPrompt + translation + "\n" + SuccessColor + "Great!" + TextColor + "\n\n";

    private static string Heard(string word) =>
        word + "\n" + MutedColor + "Sounds good. Press Enter or Space for next word." + TextColor + "\n\n";

    private App CreateApp() =>
        new(_folder.Path, _terminal, new SayEngine(FakeProcessRunner.Succeeding(Voices), new CurrentSound()), new FakeAudioPlayer(), _clock, _random, true);

    private void AddSounds(string relativePath, string id, params string[] words) =>
        _folder.AddContentFile(relativePath, id, [TypeLine, .. words.Select(word => word + "\t" + word)]);

    private void AddOneWordOfEachType()
    {
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        AddSounds("sounds.txt", "0b4d1e85", Chat);
    }

    private void AddPracticedAnimals()
    {
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien", "bird\toiseau");
        _folder.AddDays(_clock, ("cat", "2026-07-10", 3, 1), ("dog", "2026-07-10", 2, 0), ("bird", "2026-07-10", 5, 1));
    }

    private void AddPracticedWordsOfEachType()
    {
        AddPracticedAnimals();
        AddSounds("sounds.txt", "0b4d1e85", Chat, Chien, Oiseau, Hibou);
        _folder.AddDays(_clock, (Chat, "2026-07-01", 5, 0), (Chien, "2026-07-10", 1, 0), (Oiseau, "2026-07-05", 3, 0));
    }

    private ScriptedTerminal EnterSteps(params string[] answers) => _terminal.Type("-c").Press(Keys.Enter).Answer(answers);

    private ScriptedTerminal StartPractice(params string[] answers)
    {
        EnterSteps();
        return EnterPracticeSetup(answers);
    }

    private ScriptedTerminal EnterPracticeSetup(params string[] answers) =>
        _terminal.Answer(answers).Type("1").Press(Keys.Enter, Keys.Char('n'));

    private void FinishWithoutSaving() => _terminal.Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

    private void AssertOutput(string expected) => Assert.Contains(expected, _terminal.Output, StringComparison.Ordinal);

    private void AssertPracticed(params string[] exercises) =>
        AssertOutput(ShufflePrompt + "n\n" + ClearScreen + string.Concat(exercises) + SuccessColor + "CONGRATULATIONS!!!" + TextColor + "\n");
}
