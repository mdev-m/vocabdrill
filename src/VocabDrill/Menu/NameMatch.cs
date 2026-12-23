namespace VocabDrill;

internal abstract record NameMatch<T>
{
    private NameMatch()
    {
    }

    internal sealed record None : NameMatch<T>;

    internal sealed record One(T Item) : NameMatch<T>;

    internal sealed record Several(IReadOnlyList<int> Numbers) : NameMatch<T>;
}
