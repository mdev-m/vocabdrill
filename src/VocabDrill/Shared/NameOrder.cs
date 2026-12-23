namespace VocabDrill;

internal sealed class NameOrder : IComparer<string>
{
    internal static NameOrder Instance { get; } = new();

    public int Compare(string? x, string? y)
    {
        var result = StringComparer.InvariantCultureIgnoreCase.Compare(x, y);
        return result != 0 ? result : StringComparer.Ordinal.Compare(x, y);
    }
}
