namespace VocabDrill;

internal static class SmartMenuInput
{
    private const string NewPracticeCommand = "-c";
    private const string ToggleCommand = "-t";
    private const string ArchiveCommand = "-a";

    internal static SmartMenuSelection Resolve(SmartMenu menu, string input)
    {
        var trimmed = input.Trim();
        var vocabularies = menu.Entries.OfType<SmartMenuEntry.Vocabulary>().ToList();
        var number = MenuInput.ParseNumber(trimmed, vocabularies.Count);
        if (number is not null)
        {
            return new SmartMenuSelection.Vocabulary(vocabularies.First(vocabulary => vocabulary.Number == number).Id);
        }

        if (MenuInput.IsStatisticsCommand(trimmed))
        {
            return new SmartMenuSelection.Statistics();
        }

        if (TextComparison.Matches(NewPracticeCommand, trimmed))
        {
            return new SmartMenuSelection.NewPractice();
        }

        var (command, argument) = SplitCommand(trimmed);
        if (TextComparison.Matches(ToggleCommand, command))
        {
            return Toggle([.. menu.Entries.OfType<SmartMenuEntry.Category>()], argument);
        }

        if (TextComparison.Matches(ArchiveCommand, command))
        {
            return Archive(vocabularies, argument);
        }

        return SelectByName(
            vocabularies,
            trimmed,
            vocabulary => vocabulary.Name,
            vocabulary => vocabulary.Number,
            vocabulary => new SmartMenuSelection.Vocabulary(vocabulary.Id),
            Messages.VocabularyNotFound,
            Messages.DuplicateVocabularies);
    }

    private static (string Command, string Argument) SplitCommand(string text)
    {
        var parts = text.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 2 ? (parts[0], parts[1]) : (text, string.Empty);
    }

    private static SmartMenuSelection Toggle(List<SmartMenuEntry.Category> categories, string argument)
    {
        var number = MenuInput.ParseNumber(argument, categories.Count);
        if (number is not null)
        {
            return new SmartMenuSelection.ToggleCategory(categories.First(category => category.Number == number).Id);
        }

        return SelectByName(
            categories,
            argument,
            category => category.Name,
            category => category.Number,
            category => new SmartMenuSelection.ToggleCategory(category.Id),
            Messages.CategoryNotFound,
            Messages.DuplicateCategories);
    }

    private static SmartMenuSelection Archive(List<SmartMenuEntry.Vocabulary> vocabularies, string argument)
    {
        var number = MenuInput.ParseNumber(argument, vocabularies.Count);
        if (number is null)
        {
            return new SmartMenuSelection.Message(Messages.VocabularyNotFound);
        }

        var vocabulary = vocabularies.First(vocabulary => vocabulary.Number == number);
        return vocabulary.IsCombined
            ? new SmartMenuSelection.ArchiveCombined(vocabulary.Id)
            : new SmartMenuSelection.Message(Messages.ArchiveOnlyCombined);
    }

    private static SmartMenuSelection SelectByName<T>(
        List<T> entries,
        string name,
        Func<T, string> nameOf,
        Func<T, int> numberOf,
        Func<T, SmartMenuSelection> select,
        string notFound,
        Func<string, IReadOnlyList<int>, string> several)
    {
        var matches = MenuInput.Named(entries, nameOf, name);
        return matches.Count switch
        {
            0 => new SmartMenuSelection.Message(notFound),
            1 => select(matches[0]),
            _ => new SmartMenuSelection.Message(several(name, [.. matches.Select(numberOf).Order()])),
        };
    }
}
