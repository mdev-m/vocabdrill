namespace VocabDrill;

internal sealed record Paging(int PageSize)
{
    private const char Underscore = '_';

    internal static string Underline() => new(Underscore, TextLayout.Width);

    internal int PageCount(int itemCount) => Math.Max(1, (itemCount + PageSize - 1) / PageSize);

    internal IEnumerable<T> Page<T>(IEnumerable<T> items, int page) => items.Skip(page * PageSize).Take(PageSize);

    internal string? PageLine(int total, int page)
    {
        if (total <= PageSize)
        {
            return null;
        }

        var from = page * PageSize + 1;
        var to = Math.Min(total, (page + 1) * PageSize);
        if (page == 0)
        {
            return Messages.PageFirst(from, to, total);
        }

        return to == total
            ? Messages.PageLast(from, to, total)
            : Messages.PageMiddle(from, to, total);
    }
}
