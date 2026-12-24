namespace VocabDrill;

internal static class ChosenVocabularies
{
    internal static IReadOnlyList<long>? Parse(string input, SmartMenu menu) =>
        MenuNumberList.Parse(
            input,
            menu.Entries
                .OfType<SmartMenuEntry.Vocabulary>()
                .Where(vocabulary => !vocabulary.IsCombined)
                .ToDictionary(vocabulary => vocabulary.Number, vocabulary => vocabulary.Id));
}
