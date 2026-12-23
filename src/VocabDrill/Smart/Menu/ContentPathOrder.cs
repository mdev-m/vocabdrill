namespace VocabDrill;

internal sealed class ContentPathOrder : IComparer<string>
{
    private const char Separator = '/';

    internal static ContentPathOrder Instance { get; } = new();

    public int Compare(string? x, string? y)
    {
        var left = (x ?? string.Empty).Split(Separator);
        var right = (y ?? string.Empty).Split(Separator);
        for (var index = 0; index < left.Length && index < right.Length; index++)
        {
            var leftIsFile = index == left.Length - 1;
            var rightIsFile = index == right.Length - 1;
            if (leftIsFile != rightIsFile)
            {
                return leftIsFile ? -1 : 1;
            }

            var result = NameOrder.Instance.Compare(left[index], right[index]);
            if (result != 0)
            {
                return result;
            }
        }

        return left.Length.CompareTo(right.Length);
    }
}
