namespace VocabDrill;

internal abstract record MenuSelection
{
    private MenuSelection()
    {
    }

    internal sealed record Selected(MenuRow Row) : MenuSelection;

    internal sealed record SeveralNamed(string Name, IReadOnlyList<int> Numbers) : MenuSelection;

    internal sealed record NotFound : MenuSelection;

    internal sealed record Statistics : MenuSelection;
}
