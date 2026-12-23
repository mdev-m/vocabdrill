namespace VocabDrill;

internal sealed record Paging(int PageSize)
{
    internal int PageCount(int itemCount) => Math.Max(1, (itemCount + PageSize - 1) / PageSize);

    internal static bool IsPage(int page, int pageCount) => page >= 0 && page < pageCount;

    internal int PageOf(int index) => index / PageSize;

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
