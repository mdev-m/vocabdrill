namespace VocabDrill;

internal static class SmartMenuInput
{
    private const string NewPracticeCommand = "-c";
    private const string NewPracticeLongCommand = "-combined";
    private const string ToggleCommand = "-t";
    private const string ArchiveCommand = "-a";

    internal static SmartMenuSelection Resolve(SmartMenu menu, string input)
    {
        var trimmed = input.Trim();
        var vocabularies = menu.Entries.OfType<SmartMenuEntry.Vocabulary>().ToList();
        if (MenuInput.ByNumber(vocabularies, vocabulary => vocabulary.Number, trimmed) is { } numbered)
        {
            return new SmartMenuSelection.Vocabulary(numbered.Id);
        }

        if (MenuInput.IsStatisticsCommand(trimmed))
        {
            return new SmartMenuSelection.Statistics();
        }

        if (TextComparison.Matches(NewPracticeCommand, trimmed) || TextComparison.Matches(NewPracticeLongCommand, trimmed))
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

        return MenuInput.Match(vocabularies, vocabulary => vocabulary.Name, vocabulary => vocabulary.Number, trimmed) switch
        {
            NameMatch<SmartMenuEntry.Vocabulary>.One one => new SmartMenuSelection.Vocabulary(one.Item.Id),
            NameMatch<SmartMenuEntry.Vocabulary>.Several several =>
                new SmartMenuSelection.Message(Messages.DuplicateVocabularies(trimmed, several.Numbers)),
            _ => new SmartMenuSelection.Message(Messages.VocabularyNotFound),
        };
    }

    private static (string Command, string Argument) SplitCommand(string text)
    {
        var parts = text.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length == 2 ? (parts[0], parts[1]) : (text, string.Empty);
    }

    private static SmartMenuSelection Toggle(List<SmartMenuEntry.Category> categories, string argument)
    {
        if (MenuInput.ByNumber(categories, category => category.Number, argument) is { } numbered)
        {
            return new SmartMenuSelection.ToggleCategory(numbered.Id);
        }

        return MenuInput.Match(categories, category => category.Name, category => category.Number, argument) switch
        {
            NameMatch<SmartMenuEntry.Category>.One one => new SmartMenuSelection.ToggleCategory(one.Item.Id),
            NameMatch<SmartMenuEntry.Category>.Several several =>
                new SmartMenuSelection.Message(Messages.DuplicateCategories(argument, several.Numbers)),
            _ => new SmartMenuSelection.Message(Messages.CategoryNotFound),
        };
    }

    private static SmartMenuSelection Archive(List<SmartMenuEntry.Vocabulary> vocabularies, string argument) =>
        MenuInput.ByNumber(vocabularies, vocabulary => vocabulary.Number, argument) switch
        {
            null => new SmartMenuSelection.Message(Messages.VocabularyNotFound),
            { IsCombined: true } vocabulary => new SmartMenuSelection.ArchiveCombined(vocabulary.Id),
            _ => new SmartMenuSelection.Message(Messages.ArchiveOnlyCombined),
        };
}
