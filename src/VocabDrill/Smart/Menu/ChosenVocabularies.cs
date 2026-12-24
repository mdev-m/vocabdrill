namespace VocabDrill;

internal static class ChosenVocabularies
{
    private const string Separators = ",;";

    internal static IReadOnlyList<long>? Parse(string input, SmartMenu menu)
    {
        var synced = menu.Entries
            .OfType<SmartMenuEntry.Vocabulary>()
            .Where(vocabulary => !vocabulary.IsCombined)
            .ToDictionary(vocabulary => vocabulary.Number, vocabulary => vocabulary.Id);
        var chosen = new List<long>();
        var position = 0;
        while (true)
        {
            var digits = ListScanner.ReadDigits(input, ref position);
            if (digits.IsEmpty)
            {
                return null;
            }

            if (MenuInput.ParseNumber(digits.ToString(), int.MaxValue) is { } number
                && synced.TryGetValue(number, out var id)
                && !chosen.Contains(id))
            {
                chosen.Add(id);
            }

            switch (ListScanner.NextItem(input, ref position, Separators))
            {
                case ListStep.Invalid:
                    return null;
                case ListStep.End:
                    return chosen.Count == 0 ? null : chosen;
            }
        }
    }
}
