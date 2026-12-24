namespace VocabDrill;

internal static class ChosenCategories
{
    internal static CategoryChoice? Parse(string input, SmartMenu menu)
    {
        if (input.Trim(' ').Length == 0)
        {
            return new CategoryChoice.All();
        }

        var shown = menu.Entries
            .OfType<SmartMenuEntry.Category>()
            .Where(category => !category.IsCombined)
            .ToDictionary(category => category.Number, category => category.Id);
        return MenuNumberList.Parse(input, shown) is { } ids ? new CategoryChoice.Chosen(ids) : null;
    }
}
