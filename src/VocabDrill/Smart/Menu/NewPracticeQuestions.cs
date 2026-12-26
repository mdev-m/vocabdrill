namespace VocabDrill;

internal sealed class NewPracticeQuestions(MenuServices services, SmartMenu menu, int successRateForSuccess, int sessionWordsAmount)
{
    private const int DefaultCriterionNumber = 1;

    internal PracticeTypeChoice? AskTypes(IReadOnlyList<ExerciseType> visible)
    {
        if (visible.Count < 2)
        {
            return PracticeTypeChoice.Single(visible.FirstOrDefault(ExerciseType.Translation));
        }

        var combinedNumber = visible.Count + 1;
        WriteList([.. visible.Select(type => type.ToString()), Messages.Combined]);
        var number = Ask<int?>(
            Messages.TypePrompt,
            input => MenuInput.ParseNumber(input.Trim(), combinedNumber),
            Messages.InvalidNumber(combinedNumber));
        if (number == combinedNumber)
        {
            return AskShares(visible.Count) is { } percents ? new PracticeTypeChoice(visible, percents) : null;
        }

        return number is { } chosen ? PracticeTypeChoice.Single(visible[chosen - 1]) : null;
    }

    internal void ListCriteria(IReadOnlyList<SelectionCriterion> criteria) => WriteList(criteria.Select(Messages.Criterion));

    internal CandidateSelector? AskSelector(IReadOnlyList<SelectionCriterion> criteria) => AskCriterion(criteria) switch
    {
        null => null,
        SelectionCriterion.ChosenVocabularies => AskChosenVocabularies() is { } vocabularyIds
            ? (pool, words) => ExerciseSelector.SelectFromVocabularies(pool, vocabularyIds, words, services.Random)
            : null,
        { } criterion => AskCategories() switch
        {
            CategoryChoice.All => (pool, words) => ExerciseSelector.Select(pool, criterion, words, successRateForSuccess, services.Random),
            CategoryChoice.Chosen chosen => (pool, words) =>
                ExerciseSelector.SelectFromCategories(pool, chosen.CategoryIds, criterion, words, successRateForSuccess, services.Random),
            _ => null,
        },
    };

    internal int? AskWords() =>
        Ask<int?>(
            Messages.WordsPrompt(sessionWordsAmount),
            input => MenuInput.ParseNumberOrDefault(input, sessionWordsAmount, ConfigurationModule.MaximumSessionWordsAmount),
            Messages.InvalidWords);

    private IReadOnlyList<int>? AskShares(int typeCount) =>
        Ask(Messages.SharesPrompt, input => TypeShares.Parse(input, typeCount), Messages.InvalidShares);

    private SelectionCriterion? AskCriterion(IReadOnlyList<SelectionCriterion> criteria) =>
        Ask<int?>(
            Messages.CriterionPrompt,
            input => MenuInput.ParseNumberOrDefault(input, DefaultCriterionNumber, criteria.Count),
            Messages.InvalidNumber(criteria.Count)) is { } number
            ? criteria[number - 1]
            : null;

    private IReadOnlyList<long>? AskChosenVocabularies() =>
        Ask(Messages.VocabulariesPrompt, input => ChosenVocabularies.Parse(input, menu), Messages.InvalidVocabularies);

    private CategoryChoice? AskCategories() =>
        Ask(Messages.CategoriesPrompt, input => ChosenCategories.Parse(input, menu), Messages.InvalidCategories);

    private T? Ask<T>(string prompt, Func<string, T?> parse, string invalid) =>
        MenuQuestion.Ask(services.Terminal, prompt, parse, invalid);

    private void WriteList(IEnumerable<string> texts)
    {
        services.Terminal.WriteLine(string.Empty);
        foreach (var (index, text) in texts.Index())
        {
            services.Terminal.WriteLine(Messages.NumberedItem(index + 1, text));
        }

        services.Terminal.WriteLine(string.Empty);
    }
}
