namespace VocabDrill;

internal static class ChosenVocabularies
{
    private const string Separators = ",;";

    internal static IReadOnlyList<long>? Parse(string input, SmartMenu menu)
    {
        var synced = menu.Entries
            .OfType<SmartMenuEntry.Vocabulary>()
            .Where(vocabulary => !vocabulary.IsCombined)
            .ToDictionary(vocabulary => InvariantNumber.Format(vocabulary.Number), vocabulary => vocabulary.Id, StringComparer.Ordinal);
        var chosen = new List<long>();
        var position = 0;
        while (true)
        {
            var digits = ListScanner.ReadDigits(input, ref position);
            if (digits.IsEmpty)
            {
                return null;
            }

            if (synced.TryGetValue(digits.ToString(), out var id) && !chosen.Contains(id))
            {
                chosen.Add(id);
            }

            switch (ListScanner.NextItem(input, ref position, Separators))
            {
                case null:
                    return null;
                case false:
                    return chosen.Count == 0 ? null : chosen;
            }
        }
    }
}
