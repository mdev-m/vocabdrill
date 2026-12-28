using VocabDrill.Tests.Support;
using static VocabDrill.Tests.Support.AppScreens;

namespace VocabDrill.Tests;

public sealed class AppNewPracticeTests : IDisposable
{
    private const string Today = "2026-07-14";

    private const string Earlier = "2026-07-10";

    private const string CriterionPrompt = "Enter a criterion number (1): ";

    private const string WordsPrompt = "Enter the number of words (20): ";

    private const string InvalidCriterion = "Invalid input. Enter a number from 1 to 7.\n";

    private const string VocabulariesPrompt = "Enter vocabulary numbers: ";

    private const string InvalidVocabularies = "Invalid input. Enter vocabulary numbers from the list, separated by commas.\n";

    private const string CategoriesPrompt = "Enter category numbers (all): ";

    private const string InvalidCategories = "Invalid input. Enter category numbers from the list, separated by commas.\n";

    private const string InvalidWords = "Invalid input. Enter a number from 1 to 999.\n";

    private const string SaveQuestion = "Save this vocabulary? (y/n) ";

    private const string CriteriaList =
        "1. Recommended: a mix of weak, long unpracticed, new, and well-known words\n"
        + "2. Weakest: words with the lowest success rate, new words excluded\n"
        + "3. Least practiced: words with the fewest answers, new words excluded\n"
        + "4. Not practiced for long: words with the oldest last practice, new words excluded\n"
        + "5. New only: words you do not know yet\n"
        + "6. Review known: well-known words not practiced for the longest time\n"
        + "7. Chosen vocabularies: words taken evenly from the vocabularies you list\n"
        + "\n";

    private static readonly (string Original, string Translation)[] WeakestOrder = [("dog", "chien"), ("cat", "chat"), ("bird", "oiseau")];

    private readonly TemporaryFolder _folder = new();
    private readonly ScriptedTerminal _terminal = new();
    private readonly MenuRandom _random = new();
    private readonly ManualTimeProvider _clock = new();

    public void Dispose() => _folder.Dispose();

    [Theory]
    [InlineData("-c")]
    [InlineData("-combined")]
    public void Run_ModeSmartNewPracticeCommand_KeepsMenuThenListsCriteriaAfterEmptyLineAndPrompt(string command)
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type(command).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            SmartMenuOpening("1      animals" + Spaces(33) + "2      0%    0") + "\n" + NoPracticeTimes + SmartCommands + SmartPrompt
            + command + "\n\n" + CriteriaList + CriterionPrompt,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEmptyCriterion_PracticesRecommendedSelection()
    {
        WriteSmartConfig();
        AddAnimals();
        _folder.AddDays(_clock, ("cat", Earlier, 3, 0));
        _terminal.Type("-c").Press(Keys.Enter, Keys.Enter, Keys.Enter, Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char('n'))
            .Answer("chat", "chien").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + Correct("cat", "chat") + Correct("dog", "chien") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("8")]
    [InlineData("x")]
    [InlineData("01")]
    public void Run_ModeSmartNewPracticeInvalidCriterion_PrintsInvalidCriterionAndPromptsAgain(string criterion)
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type("-c").Press(Keys.Enter).Type(criterion).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(CriterionPrompt + criterion + "\n" + InvalidCriterion + CriterionPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeCriterionWithSpaces_PracticesWeakestSelection()
    {
        WriteSmartConfig();
        AddWeakestAnimalsAndNewFish();
        StartPractice(" 2 ", "999").Answer("chien", "chat", "oiseau").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + Correct("dog", "chien") + Correct("cat", "chat") + Correct("bird", "oiseau") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeWhitespaceOnlyCriterion_PracticesRecommendedSelection()
    {
        WriteSmartConfig();
        AddWeakestAnimalsAndNewFish();
        StartPractice("   ", "999").Answer("chien", "chat", "oiseau", "poisson").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen
            + Correct("dog", "chien") + Correct("cat", "chat") + Correct("bird", "oiseau") + Correct("fish", "poisson") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("6")]
    public void Run_ModeSmartNewPracticeCriterionOneToSix_AsksCategoryNumbers(string criterion)
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type("-c").Press(Keys.Enter).Type(criterion).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(CriterionPrompt + criterion + "\n" + CategoriesPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1")]
    [InlineData("2, 1")]
    public void Run_ModeSmartNewPracticeCategoryNumbers_AsksNumberOfWords(string categories)
    {
        WriteSmartConfig();
        AddCategoryFiles();
        _terminal.Type("-c").Press(Keys.Enter).Type("1").Press(Keys.Enter).Type(categories).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(CategoriesPrompt + categories + "\n" + WordsPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1 2")]
    [InlineData("1-2")]
    [InlineData("a")]
    [InlineData(",1")]
    [InlineData("3")]
    [InlineData("9, 0")]
    public void Run_ModeSmartNewPracticeInvalidCategoryNumbers_PrintsInvalidCategoriesAndPromptsAgain(string categories)
    {
        WriteSmartConfig();
        AddCategoryFiles();
        _terminal.Type("-c").Press(Keys.Enter).Type("1").Press(Keys.Enter).Type(categories).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            CategoriesPrompt + categories + "\n" + InvalidCategories + CategoriesPrompt + MenuClear,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeCombinedCategoryNumber_PrintsInvalidCategoriesAndPromptsAgain()
    {
        WriteSmartConfig();
        AddChosenVocabularies();
        _terminal.Type("-c").Press(Keys.Enter).Type("1").Press(Keys.Enter).Type("2").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(CategoriesPrompt + "2\n" + InvalidCategories + CategoriesPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEscAtCategoryNumbersFromSecondPage_ShowsSmartMenuAtFirstPage()
    {
        WriteSmartConfig();
        _folder.AddPagedFiles();
        _terminal.Press(Keys.RightArrow).Type("-c").Press(Keys.Enter, Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(CategoriesPrompt + MenuClear + Welcome, _terminal.Output, StringComparison.Ordinal);
        Assert.EndsWith(FirstPageLine + "\n\n" + NoPracticeTimes + SmartCommands + SmartPrompt + QuitAnswered + ExitSequence, LastMenuScreen(), StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeOneCategory_PracticesOnlyItsWords()
    {
        WriteSmartConfig();
        AddCategoryFiles();
        StartCategoryPractice("5", "2").Answer("hibou").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + Correct("owl", "hibou") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeCollapsedCategory_PracticesItsWords()
    {
        WriteSmartConfig();
        AddCategoryFiles();
        _terminal.Type("-t 2").Press(Keys.Enter);
        StartCategoryPractice("5", "2").Answer("hibou").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + Correct("owl", "hibou") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeSeveralCategoriesWeakest_PracticesTheirWordsGroupedInInputOrder()
    {
        WriteSmartConfig();
        AddCategoryFiles();
        _folder.AddDays(_clock, ("cat", Earlier, 1, 3), ("water", Earlier, 3, 1), ("bread", Earlier, 1, 1), ("owl", Earlier, 3, 1));
        StartCategoryPractice("2", "2, 1").Answer("hibou", "pain", "eau").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + Correct("owl", "hibou") + Correct("bread", "pain") + Correct("water", "eau") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEmptyCategoryNumbers_PracticesWordsOfEveryCategoryAndWithoutCategory()
    {
        WriteSmartConfig();
        AddCategoryFiles();
        _folder.AddDays(_clock, ("cat", Earlier, 1, 3), ("water", Earlier, 3, 1), ("bread", Earlier, 1, 1), ("owl", Earlier, 3, 2));
        StartCategoryPractice("2", string.Empty).Answer("chat", "pain", "hibou", "eau").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen
            + Correct("cat", "chat") + Correct("bread", "pain") + Correct("owl", "hibou") + Correct("water", "eau") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeCriterionSeven_AsksVocabularyNumbers()
    {
        WriteSmartConfig();
        AddChosenVocabularies();
        _terminal.Type("-c").Press(Keys.Enter).Type("7").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(CriterionPrompt + "7\n" + VocabulariesPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1 2")]
    [InlineData("1-2")]
    [InlineData("3")]
    [InlineData("9, 0")]
    [InlineData("x")]
    public void Run_ModeSmartNewPracticeInvalidVocabularyNumbers_PrintsInvalidVocabulariesAndPromptsAgain(string vocabularies)
    {
        WriteSmartConfig();
        AddChosenVocabularies();
        _terminal.Type("-c").Press(Keys.Enter).Type("7").Press(Keys.Enter).Type(vocabularies).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            VocabulariesPrompt + vocabularies + "\n" + InvalidVocabularies + VocabulariesPrompt + MenuClear,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2, 1")]
    [InlineData("2;")]
    [InlineData("2, 3")]
    public void Run_ModeSmartNewPracticeVocabularyNumbers_AsksNumberOfWords(string vocabularies)
    {
        WriteSmartConfig();
        AddChosenVocabularies();
        _terminal.Type("-c").Press(Keys.Enter).Type("7").Press(Keys.Enter).Type(vocabularies).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(VocabulariesPrompt + vocabularies + "\n" + WordsPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEscAtVocabularyNumbersFromSecondPage_ShowsSmartMenuAtFirstPage()
    {
        WriteSmartConfig();
        _folder.AddPagedFiles();
        _terminal.Press(Keys.RightArrow).Type("-c").Press(Keys.Enter).Type("7").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(VocabulariesPrompt + MenuClear + Welcome, _terminal.Output, StringComparison.Ordinal);
        Assert.EndsWith(FirstPageLine + "\n\n" + NoPracticeTimes + SmartCommands + SmartPrompt + QuitAnswered + ExitSequence, LastMenuScreen(), StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeChosenVocabularies_PracticesTheirWordsGroupedInInputOrder()
    {
        WriteSmartConfig();
        AddChosenVocabularies();
        StartChosenPractice("2, 1").Answer("pain", "chat").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + Correct("bread", "pain") + Correct("cat", "chat") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeChosenVocabulariesWithCombinedNumber_SkipsCombinedVocabulary()
    {
        WriteSmartConfig();
        AddChosenVocabularies();
        StartChosenPractice("2, 3").Answer("pain").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + Correct("bread", "pain") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeChosenVocabularyFromSecondPage_PracticesItsWords()
    {
        WriteSmartConfig();
        _folder.AddPagedFiles();
        _folder.AddContentFile("file101.txt", "00000065", "owl\thibou");
        _terminal.Press(Keys.RightArrow);
        StartChosenPractice("101").Answer("hibou").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + Correct("owl", "hibou") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeChosenVocabularyWithoutLiveWords_PrintsNoWordsAndCriterionPromptAgain()
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e");
        StartChosenPractice("1").Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(ShufflePrompt + "n\nNo words to practice.\n" + CriterionPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeChosenVocabularyWithoutLiveWordsThenCriterionSeven_AsksVocabularyNumbersAgain()
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e");
        StartChosenPractice("1").Type("7").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains("No words to practice.\n" + CriterionPrompt + "7\n" + VocabulariesPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeChosenVocabularyAfterCollapsedCategory_PracticesVocabularyWithShownNumber()
    {
        WriteSmartConfig();
        AddCategoryFiles();
        _terminal.Type("-t 1").Press(Keys.Enter);
        StartChosenPractice("2").Answer("hibou").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + Correct("owl", "hibou") + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeChosenVocabularyNumberBeyondShownListWithCollapsedCategory_PrintsInvalidVocabulariesAndPromptsAgain()
    {
        WriteSmartConfig();
        AddCategoryFiles();
        _terminal.Type("-t 1").Press(Keys.Enter).Type("-c").Press(Keys.Enter).Type("7").Press(Keys.Enter).Type("3").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(VocabulariesPrompt + "3\n" + InvalidVocabularies + VocabulariesPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeChosenVocabulariesFinishThenYes_SavesCombinedVocabularyWithSelectedExercisesInSelectionOrder()
    {
        WriteSmartConfig();
        AddChosenVocabularies();
        StartChosenPractice("2, 1").Answer("pain", "chat").Press(Keys.Char('y'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        var saved = _folder.StoredCombinedVocabularies().MaxBy(vocabulary => vocabulary.Id)!;
        Assert.Equal(
            [
                new CombinedExerciseRow(saved.Id, _folder.StoredExerciseId("bread"), 1),
                new CombinedExerciseRow(saved.Id, _folder.StoredExerciseId("cat"), 2),
            ],
            _folder.StoredCombinedExercises().Where(row => row.VocabularyId == saved.Id));
    }

    [Fact]
    public void Run_ModeSmartNewPracticeSessionWordsAmountTwelve_ShowsTwelveAsDefaultNumberOfWords()
    {
        WriteSmartConfig(sessionWordsAmount: 12);
        AddAnimals();
        _terminal.Type("-c").Press(Keys.Enter, Keys.Enter, Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(CategoriesPrompt + "\nEnter the number of words (12): " + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEmptyNumberOfWords_SelectsSessionWordsAmount()
    {
        WriteSmartConfig(sessionWordsAmount: 1);
        AddWeakestAnimals();
        _terminal.Type("-c").Press(Keys.Enter).Type("2").Press(Keys.Enter, Keys.Enter, Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char('n'))
            .Answer("chien").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(ShufflePrompt + "n\n" + ClearScreen + Correct("dog", "chien") + Congratulations, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeWhitespaceOnlyNumberOfWords_SelectsSessionWordsAmount()
    {
        WriteSmartConfig(sessionWordsAmount: 1);
        AddWeakestAnimals();
        StartWeakestPractice("   ").Answer("chien").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(ShufflePrompt + "n\n" + ClearScreen + Correct("dog", "chien") + Congratulations, _terminal.Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("2", 2)]
    [InlineData(" 2 ", 2)]
    [InlineData("999", 3)]
    public void Run_ModeSmartNewPracticeNumberOfWords_PracticesThatManyWordsOrAllOfPool(string words, int practiced)
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        var selected = WeakestOrder.Take(practiced).ToArray();
        StartWeakestPractice(words).Answer([.. selected.Select(word => word.Translation)]).Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            ShufflePrompt + "n\n" + ClearScreen + string.Concat(selected.Select(word => Correct(word.Original, word.Translation))) + Congratulations,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1000")]
    [InlineData("05")]
    [InlineData("x")]
    [InlineData("١")]
    public void Run_ModeSmartNewPracticeInvalidNumberOfWords_PrintsInvalidWordsAndPromptsAgain(string words)
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type("-c").Press(Keys.Enter, Keys.Enter, Keys.Enter).Type(words).Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(WordsPrompt + words + "\n" + InvalidWords + WordsPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeNumberOfWords_AsksRepetitionsThenShuffleThenShowsFirstExercise()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("2").Press(Keys.Escape, Keys.Char('y'), Keys.Char('n')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            WordsPrompt + "2\n" + RepetitionsPrompt + "1\n" + ShufflePrompt + "n\n" + ClearScreen + "dog\n" + TranslationPrompt,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeInvalidRepetitions_PrintsInvalidRepetitionsAndPromptsAgain()
    {
        WriteSmartConfig();
        AddAnimals();
        _terminal.Type("-c").Press(Keys.Enter, Keys.Enter, Keys.Enter, Keys.Enter).Type("0").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            RepetitionsPrompt + "0\nInvalid input. Enter a number from 1 to 99.\n" + RepetitionsPrompt + MenuClear,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeRepetitionsTwo_AddsAttemptForEveryAnswer()
    {
        WriteSmartConfig();
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _terminal.Type("-c").Press(Keys.Enter, Keys.Enter, Keys.Enter, Keys.Enter).Type("2").Press(Keys.Enter, Keys.Char('n'))
            .Answer("chat", "chat").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal([new ExerciseDayRow(_folder.StoredExerciseId("cat"), Today, 2, 0)], _folder.StoredExerciseDays());
    }

    [Theory]
    [InlineData(0, CriterionPrompt)]
    [InlineData(1, CategoriesPrompt)]
    [InlineData(2, WordsPrompt)]
    [InlineData(3, RepetitionsPrompt)]
    [InlineData(4, ShufflePrompt)]
    public void Run_ModeSmartNewPracticeEscAtStep_ClearsScreenAndShowsSmartMenu(int answered, string prompt)
    {
        WriteSmartConfig();
        AddAnimals();
        AnswerSteps(answered).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.EndsWith(
            prompt + SmartMenuOpening("1      animals" + Spaces(33) + "2      0%    0") + "\n" + NoPracticeTimes + SmartCommands + SmartPrompt + QuitAnswered + ExitSequence,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Run_ModeSmartNewPracticeEscAtStep_AddsNoSession(int answered)
    {
        WriteSmartConfig();
        AddAnimals();
        AnswerSteps(answered).Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Empty(_folder.StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEscAtCriterionFromSecondPage_ShowsSmartMenuAtFirstPage()
    {
        WriteSmartConfig();
        _folder.AddPagedFiles();
        _terminal.Press(Keys.RightArrow).Type("-c").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        var lastScreen = LastMenuScreen();
        Assert.StartsWith(Welcome + "\n", lastScreen, StringComparison.Ordinal);
        Assert.EndsWith(FirstPageLine + "\n\n" + NoPracticeTimes + SmartCommands + SmartPrompt + QuitAnswered + ExitSequence, lastScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEmptySelection_PrintsNoWordsAndCriterionPromptAgain()
    {
        WriteSmartConfig();
        AddAnimals();
        PracticeEmptySelection().Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains(ShufflePrompt + "n\nNo words to practice.\n" + CriterionPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEmptySelection_DoesNotListCriteriaAgain()
    {
        WriteSmartConfig();
        AddAnimals();
        PracticeEmptySelection().Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Equal(1, Occurrences(_terminal.Output, CriteriaList));
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEmptySelectionThenOtherCriterion_ContinuesWithCategoryNumbers()
    {
        WriteSmartConfig();
        AddAnimals();
        PracticeEmptySelection().Type("5").Press(Keys.Enter, Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Contains("No words to practice.\n" + CriterionPrompt + "5\n" + CategoriesPrompt + MenuClear, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEmptySelection_AddsNoSession()
    {
        WriteSmartConfig();
        AddAnimals();
        PracticeEmptySelection().Press(Keys.Escape).QuitMenu();

        CreateApp().Run();

        Assert.Empty(_folder.StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeAnswers_AddsCorrectAndWrongAttemptsForToday()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("2").Answer("chien", "x", "chat").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal(
            [
                new ExerciseDayRow(_folder.StoredExerciseId("cat"), Earlier, 1, 1),
                new ExerciseDayRow(_folder.StoredExerciseId("cat"), Today, 1, 1),
                new ExerciseDayRow(_folder.StoredExerciseId("dog"), Earlier, 1, 3),
                new ExerciseDayRow(_folder.StoredExerciseId("dog"), Today, 1, 0),
                new ExerciseDayRow(_folder.StoredExerciseId("bird"), Earlier, 3, 1),
            ],
            _folder.StoredExerciseDays());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinish_AsksSaveAfterPracticeTimeAndBeforeReturnPrompt()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        FinishWeakestWordInSixtyFiveSeconds().Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            Congratulations + "Practice time: 1 minute, 5 seconds\n" + SaveQuestion + "n\n" + ReturnToMenu + MenuClear + Welcome,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenYes_SavesCombinedVocabularyWithSelectedExercisesInSelectionOrder()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("20").Answer("chien", "chat", "oiseau").Press(Keys.Char('y'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        var combined = Assert.Single(_folder.StoredCombinedVocabularies());
        Assert.Equal("animals Combined 1", combined.Name);
        Assert.Equal(
            [
                new CombinedExerciseRow(combined.Id, _folder.StoredExerciseId("dog"), 1),
                new CombinedExerciseRow(combined.Id, _folder.StoredExerciseId("cat"), 2),
                new CombinedExerciseRow(combined.Id, _folder.StoredExerciseId("bird"), 3),
            ],
            _folder.StoredCombinedExercises());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenYes_AddsSessionWithSavedCombinedVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        FinishWeakestWordInSixtyFiveSeconds().Press(Keys.Char('y'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        var combined = Assert.Single(_folder.StoredCombinedVocabularies());
        Assert.Equal([new SessionRow("2026-07-14T09:01:05", 65, "Translation", combined.Id)], _folder.StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenNo_SavesNoCombinedVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("20").Answer("chien", "chat", "oiseau").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Empty(_folder.StoredCombinedVocabularies());
        Assert.Empty(_folder.StoredCombinedExercises());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenNo_AddsSessionWithoutVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        FinishWeakestWordInSixtyFiveSeconds().Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal([new SessionRow("2026-07-14T09:01:05", 65, "Translation", null)], _folder.StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenYes_ShowsSmartMenuWithCollapsedCombinedCategory()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("1").Answer("chien").Press(Keys.Char('y'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        var lastScreen = LastMenuScreen();
        Assert.Contains("\n" + CategorySeparator(1, "COMBINED") + "\n\n", lastScreen, StringComparison.Ordinal);
        Assert.DoesNotContain("animals Combined 1", lastScreen, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenNo_ShowsSmartMenuWithoutCombinedCategory()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("1").Answer("chien").Press(Keys.Char('n'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.DoesNotContain("COMBINED", LastMenuScreen(), StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenEscAtSaveQuestion_IgnoresEsc()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("1").Answer("chien").Press(Keys.Escape, Keys.Char('y'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(SaveQuestion + "y\n" + ReturnToMenu, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenEscThenYesAtSaveQuestion_SavesCombinedVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("1").Answer("chien").Press(Keys.Escape, Keys.Char('y'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Single(_folder.StoredCombinedVocabularies());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenYesWhenSaveFails_AddsSessionWithoutVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        _folder.FailCombinedExerciseInserts();
        FinishWeakestWordInSixtyFiveSeconds().Press(Keys.Char('y'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Equal([new SessionRow("2026-07-14T09:01:05", 65, "Translation", null)], _folder.StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeFinishThenYesWhenSaveFails_ShowsSmartMenu()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        _folder.FailCombinedExerciseInserts();
        StartWeakestPractice("1").Answer("chien").Press(Keys.Char('y'), Keys.Char('x')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(SaveQuestion + "y\n" + ReturnToMenu + MenuClear + Welcome, _terminal.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEscThenYes_AsksSaveThenShowsSmartMenu()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("2").Press(Keys.Escape, Keys.Char('y'), Keys.Char('n')).QuitMenu();

        CreateApp().Run();

        Assert.Contains(
            "dog\n" + TranslationPrompt + "\nEnd this session? (y/n) y\n" + SaveQuestion + "n\n" + MenuClear + Welcome,
            _terminal.Output,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEscThenYesThenYes_SavesCombinedVocabularyWithAllSelectedExercises()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("2").Press(Keys.Escape, Keys.Char('y'), Keys.Char('y')).QuitMenu();

        CreateApp().Run();

        var combined = Assert.Single(_folder.StoredCombinedVocabularies());
        Assert.Equal(
            [
                new CombinedExerciseRow(combined.Id, _folder.StoredExerciseId("dog"), 1),
                new CombinedExerciseRow(combined.Id, _folder.StoredExerciseId("cat"), 2),
            ],
            _folder.StoredCombinedExercises());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEscThenYesThenYes_AddsSessionWithSavedCombinedVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("2")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(4)))
            .Press(Keys.Char('c'))
            .Press(Keys.Escape, Keys.Char('y'), Keys.Char('y')).QuitMenu();

        CreateApp().Run();

        var combined = Assert.Single(_folder.StoredCombinedVocabularies());
        Assert.Equal([new SessionRow("2026-07-14T09:00:04", 4, "Translation", combined.Id)], _folder.StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEscThenYesThenNo_AddsSessionWithoutVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("2")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(4)))
            .Press(Keys.Char('c'))
            .Press(Keys.Escape, Keys.Char('y'), Keys.Char('n')).QuitMenu();

        CreateApp().Run();

        Assert.Equal([new SessionRow("2026-07-14T09:00:04", 4, "Translation", null)], _folder.StoredSessions());
    }

    [Fact]
    public void Run_ModeSmartNewPracticeEscThenYesThenNo_SavesNoCombinedVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        StartWeakestPractice("2").Press(Keys.Escape, Keys.Char('y'), Keys.Char('n')).QuitMenu();

        CreateApp().Run();

        Assert.Empty(_folder.StoredCombinedVocabularies());
    }

    [Fact]
    public void HandleSignal_DuringNewPractice_AddsSessionWithoutVocabularyBeforeWritingReset()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        var app = CreateApp();
        IReadOnlyList<SessionRow>? sessionsAtReset = null;
        StartWeakestPractice("2")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(6)))
            .Press(Keys.Char('c'))
            .Do(() =>
            {
                _terminal.AfterWriting("\u001b[0m", () => sessionsAtReset = _folder.StoredSessions());
                app.HandleSignal();
            })
            .Press(Keys.Escape, Keys.Char('y'))
            .QuitMenu();

        app.Run();

        Assert.Equal([new SessionRow("2026-07-14T09:00:06", 6, "Translation", null)], sessionsAtReset);
    }

    [Fact]
    public void HandleSignal_DuringNewPractice_WritesExitSequenceWithoutSaveQuestion()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        var app = CreateApp();
        var outputAtSignal = string.Empty;
        StartWeakestPractice("2")
            .Press(Keys.Char('c'))
            .Do(() =>
            {
                app.HandleSignal();
                outputAtSignal = _terminal.Output;
            })
            .Press(Keys.Escape, Keys.Char('y'))
            .QuitMenu();

        app.Run();

        Assert.EndsWith("dog\n" + TranslationPrompt + "c" + ExitSequence, outputAtSignal, StringComparison.Ordinal);
    }

    [Fact]
    public void HandleSignal_DuringNewPractice_SavesNoCombinedVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        var app = CreateApp();
        StartWeakestPractice("2")
            .Press(Keys.Char('c'))
            .Do(app.HandleSignal)
            .Press(Keys.Escape, Keys.Char('y'))
            .QuitMenu();

        app.Run();

        Assert.Empty(_folder.StoredCombinedVocabularies());
    }

    [Fact]
    public void HandleSignal_AtSaveQuestion_AddsOneSessionWithoutVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        var app = CreateApp();
        FinishWeakestWordInSixtyFiveSeconds()
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(5)))
            .Do(app.HandleSignal)
            .Press(Keys.Char('n'), Keys.Char('x'))
            .QuitMenu();

        app.Run();

        Assert.Equal([new SessionRow("2026-07-14T09:01:10", 65, "Translation", null)], _folder.StoredSessions());
    }

    [Fact]
    public void HandleSignal_AtSaveQuestionThenYes_SavesNoCombinedVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        var app = CreateApp();
        FinishWeakestWordInSixtyFiveSeconds()
            .Do(app.HandleSignal)
            .Press(Keys.Char('y'), Keys.Char('x'))
            .QuitMenu();

        app.Run();

        Assert.Empty(_folder.StoredCombinedVocabularies());
    }

    [Fact]
    public void HandleSignal_AtSaveQuestionThenYes_AddsOneSessionWithoutVocabulary()
    {
        WriteSmartConfig();
        AddWeakestAnimals();
        var app = CreateApp();
        FinishWeakestWordInSixtyFiveSeconds()
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(5)))
            .Do(app.HandleSignal)
            .Press(Keys.Char('y'), Keys.Char('x'))
            .QuitMenu();

        app.Run();

        Assert.Equal([new SessionRow("2026-07-14T09:01:10", 65, "Translation", null)], _folder.StoredSessions());
    }

    [Fact]
    public void HandleSignal_AtCriterionPrompt_AddsNoSessionAndWritesExitSequence()
    {
        WriteSmartConfig();
        AddAnimals();
        var app = CreateApp();
        var outputAtSignal = string.Empty;
        _terminal.Type("-c").Press(Keys.Enter).Do(() =>
        {
            app.HandleSignal();
            outputAtSignal = _terminal.Output;
        }).Press(Keys.Escape).QuitMenu();

        app.Run();

        Assert.EndsWith(CriterionPrompt + ExitSequence, outputAtSignal, StringComparison.Ordinal);
        Assert.Empty(_folder.StoredSessions());
    }

    private static string Congratulations => SuccessColor + "CONGRATULATIONS!!!" + TextColor + "\n";

    private static string Correct(string original, string translation) =>
        original + "\n" + TranslationPrompt + translation + "\n" + SuccessColor + "Great!" + TextColor + "\n\n";

    private App CreateApp() =>
        new(_folder.Path, _terminal, new SayEngine(FakeProcessRunner.Succeeding(Voices), new CurrentSound()), new FakeAudioPlayer(), _clock, _random, true);

    private void WriteSmartConfig(int? sessionWordsAmount = null) =>
        _folder.WriteAppConfig("Smart", displayVocabularyOnStart: "false", sessionWordsAmount: sessionWordsAmount);

    private void AddAnimals() => _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien");

    private void AddWeakestAnimals()
    {
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien", "bird\toiseau");
        _folder.AddDays(_clock, ("cat", Earlier, 1, 1), ("dog", Earlier, 1, 3), ("bird", Earlier, 3, 1));
    }

    private void AddWeakestAnimalsAndNewFish()
    {
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat", "dog\tchien", "bird\toiseau", "fish\tpoisson");
        _folder.AddDays(_clock, ("cat", Earlier, 1, 1), ("dog", Earlier, 1, 3), ("bird", Earlier, 3, 1));
    }

    private void AddChosenVocabularies()
    {
        _folder.AddContentFile("animals.txt", "7f3a9c2e", "cat\tchat");
        _folder.AddContentFile("French/food.txt", "c1d2e3f4", "bread\tpain");
        _folder.AddCombined(_clock, ("cat", 1));
    }

    private void AddCategoryFiles()
    {
        AddAnimals();
        _folder.AddContentFile("French/drinks.txt", "a1b2c3d4", "water\teau");
        _folder.AddContentFile("French/food.txt", "c1d2e3f4", "bread\tpain");
        _folder.AddContentFile("Nature/birds.txt", "0b4d1e85", "owl\thibou");
    }

    private ScriptedTerminal StartChosenPractice(string vocabularies) =>
        _terminal.Type("-c").Press(Keys.Enter).Type("7").Press(Keys.Enter).Type(vocabularies).Press(Keys.Enter, Keys.Enter)
            .Type("1").Press(Keys.Enter, Keys.Char('n'));

    private ScriptedTerminal StartWeakestPractice(string words) => StartPractice("2", words);

    private ScriptedTerminal StartPractice(string criterion, string words) => StartPractice(criterion, string.Empty, words);

    private ScriptedTerminal StartCategoryPractice(string criterion, string categories) => StartPractice(criterion, categories, "20");

    private ScriptedTerminal StartPractice(string criterion, string categories, string words) =>
        _terminal.Type("-c").Press(Keys.Enter).Type(criterion).Press(Keys.Enter).Type(categories).Press(Keys.Enter).Type(words).Press(Keys.Enter)
            .Type("1").Press(Keys.Enter, Keys.Char('n'));

    private ScriptedTerminal FinishWeakestWordInSixtyFiveSeconds() =>
        StartWeakestPractice("1")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(30)))
            .Type("chi")
            .Do(() => _clock.Advance(TimeSpan.FromSeconds(35)))
            .Answer("en");

    private ScriptedTerminal PracticeEmptySelection() =>
        _terminal.Type("-c").Press(Keys.Enter).Type("6").Press(Keys.Enter, Keys.Enter, Keys.Enter).Type("1").Press(Keys.Enter, Keys.Char('n'));

    private ScriptedTerminal AnswerSteps(int answered)
    {
        _terminal.Type("-c").Press(Keys.Enter);
        string[] answers = ["5", "", "", "1"];
        foreach (var answer in answers.Take(answered))
        {
            _terminal.Type(answer).Press(Keys.Enter);
        }

        return _terminal;
    }

    private string LastMenuScreen()
    {
        var output = _terminal.Output;
        return output[(output.LastIndexOf(MenuClear, StringComparison.Ordinal) + MenuClear.Length)..];
    }
}
